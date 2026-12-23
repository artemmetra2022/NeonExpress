import ctypes as C, ctypes.util as U, math, sys, pathlib, numpy as np
from PIL import Image,ImageDraw
if len(sys.argv)!=8: raise SystemExit("usage: python3 ArtSource/render_lava_distance_comparison.py mesh-dir output-dir old-shader old-lava-bin new-lava-bin width height")
P=pathlib.Path(sys.argv[1]).resolve(); OUT=pathlib.Path(sys.argv[2]).resolve(); OUT.mkdir(parents=True,exist_ok=True); ROOT=pathlib.Path(__file__).resolve().parents[1]
E=C.CDLL(U.find_library('EGL'));G=C.CDLL(U.find_library('GLESv2')); I=C.c_int;F=C.c_float;Pvoid=C.c_void_p;UI=C.c_uint

def fn(lib,n,restype,*types):
 f=getattr(lib,n);f.argtypes=types;f.restype=restype;return f
getproc=fn(E,'eglGetProcAddress',Pvoid,C.c_char_p)
platform=C.CFUNCTYPE(Pvoid,UI,Pvoid,Pvoid)(getproc(b'eglGetPlatformDisplayEXT'));disp=platform(0x31DD,None,None)
assert disp and fn(E,'eglInitialize',I,Pvoid,Pvoid,Pvoid)(disp,None,None)
assert fn(E,'eglBindAPI',I,UI)(0x30A0)
attrs=(I*15)(0x3024,8,0x3023,8,0x3022,8,0x3021,8,0x3025,24,0x3033,1,0x3040,4,0x3038)
config=Pvoid();n=I();assert fn(E,'eglChooseConfig',I,Pvoid,Pvoid,Pvoid,I,Pvoid)(disp,attrs,C.byref(config),1,C.byref(n)) and n.value
W,H=int(sys.argv[6]),int(sys.argv[7])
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
# Independent GPU shadow caster pass + PCF receiver proof. The actual engine's
# native shadow implementation is tested separately; this is a reference GLES run.
SHADOW_N=1024
ORTHO_WIDTH=48.0
BIAS=0.00018
NORMAL_BIAS=.045
STRENGTH_DAY=.80
STRENGTH_NIGHT=.72
UV_STEP=1.0/SHADOW_N
DIRECTION_FAR=230.
def gen(n):
 i=UI();gl(n,None,I,Pvoid)(1,C.byref(i));return i.value
