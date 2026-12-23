"""Optional Mesa/EGL smoke check: executes the actual Canyon sky horizon function.
Needs a headless EGL + GLESv2 driver, e.g. Mesa and LIBGL_ALWAYS_SOFTWARE=1.
This verifies rendered values, not Android or Unity Player performance.
"""
from pathlib import Path
import ctypes as C, ctypes.util as U, re
root=Path(__file__).resolve().parents[1]
src=(root/'Assets/Art/FrontiersCore.cginc').read_text()
assert 'nxRedMesaHorizon(sky,d,ultra)' in src
body=src[src.index('float3 nxRedMesaHorizon('):src.index('float3 nxFrontierSky(')]
body=re.sub(r'\bfloat([234])\b',r'vec\1',body).replace('lerp(','mix(')
E=C.CDLL(U.find_library('EGL'));G=C.CDLL(U.find_library('GLESv2'))
I=C.c_int;P=C.c_void_p;UI=C.c_uint;F=C.c_float
def fn(lib,n,r,*args):
 f=getattr(lib,n);f.argtypes=args;f.restype=r;return f
get=fn(E,'eglGetProcAddress',P,C.c_char_p);d=C.CFUNCTYPE(P,UI,P,P)(get(b'eglGetPlatformDisplayEXT'))(0x31DD,None,None)
assert d and fn(E,'eglInitialize',I,P,P,P)(d,None,None)
assert fn(E,'eglBindAPI',I,UI)(0x30A0)
W,H=361,197; conf=P();num=I()
assert fn(E,'eglChooseConfig',I,P,P,P,I,P)(d,(I*13)(0x3024,8,0x3023,8,0x3022,8,0x3021,8,0x3033,1,0x3040,4,0x3038),C.byref(conf),1,C.byref(num)) and num.value
surf=fn(E,'eglCreatePbufferSurface',P,P,P,P)(d,conf,(I*5)(0x3057,W,0x3056,H,0x3038))
ctx=fn(E,'eglCreateContext',P,P,P,P,P)(d,conf,None,(I*3)(0x3098,2,0x3038));assert fn(E,'eglMakeCurrent',I,P,P,P,P)(d,surf,surf,ctx)
def gl(n,r,*ts):return fn(G,'gl'+n,r,*ts)
def shader(kind,s):
 sh=gl('CreateShader',UI,UI)(kind);c=C.c_char_p(s.encode())
 gl('ShaderSource',None,UI,I,P,P)(sh,1,C.byref(c),None);gl('CompileShader',None,UI)(sh);ok=I();gl('GetShaderiv',None,UI,UI,P)(sh,0x8B81,C.byref(ok))
 if not ok.value:
  log=C.create_string_buffer(8192);gl('GetShaderInfoLog',None,UI,I,P,P)(sh,8192,None,log);raise ValueError(log.value)
 return sh
v=shader(0x8B31,'attribute vec2 p;void main(){gl_Position=vec4(p,0.,1.);}')
frag='precision highp float;uniform float profile;float saturate(float x){return clamp(x,0.,1.);}' + body + '''
void main(){float a=((gl_FragCoord.x-.5)/360.*2.-1.)*3.14159265359;
 float e=-.26+.62*(gl_FragCoord.y-.5)/196.;float r=sqrt(1.-e*e);
 vec3 d=vec3(sin(a)*r,e,cos(a)*r),sky=vec3(.94,.73,.53);
 gl_FragColor=vec4(profile<0.?sky:nxRedMesaHorizon(sky,d,profile),1.);
}'''
f=shader(0x8B30,frag);prog=gl('CreateProgram',UI)()
for sh in (v,f):gl('AttachShader',None,UI,UI)(prog,sh)
gl('LinkProgram',None,UI)(prog);ok=I();gl('GetProgramiv',None,UI,UI,P)(prog,0x8B82,C.byref(ok));assert ok.value
gl('UseProgram',None,UI)(prog);idx=gl('GetAttribLocation',I,UI,C.c_char_p)(prog,b'p');verts=(F*6)(-1,-1,3,-1,-1,3)
gl('Viewport',None,I,I,I,I)(0,0,W,H);gl('EnableVertexAttribArray',None,UI)(idx)
gl('VertexAttribPointer',None,UI,I,UI,C.c_ubyte,I,P)(idx,2,0x1406,0,0,verts)
def capture(prof):
 gl('Uniform1f',None,I,F)(gl('GetUniformLocation',I,UI,C.c_char_p)(prog,b'profile'),prof)
 gl('DrawArrays',None,UI,I,I)(4,0,3);buf=(C.c_ubyte*(W*H*4))();gl('ReadPixels',None,I,I,I,I,UI,UI,P)(0,0,W,H,0x1908,0x1401,buf);assert gl('GetError',UI)()==0
 return bytes(buf)
base,hi,lo=capture(-1),capture(1),capture(0)
def pixel(b,x,y):
 i=(y*W+x)*4;return b[i:i+3]
def delta(a,b):return max(abs(c-d) for c,d in zip(a,b))
for b in (hi,lo):
 # Same exact direction at -pi and +pi; sampling never depends on longitudinal chainage.
 assert max(delta(pixel(b,0,y),pixel(b,W-1,y)) for y in range(H))<=1
 def height(x):
  altered=[y for y in range(H) if delta(pixel(b,x,y),pixel(base,x,y))>=4];return max(altered)
 edge=[height(x) for x in range(W)]
 assert max(edge)-min(edge)>=13,('skyline silhouette too flat',min(edge),max(edge))
 assert not any(delta(pixel(b,x,y),pixel(base,x,y)) for y in list(range(6))+list(range(165,H)) for x in range(W)), 'top/bottom sky must remain unmodified'
 assert all(pixel(b,x,y)[0]>=pixel(b,x,y)[2] for y in range(65,102) for x in range(0,W,7))
 print('PASS: actual GLES', 'Ultra' if b is hi else 'Balanced',W*H,'rays; no wrap seam; horizon silhouette range',round(-.26+min(edge)*.62/196,3),'..',round(-.26+max(edge)*.62/196,3),'in vertical ray coordinate.')
assert hi!=lo,'Balanced must omit Ultra terrace detailing'
