import ctypes as C, ctypes.util as U, math, sys, pathlib, numpy as np
from PIL import Image,ImageDraw
if len(sys.argv)!=2: raise SystemExit("usage: python3 ArtSource/render_frontiers.py /path/to/mesh-exports")
P=pathlib.Path(sys.argv[1]).resolve(); ROOT=pathlib.Path(__file__).resolve().parents[1]
E=C.CDLL(U.find_library('EGL'));G=C.CDLL(U.find_library('GLESv2')); I=C.c_int;F=C.c_float;Pvoid=C.c_void_p;UI=C.c_uint

def fn(lib,n,restype,*types):
 f=getattr(lib,n);f.argtypes=types;f.restype=restype;return f
getproc=fn(E,'eglGetProcAddress',Pvoid,C.c_char_p)
platform=C.CFUNCTYPE(Pvoid,UI,Pvoid,Pvoid)(getproc(b'eglGetPlatformDisplayEXT'));disp=platform(0x31DD,None,None)
assert disp and fn(E,'eglInitialize',I,Pvoid,Pvoid,Pvoid)(disp,None,None)
assert fn(E,'eglBindAPI',I,UI)(0x30A0)
attrs=(I*15)(0x3024,8,0x3023,8,0x3022,8,0x3021,8,0x3025,24,0x3033,1,0x3040,4,0x3038)
config=Pvoid();n=I();assert fn(E,'eglChooseConfig',I,Pvoid,Pvoid,Pvoid,I,Pvoid)(disp,attrs,C.byref(config),1,C.byref(n)) and n.value
W,H=720,960
surf=fn(E,'eglCreatePbufferSurface',Pvoid,Pvoid,Pvoid,Pvoid)(disp,config,(I*5)(0x3057,W,0x3056,H,0x3038));ctx=fn(E,'eglCreateContext',Pvoid,Pvoid,Pvoid,Pvoid,Pvoid)(disp,config,None,(I*3)(0x3098,2,0x3038));assert fn(E,'eglMakeCurrent',I,Pvoid,Pvoid,Pvoid,Pvoid)(disp,surf,surf,ctx)

def gl(n,r,*ts):return fn(G,'gl'+n,r,*ts)
shader=gl('CreateShader',UI,UI); source=gl('ShaderSource',None,UI,I,Pvoid,Pvoid); comp=gl('CompileShader',None,UI); get=gl('GetShaderiv',None,UI,UI,Pvoid); log=gl('GetShaderInfoLog',None,UI,I,Pvoid,Pvoid)
def compile(s,kind):
 a=shader(kind);src=C.c_char_p(s.encode());source(a,1,C.byref(src),None);comp(a);ok=I();get(a,0x8B81,C.byref(ok));msg=C.create_string_buffer(8192);log(a,8192,None,msg)
 if not ok.value:raise RuntimeError(msg.value.decode())
 return a

def program(v,f):
 a=gl('CreateProgram',UI)();attach=gl('AttachShader',None,UI,UI);attach(a,compile(v,0x8B31));attach(a,compile(f,0x8B30));gl('LinkProgram',None,UI)(a);ok=I();gl('GetProgramiv',None,UI,UI,Pvoid)(a,0x8B82,C.byref(ok));assert ok.value;return a
core=(ROOT/'Assets/Art/FrontiersCore.cginc').read_text();night=(ROOT/'Assets/Art/NightglassCore.cginc').read_text();import re
noise=night[night.index('float nxSq'):night.index('float3 nxSky')]
core=re.sub(r'\bfloat([234])\b',r'vec\1',noise+core).replace('lerp(','mix(').replace('frac(','fract(').replace('atan2(','atan(')
core='''precision highp float; float saturate(float x){return clamp(x,0.,1.);} vec3 saturate(vec3 x){return clamp(x,0.,1.);}''' + core
# Same shader functions, translated type names and HLSL scalar saturate/lerp/frac/atan2 to GLSL ES.
v='''attribute vec3 p;attribute vec3 n;attribute vec4 col;attribute vec3 track;uniform mat4 mvp;varying vec3 wp;varying vec3 nor;varying vec4 c;varying vec3 tr;void main(){wp=p;nor=n;c=col;tr=track;gl_Position=mvp*vec4(p,1.);}'''
f=core+'''\nvarying vec3 wp;varying vec3 nor;varying vec4 c;varying vec3 tr;uniform vec3 camera;uniform vec3 trackCamera;uniform float theme;void main(){gl_FragColor=vec4(nxFrontierSurface(c.rgb,c.a,1.,tr,nor,trackCamera,length(wp-camera),theme,1.),1.);}'''
skyv='''attribute vec2 p;varying vec2 uv;void main(){uv=p;gl_Position=vec4(p,0.,1.);}'''
skyf=core+'''\nvarying vec2 uv;uniform float theme;uniform vec3 forward;uniform vec3 right;uniform vec3 up;void main(){vec3 dir=normalize(forward+uv.x*right*.57+uv.y*up*.76);gl_FragColor=vec4(nxFrontierSky(dir,theme,1.),1.);}'''
meshprog=program(v,f);skyprog=program(skyv,skyf)
use=gl('UseProgram',None,UI);loc=gl('GetUniformLocation',I,UI,C.c_char_p);attr=gl('GetAttribLocation',I,UI,C.c_char_p);enable=gl('EnableVertexAttribArray',None,UI);disable=gl('DisableVertexAttribArray',None,UI);ptr=gl('VertexAttribPointer',None,UI,I,UI,C.c_ubyte,I,Pvoid)
uf=gl('Uniform1f',None,I,F);u3=gl('Uniform3f',None,I,F,F,F);um=gl('UniformMatrix4fv',None,I,I,C.c_ubyte,Pvoid)
draw=gl('DrawArrays',None,UI,I,I);viewport=gl('Viewport',None,I,I,I,I);viewport(0,0,W,H)
clear=gl('Clear',None,UI);ena=gl('Enable',None,UI);dis=gl('Disable',None,UI)
def camera(mode,z):
 knots=[[0,3.8,9,12.4,11.8,6.1,0,-3.6,-4,.9,4.2,2.1],[0,-2.8,-9.6,-15.8,-16,-10.4,-3.1,3.7,9.9,12.8,10,4.1]][mode];knots=np.array(knots)
 s=np.asarray(z)/32.;i=np.floor(s).astype(int);t=s-i;p=knots[i%12];q=knots[(i+1)%12];m=(q-knots[(i-1)%12])*.5;n=(knots[(i+2)%12]-p)*.5
 A=2*p-2*q+m+n;B=-3*p+3*q-2*m-n
 return ((A*t+B)*t+m)*t+p,(3*A*t*t+2*B*t+m)/32.