bindTex=gl('BindTexture',None,UI,UI);bindFbo=gl('BindFramebuffer',None,UI,UI);bindRb=gl('BindRenderbuffer',None,UI,UI)
tex=gen('GenTextures');bindTex(0x0de1,tex)
for key,val in [(0x2801,0x2600),(0x2800,0x2600),(0x2802,0x812f),(0x2803,0x812f)]:gl('TexParameteri',None,UI,UI,I)(0x0de1,key,val)
gl('TexImage2D',None,UI,I,I,I,I,I,UI,UI,Pvoid)(0x0de1,0,0x1908,SHADOW_N,SHADOW_N,0,0x1908,0x1401,None)
fbo=gen('GenFramebuffers');bindFbo(0x8d40,fbo)
gl('FramebufferTexture2D',None,UI,UI,UI,UI,I)(0x8d40,0x8ce0,0x0de1,tex,0)
rb=gen('GenRenderbuffers');bindRb(0x8d41,rb)
gl('RenderbufferStorage',None,UI,UI,I,I)(0x8d41,0x81a5,SHADOW_N,SHADOW_N)
gl('FramebufferRenderbuffer',None,UI,UI,UI,UI)(0x8d40,0x8d00,0x8d41,rb)
assert gl('CheckFramebufferStatus',UI,UI)(0x8d40)==0x8cd5,"shadow framebuffer unsupported"
bindFbo(0x8d40,0)
depthprog=program("""attribute vec3 p;uniform mat4 shadowMvp;
void main(){gl_Position=shadowMvp*vec4(p,1.);}""","""precision highp float;
void main(){
 float d=clamp(gl_FragCoord.z,0.,.999999);
 vec3 e=fract(d*vec3(1.,255.,65025.));e-=e.yzz*vec3(1./255.,1./255.,0.);
 gl_FragColor=vec4(e,1.);
}""")
runtimeCore=(ROOT/'Assets/Art/UltraShadowCore.cginc').read_text().split('// A single optional UV2 channel')[0]+'\n#endif\n'
runtimeCore=re.sub(r'\bfloat([234])\b',r'vec\1',runtimeCore).replace('_WorldSpaceLightPos0.xyz','lightDir')
shadowFun="""
uniform sampler2D shadowTex;uniform mat4 shadowMvp;uniform vec3 lightDir,sampleR,sampleU,receiverCamera;uniform float depthScale;
uniform float shadowOn,shadowStrength,maskOnly,uvStep,bias,normalBias;
float shadowDepth(vec2 uv){return dot(texture2D(shadowTex,uv).rgb,vec3(1.,1./255.,1./65025.));}
float compareFiltered(vec2 uv,vec2 origin,float zz,vec2 grad){
 vec2 cell=uv/uvStep-.5, f=fract(cell), base=(floor(cell)+.5)*uvStep;
 vec2 p00=base,p10=base+vec2(uvStep,0.),p01=base+vec2(0.,uvStep),p11=base+vec2(uvStep);
 float a=step(zz+dot(grad,p00-origin),shadowDepth(p00));
 float b=step(zz+dot(grad,p10-origin),shadowDepth(p10));
 float c=step(zz+dot(grad,p01-origin),shadowDepth(p01));
 float d=step(zz+dot(grad,p11-origin),shadowDepth(p11));
 return mix(mix(a,b,f.x),mix(c,d,f.x),f.y);
}
float nxReferenceShadow(vec3 p,vec3 n){
 if(shadowOn<.5)return 1.;
 vec3 norm=normalize(n);float facing=dot(norm,lightDir);if(facing<.05)return 1.;float slope=1.-clamp(facing,0.,1.);
 vec4 q=shadowMvp*vec4(p+norm*normalBias,1.);
 vec3 proj=q.xyz/q.w*.5+.5;float zz=proj.z-bias*(1.+slope*1.6);
 if(proj.x<.012||proj.x>.988||proj.y<.012||proj.y>.988||proj.z<=0.||proj.z>=1.)return 1.;
 float lit=0.;
 for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){
   vec2 duv=vec2(float(x),float(y))*uvStep;
   
   // Receiver-plane depth bias: compare each offset against its depth on the
   // tangent plane, not the centre fragment, which avoids false acne on roads.
   vec2 dzdu=vec2(dot(norm,sampleR),dot(norm,sampleU))*depthScale/max(facing,.10);
   lit+=compareFiltered(proj.xy+duv,proj.xy,zz,dzdu);
 }
 float edge=smoothstep(.012,.065,min(min(proj.x,1.-proj.x),min(proj.y,1.-proj.y)));
 return mix(1.,lit/9.,edge*(1.-smoothstep(41.,48.,distance(p,receiverCamera))));
}
""" + runtimeCore + """
vec3 shadowFinish(vec3 base,float visibility,float tag,vec3 norm,float route,bool actor){
 if(maskOnly>.5)return vec3(visibility);
 // Unity AutoLight attenuation includes Light.shadowStrength; our reference
 // depth comparison maps to the identical attenuation before shared mixer.
 float attenuation=1.-shadowStrength*(1.-visibility);
 float protect=actor?nxHeroShadowProtection(tag):nxTransitShadowProtection(tag,1.,1.);
 return nxApplyShadow(base,attenuation,norm,route,protect);
}
"""
# Same PCF function for environment, hazard and skinned-character receivers.
fs=core+shadowFun+"""varying vec3 wp;varying vec3 nor;varying vec4 c;varying vec3 tr;uniform vec3 camera;uniform vec3 trackCamera;uniform float theme;
void main(){vec3 base=nxFrontierSurface(c.rgb,c.a,1.,tr,nor,trackCamera,length(wp-camera),theme,1.);
 float vis=nxReferenceShadow(wp,nor);gl_FragColor=vec4(shadowFinish(base,vis,c.a,nor,theme,false),1.);}"""
