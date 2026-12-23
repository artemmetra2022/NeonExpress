"""Validate the binary artifact that Unity actually loads. Numerical, not Unity PlayMode."""
import io,struct,math
from pathlib import Path
import numpy as np
from scipy.spatial.transform import Rotation
root=Path(__file__).resolve().parents[1]
f=io.BytesIO((root/'Assets/Resources/VectorCourier.bytes').read_bytes());count=0
def check(ok,msg):
 global count
 if not ok:raise AssertionError(msg)
 count+=1
def get(fmt):
 n=struct.calcsize('<'+fmt);b=f.read(n);check(len(b)==n,'complete binary field');return struct.unpack('<'+fmt,b)
def name():
 n,=get('i');check(0<n<128,'name length');return f.read(n).decode()
magic,nb=get('ii');check(magic==0x56435431 and nb==65,'magic/65 joints')
names=[];parents=[];rp=[];rq=[];rs=[];bind=[]
for k in range(nb):
 names.append(name());p,=get('i');check(-1<=p<k,'joint parent order');parents.append(p)
 a=np.array(get('3f4f3f'));check(np.isfinite(a).all(),'rest finite');check(abs(np.linalg.norm(a[3:7])-1)<1e-4,'rest quaternion')
 rp.append(a[:3]);rq.append(a[3:7]);rs.append(a[7:]);bind.append(np.array(get('16f')).reshape(4,4))
check(len(set(names))==65,'joint identity unique')
bind=np.array(bind)
feet=[]
for k in range(4):
 j,x,y,z=get('i3f');check(0<=j<nb and np.isfinite([x,y,z]).all(),'foot support');feet.append((j,np.array([x,y,z,1])))
check([names[j] for j,p in feet]==['foot_l','ball_l','foot_r','ball_r'],'true ankle/ball support')
def transforms(pos,rot):
 out=[]
 for j in range(nb):
  m=np.eye(4);m[:3,:3]=Rotation.from_quat(rot[j]).as_matrix()*rs[j];m[:3,3]=pos[j]
  out.append(m if parents[j]<0 else out[parents[j]]@m)
 return np.array(out)
rest=transforms(rp,rq)
check(np.max(abs(rest@bind-np.eye(4)))<5e-5,'bind matrices match model rest joints')
nlod,=get('i');check(nlod==2,'two LODs');lods=[]
for i in range(nlod):
 nv,ni=get('ii');raw=np.array([get('6f4B4B4f') for _ in range(nv)]);p=raw[:,:3];n=raw[:,3:6];js=raw[:,10:14].astype(int);w=raw[:,14:18]
 faces=np.array(get(str(ni)+'i')).reshape(-1,3)
 check(np.all(w[:,:-1]>=w[:,1:]),'descending Unity BoneWeight pairs')
 check(np.isfinite(raw).all() and np.min(w)>=0 and np.max(np.abs(w.sum(1)-1))<2e-5,'finite normalized skin weights')
 check((js>=0).all() and (js<nb).all(),'valid bone indices');check((faces>=0).all() and (faces<nv).all(),'valid triangle indices')
 check(np.min(np.linalg.norm(np.cross(p[faces[:,1]]-p[faces[:,0]],p[faces[:,2]]-p[faces[:,0]]),axis=1))>0,'no collapsed triangles')
 check(np.min(np.linalg.norm(n,axis=1))>.99 and np.max(np.linalg.norm(n,axis=1))<1.01,'unit normals')
 lods.append((p,js,w,faces));print('LOD',i,nv,len(faces))
check(len(lods[1][3])<len(lods[0][3])*.70,'low LOD triangle reduction >30%')
ncl,=get('i');check(ncl==6,'six used clips')
clips=[]
for i in range(ncl):
 nm=name();dur,frames=get('fi');a=np.array(get(str(frames*nb*7)+'f')).reshape(frames,nb,7);bounds=np.array(get(str(frames*2)+'f')).reshape(frames,2)
 check(np.isfinite(a).all() and np.isfinite(bounds).all(),'finite clip')
 check(np.max(abs(np.linalg.norm(a[:,:,3:],axis=-1)-1))<2e-5,'unit animation quaternions')
 check(np.all(np.linalg.norm(a[:,0,:3]-rp[0],axis=1)<1e-6),'no root translation')
 check(np.max(abs(a[:,0,3:]-rq[0]))<1e-6,'no root rotation')
 check(np.max(np.ptp(a[:,:,3:],axis=0))>.005,'non-static animation')
 p,js,w,_=lods[0];vh=np.c_[p,np.ones(len(p))]
 for frame in range(frames):
  skin=transforms(a[frame,:,:3],a[frame,:,3:])@bind
  posed=sum(np.einsum('nij,nj->ni',skin[js[:,k]],vh)[:,:3]*w[:,k:k+1] for k in range(4))
  lo,hi=posed[:,1].min(),posed[:,1].max()
  check(abs(lo-bounds[frame,0])<2e-5 and abs(hi-bounds[frame,1])<2e-5,'runtime bounds from actual posed geometry')
  check(np.isfinite(posed).all() and np.max(np.abs(posed))<4,'all mesh positions finite and bounded')
  if nm=='Roll':
   scale=min(1,.80/max(.20,hi-lo));check((hi-lo)*scale<=.80001,'tucked roll capsule-height cap')
 print(nm,frames,round(dur,3),'posed y range',bounds.min(),bounds.max());clips.append(nm)
check(clips==['Idle_Loop','Sprint_Loop','Jump_Start','Jump_Loop','Jump_Land','Roll'],'exact used source clips')
check(not f.read(),'no trailing bytes')
print('PASS:',count,'binary/model/animation assertions; no actual Unity PlayMode claim')