def normalize(x):return x/np.linalg.norm(x)
def geometry(mode):
 parts=[]
 for i in range(12):
  b=(P/f'{mode}_{i}.bin').read_bytes();nv,ni=np.frombuffer(b,dtype=np.int32,count=2);v=np.frombuffer(b,dtype=np.float32,count=nv*10,offset=8).reshape(nv,10).copy();ind=np.frombuffer(b,dtype=np.int32,offset=8+nv*40,count=ni);v[:,2]+=i*32;tr=v[:,:3].copy();off,sl=camera(mode,v[:,2]);tr[:,0]-=off;parts.append(np.concatenate([v,tr],axis=1)[ind])
 return np.ascontiguousarray(np.concatenate(parts),dtype=np.float32)
def render(mode,z,data,name):
 x=camera(mode,z)[0];cam=np.array([x,3.1,z],dtype=np.float32);look=np.array([camera(mode,z+10)[0]+(4.6 if mode==0 else -8.5),2.0 if mode==0 else 3.9,z+10]);fw=normalize(look-cam);r=normalize(np.cross([0,1,0],fw));up=np.cross(fw,r)
 # OpenGL camera looks toward -z, use physical +z heading; right uses cross(forward,up).
 view=np.eye(4);view[:3,:3]=np.stack([r,up,-fw]);view[:3,3]=-view[:3,:3]@cam;near=.10;far=160.;fov=math.radians(70);s=1/math.tan(fov/2);proj=np.array([[s/(W/H),0,0,0],[0,s,0,0],[0,0,-(far+near)/(far-near),-2*far*near/(far-near)],[0,0,-1,0]])
 mvp=np.ascontiguousarray((proj@view).T,dtype=np.float32);clear(0x4000|0x100);dis(0x0B71);use(skyprog);uf(loc(skyprog,b'theme'),mode+2);u3(loc(skyprog,b'forward'),*fw);u3(loc(skyprog,b'right'),*r);u3(loc(skyprog,b'up'),*up);q=np.array([[-1,-1],[1,-1],[1,1],[-1,-1],[1,1],[-1,1]],dtype=np.float32);a=attr(skyprog,b'p');enable(a);ptr(a,2,0x1406,0,0,q.ctypes.data);draw(4,0,6);disable(a)
 ena(0x0B71);use(meshprog);uf(loc(meshprog,b'theme'),mode+2);u3(loc(meshprog,b'camera'),*cam);u3(loc(meshprog,b'trackCamera'),0,3.1,z);um(loc(meshprog,b'mvp'),1,0,mvp.ctypes.data)
 for key,n,off in [(b'p',3,0),(b'n',3,12),(b'col',4,24),(b'track',3,40)]:
  a=attr(meshprog,key);enable(a);ptr(a,n,0x1406,0,52,data.ctypes.data+off)
 draw(4,0,len(data))
 for key in [b'p',b'n',b'col',b'track']:disable(attr(meshprog,key))
 pixels=np.empty((H,W,4),dtype=np.uint8);gl('ReadPixels',None,I,I,I,I,UI,UI,Pvoid)(0,0,W,H,0x1908,0x1401,pixels.ctypes.data)
 im=Image.fromarray(pixels[::-1,:,:3]);im.save(P/name)
for mode in [0,1]:
 data=geometry(mode)
 render(mode,1.8,data,f"props-detail-{mode}.png")