hfs=header+hero+shadowFun+"""varying vec3 wp;varying vec3 nor;varying vec4 c;varying vec3 lp;varying vec3 lnorm;uniform vec3 camera;uniform float solar,theme;
void main(){vec3 base=nxHeroSurfaceKey(c.rgb,c.a,wp,nor,camera,lp,lnorm,solar,1.,normalize(lightDir));
 float vis=nxReferenceShadow(wp,nor);gl_FragColor=vec4(shadowFinish(base,vis,c.a,nor,theme,true),1.);}"""
meshShadowProg=program(v,fs);heroShadowProg=program(hv,hfs)
def transform(pos,target,up):
 fw=normalize(target-pos);r=normalize(np.cross(up,fw));u=np.cross(fw,r)
 view=np.eye(4);view[:3,:3]=np.stack([r,u,-fw]);view[:3,3]=-view[:3,:3]@pos
 return view,fw,r,u
def err():
 c=gl('GetError',UI)()
 assert c==0,f'OpenGL {hex(c)}'
def bindAttrib(prog,name,array,components,stride,offset):
 a=attr(prog,name)
 if a<0:return None
 enable(a);ptr(a,components,0x1406,0,stride,array.ctypes.data+offset);return a
def sendMesh(prog,mesh,hero=False):
 layout=[(b'p',3,0),(b'n',3,12),(b'col',4,24),(b'track',3,40)]
 if hero:layout.append((b'ln',3,52))
 ids=[bindAttrib(prog,k,mesh,n,64 if hero else 52,o) for k,n,o in layout]
 draw(4,0,len(mesh))
 for a in ids:
  if a is not None:disable(a)
ACTIVE_CAMERA=None
def centerView(mode,z,data,lane=0):
 if ACTIVE_CAMERA is not None:
  cam=np.array([ACTIVE_CAMERA['cam_x'],ACTIVE_CAMERA['cam_y'],ACTIVE_CAMERA['cam_z']],dtype=np.float32);look=np.array([ACTIVE_CAMERA['aim_x'],ACTIVE_CAMERA['aim_y'],ACTIVE_CAMERA['aim_z']]);zcam=float(cam[2])
 else:
  zcam=z-5.05;x=camera(mode,zcam)[0]+lane*2.25*.36;cam=np.array([x,3.05,zcam],dtype=np.float32);look=np.array([camera(mode,z+7.7)[0]+lane*2.25*.24,1.34,z+7.7])
 view,fw,r,u=transform(cam,look,np.array([0,1,0]));near=.1;far=270.
 fov=2*math.atan(math.tan(math.radians(24.5))/max(.42,W/H));fov=max(math.radians(53),min(math.radians(89),fov));s=1/math.tan(fov/2)
 proj=np.array([[s/(W/H),0,0,0],[0,s,0,0],[0,0,-(far+near)/(far-near),-2*far*near/(far-near)],[0,0,-1,0]])
 mvp=np.ascontiguousarray((proj@view).T,dtype=np.float32)
 return cam,zcam,mvp,fw,r,u,fov
def runnerData(mode,z,lane=.0):
 yaw=math.atan((camera(mode,z+2)[0]-camera(mode,z-2)[0])*.25)
 ca,si=math.cos(yaw),math.sin(yaw);rot=np.array([[ca,0,si],[0,1,0],[-si,0,ca]])
 heroPos=vp@rot.T+np.array([camera(mode,z)[0]+lane*2.25,0,z]);heroN=vn@rot.T
 return np.ascontiguousarray(np.c_[heroPos,heroN,vc,vp,vn][vt.reshape(-1)],dtype=np.float32)
