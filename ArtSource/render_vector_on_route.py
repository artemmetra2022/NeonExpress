import ctypes as C, ctypes.util as U, math, sys, pathlib, numpy as np
from PIL import Image,ImageDraw
if len(sys.argv)!=2: raise SystemExit("usage: python3 ArtSource/render_vector_on_route.py /path/to/mesh-exports")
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
W,H=720,1280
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
# Playable courier geometry/animation data comes from the same binary as CC0Courier.
# Frame 7 of the actual Sprint_Loop (the same sample as its exported PLY).
import struct
def courier_pose():
 b=(ROOT/'Assets/Resources/VectorCourier.bytes').read_bytes();off=0
 def read(fmt):
  nonlocal off
  x=struct.unpack_from('<'+fmt,b,off);off+=struct.calcsize('<'+fmt);return x
 def string():
  nonlocal off
  n,=read('i');s=b[off:off+n].decode();off+=n;return s
 magic,nb=read('ii');assert magic==0x56435431 and nb==65
 parent=[];scales=[];bind=[]
 for k in range(nb):
  string();parent.append(read('i')[0]);a=read('3f4f3f');scales.append(a[7:]);bind.append(np.array(read('16f')).reshape(4,4))
 for _ in range(4):read('i3f')
 nl,=read('i');assert nl==2
 for lod in range(nl):
  nv,ni=read('ii')
  dtype=np.dtype([('pos','<f4',(3,)),('norm','<f4',(3,)),('color','u1',(4,)),('j','u1',(4,)),('w','<f4',(4,))])
  rec=np.frombuffer(b,dtype=dtype,count=nv,offset=off);off+=dtype.itemsize*nv
  ids=np.frombuffer(b,dtype='<i4',count=ni,offset=off).reshape(-1,3);off+=ni*4
  if lod==0:vert,tri=rec.copy(),ids.copy()
 nc,=read('i');chosen=None
 for _ in range(nc):
  name=string();duration,frames=read('fi')
  pose=np.frombuffer(b,dtype='<f4',count=frames*nb*7,offset=off).reshape(frames,nb,7);off+=frames*nb*28
  bounds=np.frombuffer(b,dtype='<f4',count=frames*2,offset=off).reshape(frames,2);off+=frames*8
  if name=='Sprint_Loop':chosen=(pose[7].copy(),bounds[7].copy())
 assert chosen is not None
 def rot(q):
  q=q/np.linalg.norm(q);x,y,z,w=q
  return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
 pose,bounds=chosen;mm=[]
 for j,p in enumerate(pose):
  m=np.eye(4);m[:3,:3]=rot(p[3:7])@np.diag(scales[j]);m[:3,3]=p[:3]
  mm.append(m if parent[j]<0 else mm[parent[j]]@m)
 T=np.stack([m@q for m,q in zip(mm,bind)])
 v=np.c_[vert['pos'],np.ones(len(vert))]
 pos=np.zeros((len(vert),3));norm=np.zeros_like(pos)
 for j in range(4):
  mat=T[vert['j'][:,j]]
  pos+=np.einsum('nij,nj->ni',mat,v)[:,:3]*vert['w'][:,j:j+1]
  norm+=np.einsum('nij,nj->ni',mat[:,:3,:3],vert['norm'])*vert['w'][:,j:j+1]
 norm/=np.maximum(1e-12,np.linalg.norm(norm,axis=1,keepdims=True))
 pos[:,1]+=.006-bounds[0]
 print('actual skinned courier',len(vert),'vertices',len(tri),'triangles; height',pos[:,1].min(),pos[:,1].max())
 return pos,norm,vert['color'].astype(float)/255,tri
