"""Neon Express original converter. Accepts the two CC0 source GLBs as data, no third-party code."""
import os,sys,struct,json,math,io
import numpy as np
from PIL import Image
from scipy.spatial.transform import Rotation as R
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
src=os.path.join(ROOT,'source')
class GLB:
 def __init__(self,path):
  self.folder=os.path.dirname(path)
  d=open(path,'rb').read()
  if d[:4]==b'glTF':
   n=struct.unpack_from('<I',d,12)[0];self.j=json.loads(d[20:20+n]);self.b=d[28+n:]
  else:
   self.j=json.loads(d);self.b=open(os.path.join(self.folder,self.j['buffers'][0]['uri']),'rb').read()
 def access(self,k):
  a=self.j['accessors'][k];cnt=a['count'];sz={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']];dt=np.dtype({5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']])
  if 'bufferView' not in a:return np.zeros((cnt,sz),dtype=dt)
  v=self.j['bufferViews'][a['bufferView']];off=v.get('byteOffset',0)+a.get('byteOffset',0);stride=v.get('byteStride',sz*dt.itemsize)
  x=np.ndarray((cnt,sz),dtype=dt,buffer=self.b,offset=off,strides=(stride,dt.itemsize)).copy()
  return x
 def image(self,i):
  source=self.j['images'][i]
  if 'uri' in source:return np.asarray(Image.open(os.path.join(self.folder,source['uri'])).convert('RGB'))
  v=self.j['bufferViews'][source['bufferView']];o=v.get('byteOffset',0);return np.asarray(Image.open(io.BytesIO(self.b[o:o+v['byteLength']])).convert('RGB'))
base=GLB(src+'/raw/Superhero_Male_FullBody.gltf');anim=GLB(src+'/raw/UAL1_Standard.glb')
joints=base.j['skins'][0]['joints'];nodes=base.j['nodes'];anodes=anim.j['nodes'];names=[nodes[i]['name'] for i in joints];amap={n['name']:i for i,n in enumerate(anodes)}
assert set(names)==set(anodes[i]['name'] for i in anim.j['skins'][0]['joints'])
par={child:i for i,n in enumerate(nodes) for child in n.get('children',[])}
parents=[joints.index(par[i]) if par.get(i) in joints else -1 for i in joints]
def pval(n):return np.array(n.get('translation',[0,0,0]),np.float64)
def qval(n):return np.array(n.get('rotation',[0,0,0,1]),np.float64)
def sval(n):return np.array(n.get('scale',[1,1,1]),np.float64)
p0=np.array([pval(nodes[i]) for i in joints]);q0=np.array([qval(nodes[i]) for i in joints]);s0=np.array([sval(nodes[i]) for i in joints])
ap0=np.array([pval(anodes[amap[n]]) for n in names]);aq0=np.array([qval(anodes[amap[n]]) for n in names])
bind=base.access(base.j['skins'][0]['inverseBindMatrices']).reshape((-1,4,4)).transpose(0,2,1)
S=np.diag([-1,1,1,1])
# Reflection leaves +Z forward; reverse every triangle for Unity winding.
def reflectp(p):return p*np.array([-1,1,1])
def reflectq(q):return q*np.array([1,-1,-1,1])
bind=np.stack([S@m@S for m in bind])
V=[];N=[];C=[];J=[];W=[];F=[]
def append(v,n,c,j,w,f):
 off=sum(len(a) for a in V);V.append(v);N.append(n);C.append(c);J.append(j);W.append(w);F.append(f+off)
def tint_body(v,n,tex):
 # Tailored graphite/teal race suit, reflective collar and strong orange utility accent.
 x,y,z=v.T; ax=np.abs(x)
 col=np.zeros((len(v),4),np.uint8)
 base=np.stack([np.full(len(v),27.),np.full(len(v),50.),np.full(len(v),62.)],1)
 panel=(y>1.02)&(y<1.53)&(ax<.29);base[panel]=[29,106,117]
 side=(ax>.24)&(y>.99)&(y<1.45);base[side]=[41,78,87]
 lower=(y<.93)&(y>.115);base[lower]=[30,50,59]
 # Conceal footwear, palms and entire torso; neck/head remains skin.
 dark=(y<.14)|(ax>.69);base[dark]=[24,32,39]
 # Segmented arm/leg utility cuffs, shoulders, gusseted bright accents.
 cuff=((ax>.64)&(ax<.70)&(y>1.20))|((y>.13)&(y<.185)&(ax<.24))
 knees=(y>.42)&(y<.58)&(ax<.32)&(z>.018)
 stripe=(np.abs(ax-.17)<.027)&(y>.19)&(y<.78)&(z<-.015)
 waist=(y>.91)&(y<.965)&(ax<.25)
 shoulder=(y>1.39)&(y<1.52)&(ax>.155)&(ax<.31)
 accent=cuff|stripe|waist|shoulder
 base[knees]=[53,81,91];base[accent]=[225,222,48]
 # Original source texture channels drive subtle surface shading, not bare skin on body.
 modulation=.78+.30*np.mean(tex,axis=1)/170
 base*=modulation[:,None]
 skin=(y>1.59)&(ax<.13)
 hair=skin&(y>1.765)&(z<.075)
 base[skin]=tex[skin];base[hair]=[36,42,45]
 col[:,:3]=np.clip(base,0,255).astype('u1');col[:,3]=90
 col[dark,3]=115;col[accent,3]=215;col[knees,3]=150;col[skin,3]=32;col[hair,3]=60
 return col