def shadowMatrix(mode,z,L):
 target=np.array([camera(mode,z+17)[0],3,z+17])
 eye=target+L*100
 view,*_=transform(eye,target,np.array([0,1,0]))
 half=ORTHO_WIDTH/2.;near=.1;far=DIRECTION_FAR
 proj=np.array([[1/half,0,0,0],[0,1/half,0,0],[0,0,-2/(far-near),-(far+near)/(far-near)],[0,0,0,1.]])
 return np.ascontiguousarray((proj@view).T,dtype=np.float32)
clearColor=gl('ClearColor',None,F,F,F,F)
readPixels=gl('ReadPixels',None,I,I,I,I,UI,UI,Pvoid)
def depthPass(mat,data,heroData):
 bindTex(0x0de1,0);bindFbo(0x8d40,fbo);viewport(0,0,SHADOW_N,SHADOW_N)
 ena(0x0b71);clearColor(1,1,1,1);clear(0x4000|0x100);use(depthprog);um(loc(depthprog,b'shadowMvp'),1,0,mat.ctypes.data)
 for arr,st in [(data,52),(heroData,64)]:
  a=bindAttrib(depthprog,b'p',arr,3,st,0);draw(4,0,len(arr));disable(a)
 err();bindFbo(0x8d40,0)
def setupReceiver(prog,cam,mat,L,mvp,strength,enabled,mask):
 use(prog);um(loc(prog,b'mvp'),1,0,mvp.ctypes.data);um(loc(prog,b'shadowMvp'),1,0,mat.ctypes.data)
 u3(loc(prog,b'lightDir'),*L);u3(loc(prog,b'camera'),*cam);u3(loc(prog,b'receiverCamera'),*cam)
 sampleR=normalize(np.cross([0,1,0],-L));sampleU=np.cross(-L,sampleR)
 u3(loc(prog,b'sampleR'),*sampleR);u3(loc(prog,b'sampleU'),*sampleU)
 uf(loc(prog,b'depthScale'),ORTHO_WIDTH/(DIRECTION_FAR-.1))
 for key,value in [(b'shadowOn',enabled),(b'shadowStrength',strength),(b'maskOnly',mask),(b'uvStep',UV_STEP),(b'bias',BIAS),(b'normalBias',NORMAL_BIAS)]:uf(loc(prog,key),float(value))
 gl('ActiveTexture',None,UI)(0x84c0);bindTex(0x0de1,tex);gl('Uniform1i',None,I,I)(loc(prog,b'shadowTex'),0)
def cameraPass(mode,z,mat,L,data,heroData,enabled,mask,heroVisible=True,lane=0):
 cam,zcam,mvp,fw,r,u,fov=centerView(mode,z,data,lane)
 viewport(0,0,W,H);clearColor(1,1,1,1);clear(0x4000|0x100);dis(0x0b71)
 if not mask:
  use(skyprog);uf(loc(skyprog,b'theme'),mode+2);u3(loc(skyprog,b'forward'),*fw);u3(loc(skyprog,b'right'),*(r*(math.tan(fov/2)*W/H/.57)));u3(loc(skyprog,b'up'),*(u*(math.tan(fov/2)/.76)))
  q=np.array([[-1,-1],[1,-1],[1,1],[-1,-1],[1,1],[-1,1]],dtype=np.float32);a=bindAttrib(skyprog,b'p',q,2,0,0);draw(4,0,6);disable(a)
 strength=STRENGTH_DAY if mode else STRENGTH_NIGHT
 ena(0x0b71)
 setupReceiver(meshShadowProg,cam,mat,L,mvp,strength,enabled,mask);uf(loc(meshShadowProg,b'theme'),mode+2);u3(loc(meshShadowProg,b'trackCamera'),float(cam[0]-camera(mode,zcam)[0]),float(cam[1]),zcam);sendMesh(meshShadowProg,data)
 if heroVisible:
  setupReceiver(heroShadowProg,cam,mat,L,mvp,strength,enabled,mask);uf(loc(heroShadowProg,b'solar'),float(mode));uf(loc(heroShadowProg,b'theme'),mode+2);sendMesh(heroShadowProg,heroData,True)
 err()
 pixels=np.empty((H,W,4),dtype=np.uint8);readPixels(0,0,W,H,0x1908,0x1401,pixels.ctypes.data)
 return pixels[::-1,:,:3].copy()
