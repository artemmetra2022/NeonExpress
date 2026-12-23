"""Optional hardware-independent water/atmosphere diagnostic through standalone EGL/OpenGL.
Executes the actual project's HLSL math (only HLSL->GLSL scalar/vector aliases), not Unity,
not Android and not an FPS benchmark. Requires Python numpy and moderngl with EGL backend.
"""
from pathlib import Path
import math
import numpy as np
import moderngl as gl

root=Path(__file__).resolve().parents[1]
art=root/'Assets'/'Art'
source=(art/'NightglassCore.cginc').read_text()+'\n'+(art/'SolarWaterCore.cginc').read_text()
alias='''#define float2 vec2
#define float3 vec3
#define float4 vec4
#define lerp mix
#define frac fract
float saturate(float x){return clamp(x,0.,1.);} vec2 saturate(vec2 x){return clamp(x,0.,1.);} vec3 saturate(vec3 x){return clamp(x,0.,1.);}
'''
ctx=gl.create_standalone_context(backend='egl')
vertex='''#version 330
in vec2 vertex;out vec2 uv;
void main(){uv=vertex*.5+.5;gl_Position=vec4(vertex,0,1);}
'''
fragment='''#version 330
in vec2 uv;out vec4 outColor;
uniform int mode;uniform float offsetZ,phase,quality;
uniform vec2 xRange,zRange;uniform vec3 cameraBase;
'''+alias+source+'''
void main(){
 if(mode==0){float c=uv.x;float shore=uv.x*100.;outColor=vec4(nxWaterFresnel(c),nxSeaDepth(shore),nxSeaShoreX(uv.x*1100.-550.+offsetZ),1.);return;}
 if(mode==1){vec3 n=vec3(0.,1.,0.);vec3 sun=nxSolarSun();vec3 mirror=reflect(-sun,n);float a=nxSeaGGX(n,mirror,sun,.30),b=nxSeaGGX(n,sun,sun,.30); outColor=vec4(a,b,nxWaterFresnel(dot(n,mirror)),1.);return;}
 if(mode==2){vec3 p=vec3(mix(xRange.x,xRange.y,uv.x),-2.61,mix(zRange.x,zRange.y,uv.y)+offsetZ);vec3 camera=cameraBase+vec3(0.,0.,offsetZ);outColor=vec4(nxSolarWater(p,camera,length(p-camera),phase,quality),1.);return;}
 vec3 d=normalize(vec3(uv.x*2.-1.,uv.y*1.1-.08,1.));outColor=vec4(nxSolarAtmosphere(d,quality),1.);
}
'''
program=ctx.program(vertex_shader=vertex,fragment_shader=fragment)
buffer=ctx.buffer(np.asarray([[-1,-1],[3,-1],[-1,3]],np.float32).tobytes())
vao=ctx.vertex_array(program,[(buffer,'2f','vertex')])
W,H=192,96
tex=ctx.texture((W,H),4,dtype='f4');fbo=ctx.framebuffer([tex]);fbo.use()
def render(mode,offset=0.,phase=0.,quality=1.,xr=(-35.,-15.),zr=(0.,20.),camera=(0.,3.3,-10.)):
    for key,val in {'mode':mode,'offsetZ':offset,'phase':phase,'quality':quality,'xRange':xr,'zRange':zr,'cameraBase':camera}.items():program[key].value=val
    vao.render();return np.frombuffer(tex.read(),np.float32).reshape(H,W,4).copy()
def valid(img):
    rgb=img[:,:,:3];assert np.isfinite(rgb).all() and rgb.min()>=-.0001 and rgb.max()<=1.0001
f=render(0);r=f[0,:,0];d=f[0,:,1];sh=f[0,:,2];shift=render(0,offset=384.)[0,:,2]
assert abs(r[-1]-.02037)<.00001 and r[0]>.98 and np.all(np.diff(r)<1e-6)
assert d[0]<d[-1] and np.all(np.diff(d)>=-1e-6) and d[-1]<=32.0001
shore_diff=float(np.max(np.abs(sh-shift)));assert shore_diff<.00002
spec=render(1)[0,0];assert spec[0] > max(.01,spec[1]*10.),spec
near=render(2,phase=2.4);close2=render(2,phase=2.4+1/60);closeLong=render(2,phase=2.9)
far=render(2,phase=2.4,xr=(-139.,-102.),zr=(40.,90.));far2=render(2,phase=2.4+1/60,xr=(-139.,-102.),zr=(40.,90.))
rebased=render(2,offset=384.,phase=2.4);balanced=render(2,phase=0.,quality=0.)
for img in (near,close2,closeLong,far,far2,rebased,balanced,render(3,quality=0.),render(3,quality=1.)):valid(img)
nearDelta=float(np.mean(np.abs(near-close2)));farDelta=float(np.mean(np.abs(far-far2)))
anim=float(np.mean(np.abs(near-closeLong)));originMean=float(np.mean(np.abs(near-rebased)));originMax=float(np.max(np.abs(near-rebased)))
assert anim>.001,'no animated water variation'
assert farDelta<nearDelta,'distant waves should vary less than close waves'
assert originMean<.0005 and originMax<.025,(originMean,originMax)
print('PASS: water F0=0.02037, monotonic Schlick response to grazing; depth 0..32 m monotonic; shoreline periodic Δ',shore_diff)
print('PASS: directional GGX at mirror angle',float(spec[0]),'opposite geometry',float(spec[1]))
print('PASS: 384m floating-origin colour seam MAE',originMean,'max',originMax)
print('PASS: temporal filtered close Δ',nearDelta,'distant Δ',farDelta,'half-second animation Δ',anim)
print('PASS: finite gamut, Balanced and Ultra ocean, both sky variants; EGL executes actual shader math, not Unity.')