for m in base.j['meshes']:
 for p in m['primitives']:
  at=p['attributes'];v=base.access(at['POSITION']);n=base.access(at['NORMAL']);uv=base.access(at['TEXCOORD_0']);js=base.access(at['JOINTS_0']).astype('u1');w=base.access(at['WEIGHTS_0']);f=base.access(p['indices']).reshape(-1,3)
  mat=base.j['materials'][p['material']];it=base.j['textures'][mat['pbrMetallicRoughness']['baseColorTexture']['index']]['source'];im=base.image(it); u=np.clip((uv[:,0]*(im.shape[1]-1)).astype(int),0,im.shape[1]-1); vv=np.clip((uv[:,1]*(im.shape[0]-1)).astype(int),0,im.shape[0]-1);tex=im[vv,u]
  if p['material']==2:c=tint_body(v,n,tex)
  else:c=np.c_[tex,np.repeat(60 if p['material']==0 else 185,len(v))].astype('u1')
  append(reflectp(v),reflectp(n),c,js,w,f[:,[0,2,1]])
# Original compact backpack shell and product hardware. Coordinates in Unity rest space,
# face along +Z and pack lies behind -Z. Rigid chest bone weights.
def box(center,half,col,bone):
 a=np.array(center);d=np.array(half);verts=[];norms=[];faces=[]
 for axis in range(3):
  for sign in (-1,1):
   n=np.zeros(3);n[axis]=sign;u=np.zeros(3);u[(axis+1)%3]=1;v=np.cross(n,u)
   du=d[(axis+1)%3];dv=d[(axis+2)%3];c=a+n*d[axis];off=len(verts)
   verts.extend([c-u*du-v*dv,c+u*du-v*dv,c+u*du+v*dv,c-u*du+v*dv]);norms.extend([n]*4);faces.extend([[off,off+2,off+1],[off,off+3,off+2]])
 n=len(verts);js=np.zeros((n,4),dtype='u1');js[:,0]=names.index(bone);w=np.zeros((n,4),dtype='f4');w[:,0]=1
 append(np.array(verts),np.array(norms),np.tile(np.array(col,'u1'),(n,1)),js,w,np.array(faces))
box((0,1.30,-.192),(.117,.158,.060),(38,64,76,150),'spine_03')
box((0,1.32,-.258),(.087,.112,.008),(47,97,111,150),'spine_03')
box((0,1.38,-.268),(.071,.011,.003),(236,146,43,245),'spine_03')
box((0,1.24,-.268),(.062,.014,.003),(55,237,204,245),'spine_03')
# Belt buckle and shoulder badges have actual surface relief.
box((0,.948,.113),(.049,.022,.018),(53,78,82,215),'pelvis')
for sign in [-1,1]:
 box((sign*.119,1.36,-.105),(.028,.095,.020),(37,47,51,115),'spine_03')