def shadowProof(mode,z,shot):
 data=geometry(mode);copy=data.copy();copy[:,2]+=384;copy[:,12]+=384;hazards=np.fromfile(P/f'hazard-{shot}.bin',dtype='<f4').reshape(-1,13)
 data=np.ascontiguousarray(np.concatenate([data,copy,hazards]),dtype=np.float32);runner=runnerData(mode,z)
 L=normalize(np.array([.63,.66,-.41] if mode else [-.47,.72,-.38]))
 mat=shadowMatrix(mode,z,L);depthPass(mat,data,runner)
 off=cameraPass(mode,z,mat,L,data,runner,0,False);on=cameraPass(mode,z,mat,L,data,runner,1,False);mask=cameraPass(mode,z,mat,L,data,runner,1,True,False)
 # Move the actual posed character one lane (2.25 m) in the caster pass only.
 # The receiver capture excludes the visible character so changed pixels are shadows
 # on environment, rather than differences in the drawn character silhouette.
 moved=runnerData(mode,z,-1);depthPass(mat,data,moved);maskMove=cameraPass(mode,z,mat,L,data,moved,1,True,False)
 # A separate dynamic-light probe changes only azimuth 20°.
 a=math.radians(20);c,s=math.cos(a),math.sin(a);L2=np.array([L[0]*c+L[2]*s,L[1],L[2]*c-L[0]*s]);mat2=shadowMatrix(mode,z,L2)
 depthPass(mat2,data,runner);maskSun=cameraPass(mode,z,mat2,L2,data,runner,1,True,False)
 for name,arr in [('off',off),('on',on),('mask',mask),('moved-mask',maskMove),('relight-mask',maskSun)]:
  Image.fromarray(arr).save(OUT/f'shadow-{shot}-{name}.png')
 delta=np.max(np.abs(off.astype(int)-on.astype(int)),axis=2)
 dynamic=np.abs(mask[:,:,0].astype(int)-maskMove[:,:,0].astype(int));light=np.abs(mask[:,:,0].astype(int)-maskSun[:,:,0].astype(int))
 result={'map':mode,'chainage':z,'pixels':W*H,'changed>=3':int(np.count_nonzero(delta>=3)),'shadowCoverage':int(np.count_nonzero(mask[:,:,0]<247)),
  'maxRGBDelta':int(delta.max()),'partialPCF':int(np.count_nonzero((mask[:,:,0]>3)&(mask[:,:,0]<247))),
  'laneMoveMaskDelta>=12':int(np.count_nonzero(dynamic>=12)),'lightAzimuthMaskDelta>=12':int(np.count_nonzero(light>=12))}
 assert result['changed>=3']>1000 and result['laneMoveMaskDelta>=12']>40 and result['lightAzimuthMaskDelta>=12']>1000,result
 print(result,flush=True)
 return result


# Direct comparison: same background, camera, character, illumination, GPU renderer,
# only actual old/new lava shader and mesh change. Use each own no-lava capture
# as the control. A dark extra edge does not count in the molten-colour metric.
import json,hashlib
oldShader=pathlib.Path(sys.argv[3]).resolve()
newShader=ROOT/'Assets/Art/CanyonLava.shader'
oldMesh=pathlib.Path(sys.argv[4]).resolve()
newMesh=pathlib.Path(sys.argv[5]).resolve()
def glsl(text):
 return re.sub(r'\bfloat([234])\b',r'vec\1',text).replace('lerp(','mix(').replace('frac(','fract(')