vp,vn,vc,vt=courier_pose()
# Same physically inspired courier shader. ES2 derivatives extension for fwidth.
hero=(ROOT/'Assets/Art/SolarHeroCore.cginc').read_text()
hero=re.sub(r'\bfloat([234])\b',r'vec\1',hero).replace('lerp(','mix(').replace('frac(','fract(')
header="""#extension GL_OES_standard_derivatives : enable
precision highp float;float saturate(float x){return clamp(x,0.,1.);}vec3 saturate(vec3 x){return clamp(x,0.,1.);}
"""
hv="""attribute vec3 p;attribute vec3 n;attribute vec4 col;attribute vec3 track;attribute vec3 ln;uniform mat4 mvp;varying vec3 wp;varying vec3 nor;varying vec4 c;varying vec3 lp;varying vec3 lnorm;void main(){wp=p;nor=n;c=col;lp=track;lnorm=ln;gl_Position=mvp*vec4(p,1.);}"""
hf=header+hero+"""varying vec3 wp;varying vec3 nor;varying vec4 c;varying vec3 lp;varying vec3 lnorm;uniform vec3 camera;uniform float solar;void main(){gl_FragColor=vec4(nxHeroSurface(c.rgb,c.a,wp,nor,camera,lp,lnorm,solar,1.),1.);}"""
heroprog=program(hv,hf)
def render(mode,z,data,name):
 # FollowCamera.Desired and Aim in the middle lane at nominal settled chase position.
 zcam=z-5.05;x=camera(mode,zcam)[0];cam=np.array([x,3.05,zcam],dtype=np.float32);look=np.array([camera(mode,z+7.7)[0],1.34,z+7.7])
 fw=normalize(look-cam);r=normalize(np.cross([0,1,0],fw));up=np.cross(fw,r)
 view=np.eye(4);view[:3,:3]=np.stack([r,up,-fw]);view[:3,3]=-view[:3,:3]@cam;near=.10;far=270.
 fov=2*math.atan(math.tan(math.radians(24.5))/max(.42,W/H));fov=max(math.radians(53),min(math.radians(89),fov));s=1/math.tan(fov/2)
 proj=np.array([[s/(W/H),0,0,0],[0,s,0,0],[0,0,-(far+near)/(far-near),-2*far*near/(far-near)],[0,0,-1,0]])
 mvp=np.ascontiguousarray((proj@view).T,dtype=np.float32)
 # Camera sky matches the real view projection; same core sky shader.
 clear(0x4000|0x100);dis(0x0B71);use(skyprog);uf(loc(skyprog,b'theme'),mode+2);u3(loc(skyprog,b'forward'),*fw);u3(loc(skyprog,b'right'),*(r*(math.tan(fov/2)*W/H/.57)));u3(loc(skyprog,b'up'),*(up*(math.tan(fov/2)/.76)))
 q=np.array([[-1,-1],[1,-1],[1,1],[-1,-1],[1,1],[-1,1]],dtype=np.float32);a=attr(skyprog,b'p');enable(a);ptr(a,2,0x1406,0,0,q.ctypes.data);draw(4,0,6);disable(a)
 # Recycled 384m geometry must also be present beyond the period boundary.
 copy=data.copy();copy[:,2]+=384;copy[:,12]+=384;hazards=np.fromfile(P/f"hazard-{mode}.bin",dtype="<f4").reshape(-1,13);data=np.ascontiguousarray(np.concatenate([data,copy,hazards]),dtype=np.float32)
 ena(0x0B71);use(meshprog);uf(loc(meshprog,b'theme'),mode+2);u3(loc(meshprog,b'camera'),*cam);u3(loc(meshprog,b'trackCamera'),0,3.05,zcam);um(loc(meshprog,b'mvp'),1,0,mvp.ctypes.data)
 for key,n,off in [(b'p',3,0),(b'n',3,12),(b'col',4,24),(b'track',3,40)]:
  a=attr(meshprog,key);enable(a);ptr(a,n,0x1406,0,52,data.ctypes.data+off)
 draw(4,0,len(data))
 for key in [b'p',b'n',b'col',b'track']:disable(attr(meshprog,key))
 # Unity yaw follows the same centered ribbon tangent (sample-based derivative).
 yaw=math.atan((camera(mode,z+2)[0]-camera(mode,z-2)[0])*.25)
 ca,si=math.cos(yaw),math.sin(yaw);rot=np.array([[ca,0,si],[0,1,0],[-si,0,ca]])
 heroPos=vp@rot.T+np.array([camera(mode,z)[0],0,z]);heroN=vn@rot.T
 data2=np.ascontiguousarray(np.c_[heroPos,heroN,vc,vp,vn][vt.reshape(-1)],dtype=np.float32)
 use(heroprog);u3(loc(heroprog,b'camera'),*cam);uf(loc(heroprog,b'solar'),float(mode));um(loc(heroprog,b'mvp'),1,0,mvp.ctypes.data)
 for key,n,off in [(b'p',3,0),(b'n',3,12),(b'col',4,24),(b'track',3,40),(b'ln',3,52)]:
  a=attr(heroprog,key);enable(a);ptr(a,n,0x1406,0,64,data2.ctypes.data+off)
 draw(4,0,len(data2))
 for key in [b'p',b'n',b'col',b'track',b'ln']:disable(attr(heroprog,key))
 pixels=np.empty((H,W,4),dtype=np.uint8);gl('ReadPixels',None,I,I,I,I,UI,UI,Pvoid)(0,0,W,H,0x1908,0x1401,pixels.ctypes.data)
 Image.fromarray(pixels[::-1,:,:3]).save(P/name)
for mode,z in [(0,72.),(1,330.)]:
 render(mode,z,geometry(mode),f'vector-route-{mode}.png')