# Athletic footwear: rounded continuous shell with firm sole and articulated toe
# weights, all original geometry over the CC0 base. No external texture or script.
def shoe(side):
 sign=-1 if side=='l' else 1; foot=names.index('foot_'+side);ball=names.index('ball_'+side)
 for shell,cy,ry,rx,rz,col in [
  ('sole',.008,.023,.070,.154,[20,31,37,115]),
  ('upper',.043,.061,.071,.151,[43,91,102,150]),
  ('toe',.027,.036,.068,.091,[225,222,48,150])]:
  verts=[];norms=[];faces=[];weights=[];ids=[]
  zoff=.056 if shell=='toe' else -.008;cx=sign*.132
  for i in range(7):
   th=math.pi*i/6
   for j in range(12):
    ph=math.tau*j/12;n=np.array([math.sin(th)*math.cos(ph),math.cos(th),math.sin(th)*math.sin(ph)])
    p=np.array([cx,cy,zoff])+n*np.array([rx,ry,rz]);p[1]=max(-.013,p[1]);verts.append(p);norms.append(n)
    t=np.clip((p[2]-.035)/.075,0,1);ids.append([foot,ball,0,0]);weights.append([1-t,t,0,0])
  for i in range(6):
   for j in range(12):
    a=i*12+j;b=i*12+(j+1)%12;c=a+12;d=b+12
    faces.extend([[a,c,b],[b,c,d]])
  append(np.array(verts),np.array(norms),np.tile(np.array(col,'u1'),(len(verts),1)),np.array(ids,'u1'),np.array(weights,'f4'),np.array(faces))
for side in ('l','r'):shoe(side)
# Concatenate, normalize weights. Each skin joint retains exact glTF inverse bind matrix.
v=np.concatenate(V).astype('f4');n=np.concatenate(N).astype('f4');c=np.concatenate(C);js=np.concatenate(J);w=np.concatenate(W).astype('f4');f=np.concatenate(F).astype('i4')
w/=np.maximum(w.sum(1,keepdims=True),1e-8)
# Unity BoneWeight requires descending weights. Keep each original ID attached
# to its exact weight; stable sorting also makes equal-weight ties reproducible.
oldj=js.copy();oldw=w.copy();order=np.argsort(-w,axis=1,kind='stable')
js=np.take_along_axis(js,order,axis=1);w=np.take_along_axis(w,order,axis=1)
assert np.all(w[:,:-1]>=w[:,1:])
inverse=np.argsort(order,axis=1)
assert np.array_equal(np.take_along_axis(js,inverse,axis=1),oldj)
assert np.array_equal(np.take_along_axis(w,inverse,axis=1),oldw)
assert np.max(np.abs(w.sum(1)-1))<2e-6
def nondegenerate(v,f):
 return f[np.linalg.norm(np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]),axis=1)>1e-10]
f=nondegenerate(v,f)
def lod(step):
 # Preserve seam/skin categories and features; only clusters sharing dominant joint and material.
 if step==0:return v,n,c,js,w,f
 q=np.floor(v/step+.5).astype('i4'); key=np.c_[q,js[np.arange(len(v)),w.argmax(1)],c[:,3],(c[:,0]>180).astype(int)]
 _,ident,remap=np.unique(key,axis=0,return_index=True,return_inverse=True)
 f2=remap[f];valid=(f2[:,0]!=f2[:,1])&(f2[:,1]!=f2[:,2])&(f2[:,0]!=f2[:,2]);f2=f2[valid]
 _,unique=np.unique(np.sort(f2,axis=1),axis=0,return_index=True);f2=f2[np.sort(unique)]
 return v[ident],n[ident],c[ident],js[ident],w[ident],nondegenerate(v[ident],f2)
lods=[lod(0),lod(.014)]
# Sample CC0 clips at 30Hz with source rotation deltas retargeted to model rest.
clips=[]
clipnames=['Idle_Loop','Sprint_Loop','Jump_Start','Jump_Loop','Jump_Land','Roll']
for name in clipnames:
 a=next(a for a in anim.j['animations'] if a['name']==name)
 chans={}
 duration=0
 for ch in a['channels']:
  s=a['samplers'][ch['sampler']];t=anim.access(s['input']).ravel();y=anim.access(s['output'])
  duration=max(duration,float(t[-1]));chans[(ch['target']['node'],ch['target']['path'])]=(t,y)
 frames=max(2,int(math.ceil(duration*30))+1);times=np.linspace(0,duration,frames);P=np.broadcast_to(p0,(frames,len(names),3)).copy();Q=np.broadcast_to(q0,(frames,len(names),4)).copy()
 for j,namebone in enumerate(names):
  node=amap[namebone];rot=chans.get((node,'rotation'));tr=chans.get((node,'translation'))
  if rot:
   t,y=rot;y=y.astype(float);y/=np.maximum(np.linalg.norm(y,axis=1,keepdims=True),1e-9)
   for k in range(1,len(y)):
    if np.dot(y[k-1],y[k])<0:y[k]*=-1
   interp=np.stack([np.interp(times,t,y[:,i]) for i in range(4)],1);interp/=np.linalg.norm(interp,axis=1,keepdims=True)
   Q[:,j]=(R.from_quat(q0[j])*R.from_quat(aq0[j]).inv()*R.from_quat(interp)).as_quat()
  if tr and namebone=='pelvis':
   t,y=tr;P[:,j]+=np.stack([np.interp(times,t,y[:,i]) for i in range(3)],1)-ap0[j]
 # Keep run direction and position driven solely by the CharacterController.
 P[:,0]=p0[0];Q[:,0]=q0[0]
 clips.append((name,duration,reflectp(P).astype('f4'),reflectq(Q).astype('f4')))