def lavaProgram(path):
 lac=path.read_text();helpers=lac.split('// NX_LAVA_HELPERS_BEGIN')[1].split('// NX_LAVA_HELPERS_END')[0]
 helpers=helpers[helpers.index(' float lavaHash'):]
 body=lac[lac.index(' float2 u=i.uv'):lac.index(' fixed4 c=fixed4(col,1);')]
 body=body.replace('i.uv','coord').replace('_Time.y','clock').replace('i.relief','relief')
 body=glsl(body);helpers=glsl(helpers)
 wave=''
 if '// NX_LAVA_VERTEX_BEGIN' in lac:
  wave=glsl(lac.split('// NX_LAVA_VERTEX_BEGIN')[1].split('// NX_LAVA_VERTEX_END')[0])
 else:wave='float lavaDisplacement(vec2 uv,float t){return 0.;}'
 vertex="""precision highp float;attribute vec3 p;attribute vec2 uv;uniform mat4 mvp;uniform float clock;varying vec2 coord;varying float relief;"""+wave+"""void main(){coord=uv;vec3 pp=p;pp.y+=lavaDisplacement(uv,clock);relief=pp.y;gl_Position=mvp*vec4(pp,1.);}"""
 fragment="""precision highp float; float saturate(float x){return clamp(x,0.,1.);} varying vec2 coord;varying float relief;uniform float clock;"""+helpers+"""void main(){"""+body+"""gl_FragColor=vec4(col,1.);}"""
 return program(vertex,fragment)
programs=(lavaProgram(oldShader),lavaProgram(newShader))
meshes=tuple(np.ascontiguousarray(np.fromfile(p,dtype='<f4').reshape(-1,5)) for p in (oldMesh,newMesh))
def metrics(out,base,distance,version,t):
 delta=np.max(np.abs(out.astype(int)-base.astype(int)),axis=2)
 diff=delta>=6
 rgb=out.astype(int);b=base.astype(int)
 # Strong incandescent-red/orange with enough actual colour difference from
 # the same pixel of bare road. Targets molten material, not black basalt.
 bright=diff&(rgb[:,:,0]>=205)&(rgb[:,:,1]>=65)&(rgb[:,:,0]>rgb[:,:,2]*1.45)
 # Further avoid classifying barely changed sandstone/amber: a bright pixel
 # must also increase red by at least 22/255 or decrease its blue by 24/255.
 bright&=((rgb[:,:,0]-b[:,:,0]>=22)|(b[:,:,2]-rgb[:,:,2]>=24))
 yy,xx=np.where(diff);bY,bX=np.where(bright)
 return {'distance':distance,'version':version,'time':t,'changedPixels':int(diff.sum()),'moltenPixels':int(bright.sum()),
  'moltenWidth':int(bX.max()-bX.min()+1) if bX.size else 0,'moltenHeight':int(bY.max()-bY.min()+1) if bY.size else 0,
  'totalWidth':int(xx.max()-xx.min()+1) if xx.size else 0,'totalHeight':int(yy.max()-yy.min()+1) if yy.size else 0}