def skin_positions(P,Q):
 mats=[]
 for j in range(len(names)):
  m=np.eye(4);m[:3,:3]=R.from_quat(Q[j]).as_matrix();m[:3,3]=P[j]
  mats.append(m if parents[j]<0 else mats[parents[j]]@m)
 skin=np.stack([m@b for m,b in zip(mats,bind)])
 vh=np.c_[v,np.ones(len(v))];p=np.zeros((len(v),3))
 for k in range(4):p+=np.einsum('nij,nj->ni',skin[js[:,k]],vh)[:,:3]*w[:,k:k+1]
 return p
out=ROOT+'/Assets/Resources/VectorCourier.bytes'
with open(out,'wb') as o:
 def pack(fmt,*args):o.write(struct.pack('<'+fmt,*args))
 def string(s):b=s.encode();pack('i',len(b));o.write(b)
 pack('ii',0x56435431,len(names))
 for j,name in enumerate(names):
  string(name);pack('i',parents[j]);pack('3f4f3f',*reflectp(p0[j]),*reflectq(q0[j]),*s0[j]);o.write(bind[j].astype('<f4').tobytes())
 # Real skin support points (in foot bone local coords) computed from rest model geometry.
 for side in ['l','r']:
  b=names.index('foot_'+side); candidates=np.where((js[np.arange(len(v)),w.argmax(1)]==b)&(v[:,1]<.08))[0]
  assert len(candidates)>5
  lo=candidates[np.argmin(v[candidates,2])];hi=candidates[np.argmax(v[candidates,2])]
  toe=names.index('ball_'+side);tc=np.where((js[np.arange(len(v)),w.argmax(1)]==toe)&(v[:,1]<.11))[0]
  if len(tc):hi=tc[np.argmax(v[tc,2])]
  else:toe=b
  for joint,point in ((b,v[lo]),(toe,v[hi])):pack('i3f',joint,*(bind[joint]@np.r_[point,1])[:3])
 pack('i',len(lods))
 for vv,nn,cc,jj,ww,ff in lods:
  pack('ii',len(vv),ff.size)
  for i in range(len(vv)):pack('6f4B4B4f',*vv[i],*nn[i],*cc[i],*jj[i],*ww[i])
  o.write(ff.astype('<i4').tobytes())
 pack('i',len(clips))
 for name,dur,pp,qq in clips:
  string(name);pack('fi',dur,len(pp));o.write(np.concatenate([pp,qq],2).astype('<f4').tobytes())
  bounds=[]
  for p0,q0 in zip(pp,qq):
   posed=skin_positions(p0,q0);bounds.extend([float(posed[:,1].min()),float(posed[:,1].max())])
  o.write(np.asarray(bounds,dtype='<f4').tobytes())
print('joints',len(names),'LODs',[(len(l[0]),len(l[5])) for l in lods],'clips',[(n,round(d,3),len(p)) for n,d,p,q in clips], 'bytes',os.path.getsize(out))
# CPU-skin a faithful preview mesh using the identical runtime samples and bind matrices.
def pose_preview(clip,index,path):
 _,_,P,Q=clip; p=skin_positions(P[index],Q[index])
 # put visually grounded pose on the floor; export model in Blender Z-up (Unity +Z toward -Y).
 p[:,1]-=p[:,1].min();p=p[:,[0,2,1]]*np.array([1,-1,1])
 with open(path,'w') as f0:
  f0.write('ply\nformat ascii 1.0\nelement vertex %d\nproperty float x\nproperty float y\nproperty float z\nproperty uchar red\nproperty uchar green\nproperty uchar blue\nelement face %d\nproperty list uchar int vertex_indices\nend_header\n'%(len(p),len(f)))
  for pos,col in zip(p,c):f0.write('%.6f %.6f %.6f %d %d %d\n'%(*pos,*col[:3]))
  for face in f:f0.write('3 %d %d %d\n'%tuple(face[[0,2,1]]))
for name,index in [('Idle_Loop',12),('Sprint_Loop',7),('Jump_Loop',5),('Roll',20)]:
 clip=next(c for c in clips if c[0]==name);pose_preview(clip,min(index,len(clip[2])-1),ROOT+'/'+name+'.ply')