def lavaComparison(z,clock,save,lane=0,beam=False):
 data=geometry(1);copy=data.copy();copy[:,2]+=384;copy[:,12]+=384;data=np.ascontiguousarray(np.concatenate([data,copy]),dtype=np.float32)
 if beam:
   # Exact same C# exported pooled Canyon encounter geometry. At 112m the
   # beam at 113m occupies centre lane; player position is adjacent lane.
   hazards=np.fromfile(P/'hazard-2.bin',dtype='<f4').reshape(-1,13)
   data=np.ascontiguousarray(np.concatenate([data,hazards]),dtype=np.float32)
 runner=runnerData(1,z,lane);L=normalize(np.array([.63,.66,-.41]));mat=shadowMatrix(1,z,L);depthPass(mat,data,runner)
 _,_,mvp,*_=centerView(1,z,data,lane)
 result=[]
 fixMode=bool(os.environ.get('NX_BEAM_FIX')) if ACTIVE_CAMERA is not None else False
 for version,prog,mesh in zip(('042','043'),programs,meshes):
  # Material-only test keeps the complete beam in BOTH versions. Fixed
  # regression uses actual production policy from exported C# trace, and
  # only candidate beauty excludes passed beam triangles. Depth pass above
  # always retains exactly the same geometry (native ShadowsOnly semantics).
  hide=bool(fixMode and version=='043' and ACTIVE_CAMERA['passed_beam_hide']>0.5)
  beauty=data
  if hide:
   subset=np.fromfile(P/'hazard-2-beam-113.bin',dtype='<f4').reshape(-1,13)
   raw=data.tobytes();key=subset.tobytes();at=raw.find(key)
   assert at>=0 and at%52==0 and raw.find(key,at+1)==-1
   begin=at//52;beauty=np.ascontiguousarray(np.concatenate([data[:begin],data[begin+len(subset):]]),dtype=np.float32)
  else:subset=np.empty((0,13),dtype=np.float32)
  # Count actual visible courier pixels separately; the shadow caster still
  # includes the courier and beam while the comparison removes only courier beauty.
  heroPixels=None
  if fixMode:
   noHero=cameraPass(1,z,mat,L,beauty,runner,1,False,heroVisible=False,lane=lane)
  base=cameraPass(1,z,mat,L,beauty,runner,1,False,lane=lane)
  if fixMode:heroPixels=int(np.count_nonzero(np.max(np.abs(base.astype(int)-noHero.astype(int)),axis=2)>=3))
  use(prog);um(loc(prog,b'mvp'),1,0,mvp.ctypes.data);uf(loc(prog,b'clock'),clock)
  a=bindAttrib(prog,b'p',mesh,3,20,0);b=bindAttrib(prog,b'uv',mesh,2,20,12)
  draw(4,0,len(mesh));disable(a);disable(b);err()
  pix=np.empty((H,W,4),dtype=np.uint8);readPixels(0,0,W,H,0x1908,0x1401,pix.ctypes.data);out=pix[::-1,:,:3].copy()
  distance=int(round(ACTIVE_CAMERA["ahead_label"])) if ACTIVE_CAMERA is not None else 142-int(z)
  if save:
   suffix=("-fix" if fixMode else "-smooth")+str(int(ACTIVE_CAMERA["speed"])) if ACTIVE_CAMERA else ("-beam" if beam else "")
   Image.fromarray(out).save(OUT/f'{version}-lava-{distance}m-{W}{suffix}.png')
   Image.fromarray(base).save(OUT/f'{version}-road-{distance}m-{W}{suffix}.png')
  m=metrics(out,base,distance,version,clock);m['lane']=lane;m['beam']=beam
  if ACTIVE_CAMERA is not None:
   m.update(ACTIVE_CAMERA);m['lane_state']=int(ACTIVE_CAMERA['lane'])
  if fixMode:m.update({'beamBeautyHidden':hide,'beamBeautyRemovedTriangles':len(subset)//3,'heroVisiblePixels':heroPixels,'shadowCasterUnchanged':True})
  result.append(m)
 print(W,distance,clock,result,flush=True)
 return result
rows=[]
import os,csv
trace=os.environ.get('NX_CAMERA_CSV')
if trace:
 with open(trace) as f:
  for row in csv.DictReader(f):
   ACTIVE_CAMERA={k:float(v) for k,v in row.items()}
   rows.extend(lavaComparison(ACTIVE_CAMERA['runner_z'],1.7,True,ACTIVE_CAMERA['track_x']/2.25,True))
 ACTIVE_CAMERA=None
else:
 for z in [112.,118.,130.,136.]:
  for t in ([.4,1.7,3.8] if z<120 else [1.7]):
   rows.extend(lavaComparison(z,t,t==1.7))
 rows.extend(lavaComparison(112.,1.7,True,1,True))
stats={'size':[W,H],'comparisons':rows,'oldShaderSHA256':hashlib.sha256(oldShader.read_bytes()).hexdigest(),
 'oldMeshSHA256':hashlib.sha256(oldMesh.read_bytes()).hexdigest(),'newShaderSHA256':hashlib.sha256(newShader.read_bytes()).hexdigest(),
 'newMeshSHA256':hashlib.sha256(newMesh.read_bytes()).hexdigest(),
 'proof':'same environment, actual runtime lava meshes and shaders, no signs/HUD, GLES reference, not Unity'}
(OUT/f'lava-metrics-{W}{"-fixed" if trace and os.environ.get("NX_BEAM_FIX") else "-smoothed" if trace else ""}.json').write_text(json.dumps(stats,indent=2))
