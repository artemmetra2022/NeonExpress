"""Original authored human scale sculpture. No imported model or external art.
Generates the existing SolarHeroes binary format, 2 alternatives, 11 joint meshes with smooth, weighted jacket sleeves.
The preview tools use these exact vertices and normals, not a separate concept model."""
from pathlib import Path
import math,struct
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.spatial.transform import Rotation
from scipy.ndimage import gaussian_filter1d
import argparse
DETAIL=1.0
out=None
BOD,LH,RH,LK,RK,LA,RA,LE,RE,LF,RF=range(11);TAU=math.tau
# Alpha is a deliberate material family, not transparency (all objects opaque).
PALETTE={
 'skin':('D6A181',32),'skinWarm':('C5886F',32),'skinCool':('B98671',32),
 'skinShade':('A66D5C',32),'lip':('9E625D',32),'lipLight':('C18680',32),
 'ear':('BE896E',32),'eyebrow':('52392C',60),'hair':('483129',60),'hairLight':('86583B',60),
 'eyeWhite':('CABEB2',185),'iris':('53766C',185),'pupil':('152524',185),'lash':('443331',60),
 'jacket':('486F71',90),'jacketDark':('284B50',90),'jacketLight':('8BA4A0',90),
 'stitch':('98A6A1',90),'ochre':('C28B4F',90),'ochreDark':('875D3A',90),
 'pants':('566166',90),'pantsLight':('697477',90),'pantsDark':('39464B',90),
 'cream':('DAD6C2',90),'canvas':('9BA79F',90),'leather':('6C5448',115),
 'rubber':('2D343B',115),'tread':('43484C',115),'ink':('29353C',90),'pine':('3F575A',90),
 'guard':('3B4549',150),'shell':('B58B4B',150),'shellLight':('DBC19A',150),'shellDark':('345259',150),
 'visor':('344C56',185),'visorLight':('557985',185),'visorEdge':('202B31',115),
 'metal':('A6A5A0',215),'blackMetal':('515D5F',215),'reflect':('CBDACF',215),
 'signal':('C5E5D6',245),'rust':('A86542',90),'bag':('977758',90), 'aqua':('45C6B9',90),'raceOchre':('E2AE57',90),'reflectCool':('A2E3D4',215),
}
def color(k):
 if isinstance(k,str):
  h,a=PALETTE[k];return np.array([int(h[i:i+2],16) for i in [0,2,4]]+[a],float)
 return np.asarray(k,float)
def blend(a,b,t):return color(a)+(color(b)-color(a))*np.asarray(t)[...,None]
def unit(x):
 x=np.asarray(x,float);return x/np.maximum(np.linalg.norm(x,axis=-1,keepdims=True),1e-14)
class Mesh:
 def __init__(self):self.p=[];self.n=[];self.c=[];self.i=[]
 def add(self,p,n,idx,col):
  p=np.asarray(p);n=unit(n);idx=np.asarray(idx).reshape(-1,3)
  cross=np.cross(p[idx[:,1]]-p[idx[:,0]],p[idx[:,2]]-p[idx[:,0]])
  keep=np.linalg.norm(cross,axis=1)>1.2e-8;idx=idx[keep];cross=cross[keep]
  flip=np.einsum('ij,ij->i',cross,n[idx].sum(1))<0;idx[flip]=idx[flip][:,[0,2,1]]
  off=len(self.p);self.p.extend(p);self.n.extend(n);self.i.extend((idx.flatten()+off))
  c=color(col)
  if c.ndim==1:c=np.tile(c,(len(p),1))
  assert len(c)==len(p),(len(c),len(p))
  self.c.extend(np.clip(np.rint(c),0,255).astype('u1'))
def rot(e):
 return Rotation.from_euler('yxz',[e[1],e[0],e[2]],degrees=True).as_matrix()
def grid(m,points,col,closed=True,tipcaps=False,hint=None):
 p=np.asarray(points);ny,nx=p.shape[:2];c0=color(col)
 if DETAIL<.9 and ny>=24 and nx>=24:
  # Lower density periodic surface points and keep all open boundaries.
  iy=np.unique(np.rint(np.linspace(0,ny-1,max(12,int(ny*.84)))).astype(int))
  ix=np.unique(np.rint(np.linspace(0,nx if closed else nx-1,max(16,int(nx*.84)),endpoint=not closed)).astype(int)%nx)
  p=p[iy][:,ix];ny,nx=p.shape[:2]
  if c0.ndim>1:c0=c0[iy][:,ix]
 c=col=c0
 n=np.zeros_like(p)
 for j in range(ny):
  dy=p[min(j+1,ny-1)]-p[max(0,j-1)]
  da=np.roll(p[j],-1,axis=0)-np.roll(p[j],1,axis=0)
  if not closed:da[0]=p[j,1]-p[j,0];da[-1]=p[j,-1]-p[j,-2]
  v=np.cross(dy,da)
  if hint is not None:
   h=hint(p[j]);flip=np.einsum('ij,ij->i',v,h)<0;v[flip]*=-1
  n[j]=unit(v)
 i=[]
 for j in range(ny-1):
  for k in range(nx if closed else nx-1):
   a=j*nx+k;b=j*nx+(k+1)%nx;c=(j+1)*nx+k;d=(j+1)*nx+(k+1)%nx;i.extend((a,c,d,a,d,b))
 c=color(col)
 if c.ndim>1:c=c.reshape(-1,4)
 m.add(p.reshape(-1,3),n.reshape(-1,3),i,c)
 if tipcaps and closed:
  for j,sgn in [(0,-1),(-1,1)]:
   a=p[j];normal=unit(a.mean(0)-p[1 if j==0 else -2].mean(0))
   cc=c if c.ndim==1 else c.reshape(ny,nx,4)[j].mean(0)
   v=np.vstack([a,a.mean(0)]);nn=np.tile(normal,(nx+1,1));idx=[x for k in range(nx) for x in (nx,k,(k+1)%nx)]
   m.add(v,nn,idx,cc)
def profile(rows):
 a=np.array([list(r) if len(r)==5 else list(r)+[0,0] for r in rows],float)
 return PchipInterpolator(a[:,0],a[:,1:],axis=0),a[:,0].min(),a[:,0].max()
def loft(m,rows,mat,segments=40,ny=32,fold=0.,seed=0.,angle=(0,0,0),origin=(0,0,0),custom=None):
 # Detail-aware sampling: reserve dense subdivisions for facial relief, not hidden seams.
 if segments<95:segments=max(8,int(segments*.72));ny=max(6,int(ny*.70))
 else:segments=92;ny=76
 segments=max(7,int(segments*DETAIL));ny=max(5,int(ny*DETAIL))
 f,lo,hi=profile(rows);ys=np.linspace(lo,hi,ny);th=np.arange(segments)*TAU/segments;r=f(ys)
 Y,T=np.meshgrid(ys,th,indexing='ij')
 rx=r[:,0,None];rz=r[:,1,None];cx=r[:,2,None];cz=r[:,3,None]
 ripple=fold*(.45*np.sin(6*T+Y*43+seed)+.26*np.sin(11*T-Y*78+seed*3)+.19*np.sin(3*T+Y*29))
 # Keep articulation overlaps smooth; folds are very small, correlated cloth relief.
 X=cx+(rx+ripple)*np.cos(T);Z=cz+(rz+ripple)*np.sin(T)
 P=np.stack([X,Y,Z],axis=2)
 if custom:P=custom(P,Y,T)
 R=rot(angle);Q=P@R.T+origin
 C=mat(Y,T,P) if callable(mat) else mat
 grid(m,Q,C,True,True)
 return f
def ell(m,pos,size,mat,angle=(0,0,0),segments=26,ny=18):
 sx,sy,sz=np.array(size)*.5
 a=np.linspace(-math.pi*.5+.004,math.pi*.5-.004,ny)
 rows=[(float(sy*math.sin(v)),float(sx*math.cos(v)),float(sz*math.cos(v))) for v in a]
 return loft(m,rows,mat,segments,ny,angle=angle,origin=pos)
def box(m,p,s,mat,r=.01,e=(0,0,0),sub=3):
 half=np.array(s)*.5;r=max(.0001,min(r,min(half)*.96));sub=max(1,sub-1);sub=1 if DETAIL<.9 else sub;pts=[];ns=[];idx=[]
 def coords(h):
  k=np.linspace(0,r,sub+1);return np.unique(np.r_[-h+k,h-k[::-1]])
 for axis,f,g in ((0,1,2),(1,2,0),(2,0,1)):
  for sign in (-1,1):
   q=[];n=[];fco=coords(half[f]);gco=coords(half[g]);nf=len(fco);ng=len(gco)
   for a in fco:
    for b in gco:
     v=np.zeros(3);v[axis]=sign*half[axis];v[f]=a;v[g]=b
     core=np.clip(v,-(half-r),half-r);u=unit(v-core);q.append(core+u*r);n.append(u)
   o=len(pts);pts.extend(q);ns.extend(n)
   for i in range(nf-1):
    for j in range(ng-1):
     a=o+i*ng+j;b=a+1;c=a+ng;d=c+1;idx.extend((a,b,d,a,d,c))
 R=rot(e);m.add(np.asarray(pts)@R.T+p,np.asarray(ns)@R.T,idx,mat)
def tube(m,points,radii,mat,segments=12,ny=None):
 points=np.asarray(points);radii=np.asarray(radii,float);t=np.r_[0,np.cumsum(np.linalg.norm(np.diff(points,axis=0),axis=1))]
 f=PchipInterpolator(t,points,axis=0);fr=PchipInterpolator(t,radii)
 segments=max(6,int(segments*DETAIL));tt=np.linspace(0,t[-1],max(5,int((ny or max(4,len(points)*4))*DETAIL)));q=f(tt);rr=np.maximum(.0005,fr(tt))
 rings=[];normals=[];prev=None
 for i in range(len(q)):
  tang=unit(q[min(i+1,len(q)-1)]-q[max(i-1,0)])
  # Parallel transport is stable along finger, hair, seam paths.
  axis=np.array([0.,0.,1.]) if prev is None else prev
  if abs(np.dot(axis,tang))>.95:axis=np.array([1.,0.,0.])
  x=unit(axis-np.dot(axis,tang)*tang);y=unit(np.cross(tang,x));prev=x
  a=np.arange(segments)*TAU/segments;rrr=np.cos(a)[:,None]*x+np.sin(a)[:,None]*y
  rings.append(q[i]+rr[i]*rrr);normals.append(rrr)
 # Use analytic outward tube normals to avoid twists on curved paths.
 p=np.asarray(rings);n=np.asarray(normals);idx=[]
 for j in range(len(p)-1):
  for k in range(segments):
   a=j*segments+k;b=j*segments+(k+1)%segments;c=(j+1)*segments+k;d=(j+1)*segments+(k+1)%segments;idx.extend((a,c,d,a,d,b))
 m.add(p.reshape(-1,3),n.reshape(-1,3),idx,mat)
 for j,sgn in [(0,-1),(-1,1)]:
  a=p[j];normal=unit(a.mean(0)-p[1 if j==0 else -2].mean(0));v=np.vstack([a,a.mean(0)])
  m.add(v,np.tile(normal,(segments+1,1)),[x for k in range(segments) for x in (segments,k,(k+1)%segments)],mat)
def seam(m,pts,r,mat='stitch',segments=8):
 if len(pts)<2:return
 tube(m,pts,[r]*len(pts),mat,segments,ny=max(3,len(pts)))
def ellipse_on(f,y,theta,offset=.003):
 rx,rz,cx,cz=f(y);return np.array([cx+(rx+offset)*math.cos(theta),y,cz+(rz+offset)*math.sin(theta)])
def seam_curve(m,f,ys,angles,r,mat='stitch',surface=.002):
 seam(m,[ellipse_on(f,float(y),float(t),surface) for y,t in zip(ys,angles)],r,mat)
def grad(base,alt,mask):return blend(base,alt,np.clip(mask,0,1))
def smooth(a,b,x):
 q=np.clip((x-a)/(b-a),0,1);return q*q*(3-2*q)

# Adult female head: integrated nose, cheekbones, lids, jaw and brows.
FACE=[(.754,.018,.028,0,.026),(.768,.040,.048,0,.022),(.792,.063,.064,0,.012),(.825,.075,.075,0,.006),(.855,.084,.077,0,.004),(.883,.086,.080,0,.002),(.917,.084,.081,0,.002),(.948,.080,.076,0,-.001),(.978,.067,.065,0,-.004),(.994,.055,.057,0,-.006),(1.012,.037,.039,0,-.007),(1.022,.022,.025,0,-.008),(1.027,.001,.002,0,-.008)]
ff,_,_=profile(FACE)
def gauss(x,y,cx,cy,sx,sy):return np.exp(-((x-cx)/sx)**2-((y-cy)/sy)**2)
def face_relief(x,y):
 # nose root, bridge narrowing, tip, bilateral nostril depression, brow and cheek planes
 return (.012*gauss(x,y,0,.894,.013,.028)+.025*gauss(x,y,0,.855,.011,.014)
     +.013*(gauss(x,y,.012,.842,.008,.009)+gauss(x,y,-.012,.842,.008,.009))
     -.006*(gauss(x,y,.008,.834,.004,.004)+gauss(x,y,-.008,.834,.004,.004))
     -.010*(gauss(x,y,.032,.894,.018,.011)+gauss(x,y,-.032,.894,.018,.011))
     +.006*(gauss(x,y,.037,.912,.023,.009)+gauss(x,y,-.037,.912,.023,.009))
     +.009*(gauss(x,y,.048,.863,.025,.018)+gauss(x,y,-.048,.863,.025,.018))
     -.004*(gauss(x,y,.050,.827,.02,.018)+gauss(x,y,-.05,.827,.02,.018))
     +.007*gauss(x,y,0,.814,.023,.009)+.008*gauss(x,y,0,.776,.034,.014)
     -.003*gauss(x,y,0,.827,.006,.008))
def faceZ(x,y):
 r=ff(y);rx,rz,cx,cz=[r[...,i] for i in range(4)]
 front=np.sqrt(np.clip(1-((x-cx)/rx)**2,0,1))
 return cz+rz*front+face_relief(x,y)*front**2

def face(m):
 def sculpt(P,Y,T):
  X=P[:,:,0];S=np.maximum(0,np.sin(T))**2;P[:,:,2]+=S*face_relief(X,Y);return P
 def skin(Y,T,P):
  X=P[:,:,0];front=np.maximum(0,np.sin(T))
  cheeks=(gauss(X,Y,.05,.856,.021,.021)+gauss(X,Y,-.05,.856,.021,.021))*front*.16
  socket=(gauss(X,Y,.034,.899,.018,.014)+gauss(X,Y,-.034,.899,.018,.014))*front*.11
  c=grad('skin','skinWarm',cheeks+socket)
  underNose=(gauss(X,Y,.009,.834,.005,.004)+gauss(X,Y,-.009,.834,.005,.004))*front*.60
  c=c+(color('skinShade')-c)*underNose[...,None]
  return c
 loft(m,FACE,skin,segments=108,ny=94,custom=sculpt)
 # Ears are integrated pinnae (outer helix, concha with gentle dark interior).
 for side in (-1,1):
  ell(m,(side*.084,.852,-.002),(.028,.052,.034),'ear',angle=(3,side*-9,side*7),segments=24,ny=18)
  ell(m,(side*.095,.854,.002),(.012,.036,.021),'skinShade',segments=18,ny=12)
  yz=[]
  for a in np.linspace(-1.0,2.4,11):yz.append((side*(.097-.003*math.sin(a)),.852+.020*math.sin(a),.002+.012*math.cos(a)))
  seam(m,yz,.003,'skinWarm',8)
 # Almond-shaped recesses: actual eye patch follows sculpted socket with thin eyelid edge.
 for side in(-1,1):
  center=side*.032; yc=.894;width=.0268;height=.0097
  us=np.linspace(-1,1,35);vs=np.linspace(-1,1,15);pts=[];cols=[]
  for v in vs:
   row=[];cc=[]
   for u in us:
    x=center+u*width*.5;y=yc+v*height*.5*math.sqrt(max(.002,1-u*u))+.0015*side*u
    z=faceZ(x,y)+.00085+.0012*max(0,1-u*u-v*v)
    row.append([x,y,z])
    ri=math.sqrt(((x-center+.0006)/.0052)**2+((y-yc)/.0053)**2)
    c=blend('eyeWhite','iris',1-smooth(.94,1.08,ri));c=blend(c,'pupil',1-smooth(.43,.58,ri))
    if ((x-center+.0018)/.00115)**2+((y-yc-.0013)/.0012)**2<1:c=blend(c,'eyeWhite',.9)
    cc.append(c)
   pts.append(row);cols.append(cc)
  grid(m,pts,np.array(cols),False,False,hint=lambda ps:np.tile((0,0,1),(len(ps),1)))
  for v,col,rr in [(1,'lash',.0009),(-1,'skinWarm',.00085)]:
   path=[]
   for u in np.linspace(-1,1,25):
    x=center+u*width*.5;y=yc+v*height*.5*math.sqrt(max(.002,1-u*u))+.0015*side*u
    path.append((x,y,float(faceZ(x,y)+.00155)))
   seam(m,path,rr,col,7)
  # Thin, tapering eyebrow with gentle arch rather than a chunky bar.
  path=[];rr=[]
  for u in np.linspace(-1,1,15):
   x=center+u*.016;y=.913+.0035*(1-u*u)+side*u*.001
   path.append((x,y,float(faceZ(x,y)+.0017)));rr.append(.00065+.00115*(1-u*u))
  tube(m,path,rr,'eyebrow',segments=8,ny=24)
 # Sculpt-matched lip surfaces and narrow central crease; no protruding ellipsoid mouth.
 for upper in (True,False):
  pts=[];cols=[]
  for v in np.linspace(0,1,9):
   row=[];cc=[]
   for u in np.linspace(-1,1,39):
    x=u*.020;mid=.812+.0008*u*u;lipheight=(.0036 if upper else .0045)*math.sqrt(max(.001,1-u*u))
    y=mid+(1 if upper else -1)*lipheight*v
    z=float(faceZ(x,y)+.00075+.0009*(1-u*u)*math.sin(v*math.pi));row.append([x,y,z])
    cc.append(blend('lip','lipLight',(.18 if upper else .48)*math.sin(math.pi*v)))
   pts.append(row);cols.append(cc)
  grid(m,pts,np.asarray(cols),False,False,hint=lambda ps:np.tile((0,0,1),(len(ps),1)))
 lipline=[(x,.812+.0008*(x/.020)**2,float(faceZ(x,.812+.0008*(x/.020)**2)+.0010)) for x in np.linspace(-.0185,.0185,19)]
 seam(m,lipline,.00055,'skinShade',7)

def hair(m):
 # Scalp wraps exact face profile with flowing material changes along grouped strands.
 pts=[];cols=[]
 for r in np.linspace(.001,1,42):
  row=[];cc=[]
  for th in np.arange(88)*TAU/88:
   s=math.sin(th);edge=.874+.078*max(0,s)**1.55-.069*max(0,-s)**1.3
   edge+=.018*math.sin(2*th+.8)*max(0,s)
   y=1.026-(1.026-edge)*r;rx,rz,cx,cz=ff(y)
   ripple=.0016*math.sin(th*19+r*1.6)+.0011*math.sin(th*9-r*4.2)
   x=cx+(rx+.009+ripple)*math.cos(th);z=cz+(rz+.012+ripple)*math.sin(th);yy=y+.0045*(1-r)
   row.append([x,yy,z])
   t=.12+.15*max(0,math.cos(th*17+r*1.7))+.22*math.exp(-((th-2.1)*1.3)**2)
   cc.append(blend('hair','hairLight',t*(.55+.45*r)))
  pts.append(row);cols.append(cc)
 # Rings descend, so outward normals need direction hint.
 grid(m,pts,np.array(cols),True,False,hint=lambda p: p-np.array([0,.894,0]))
 crown=np.asarray(pts[0]);cp=np.vstack([crown,crown.mean(0)+[0,.0013,0]])
 indices=[i for k in range(len(crown)) for i in (len(crown),k,(k+1)%len(crown))]
 m.add(cp,np.tile((0,1,0),(len(cp),1)),indices,'hair')
 # Sculptural swept groups near crown, not isolated balls.
 for idx in range(7):
  th0=.95+idx*.14;path=[];rr=[]
  for t in np.linspace(0,1,13):
   th=th0-.73*t;y=.963+.061*math.sin(t*math.pi*.72)
   rx,rz,cx,cz=ff(min(1.026,y));path.append((cx+(rx+.011)*math.cos(th),y+.004,cz+(rz+.014)*math.sin(th)))
   rr.append(.0008+.0016*math.sin(t*math.pi))
  tube(m,path,rr,blend('hair','hairLight',.18+idx*.035),segments=7,ny=24)
 # Tight hair tie at high back, ponytail divided into six long tapering locks.
 ell(m,(0,.988,-.082),(.076,.060,.074),'hair',segments=20,ny=14)
 ell(m,(0,.982,-.113),(.056,.050,.032),'ochreDark',segments=18,ny=12)
 for j in range(6):
  a=j*TAU/6;x=.015*math.cos(a);z=.012*math.sin(a)
  path=[(x,.981,-.125+z),(x*.95+.003,.956,-.157+z),(.015+x,.914,-.178+z),(.032+x*.72,.858,-.205+z),(.049+x*.4,.807,-.211+z),(.060+x*.18,.766,-.198+z),(.053,.737,-.182+z*.14)]
  tube(m,path,[.015,.022,.023,.023,.019,.012,.0012],blend('hair','hairLight',.06+j*.04),segments=13,ny=31)
# Detailed hand from palm and 5 separate curling digit sweeps, scale ~adult gloves.
def hand(m,side,gloves):
 y=-.290;skin='skin' if not gloves else 'rubber';panel='leather' if not gloves else 'guard'
 loft(m,[(y-.063,.019,.015,0,.021),(y-.048,.031,.023,0,.019),(y-.02,.036,.021,0,.006),(y+.011,.025,.022,0,0),(y+.022,.023,.021,0,0)],skin,segments=32,ny=18)
 # A tailored dorsal patch / softly modeled metacarpals instead of a rigid slab.
 if gloves:
  ell(m,(0,y-.028,-.010),(.065,.067,.028),panel,angle=(7,0,side*3),segments=26,ny=16)
 else:
  for j in range(3):
   u=side*(-.014+.014*j)
   seam(m,[(u*.48,y+.011,-.019),(u,y-.012,-.020),(u*1.3,y-.041,-.006)],.0018,'skinCool',7)
 # Sleeve and cuff overlap the palm without leaving a hard circular wrist gap.
 loft(m,[(y+.000,.026,.026),(y+.007,.029,.028),(y+.021,.030,.029),(y+.029,.027,.027)],
      'guard' if gloves else 'ochreDark',segments=32,ny=12,fold=.0008)
 # Fanning proximal phalanges, turns at individual knuckles and rounded fingertips.
 for j in range(4):
  x=side*(-.026+j*.0165);length=[.052,.065,.060,.046][j];r=[.0091,.0100,.0101,.0088][j]
  spread=side*(j-1.6)*.003
  path=[(x,y-.041,.014),(x+.5*spread,y-.058,.022),
        (x+spread,y-.045-length*.43,.031+length*.11),
        (x+spread-side*.002,y-.045-length*.42,.047),
        (x+.6*spread-side*.002,y-.037-length*.29,.059)]
  tube(m,path,[r*1.04,r,r*.91,r*.81,.0046],skin,segments=12,ny=19)
  if gloves:
   ell(m,(x,y-.056,.015),(.015,.020,.013),'guard',angle=(-16,0,side*(j-1.5)*5),segments=14,ny=10)
  elif DETAIL>.9:
   ell(m,path[-1],(.008,.010,.004),'skinWarm',angle=(-21,0,0),segments=10,ny=6)
 # thumb wraps from palm across index, held separately.
 x=-side*.025;path=[(x,y-.009,.021),(x-side*.016,y-.024,.036),(x-side*.013,y-.040,.047),(x+side*.008,y-.045,.053)]
 tube(m,path,[.012,.011,.010,.005],skin,segments=14,ny=20)
 if not gloves:
  for j in range(4):
   x=side*(-.026+j*.0165);seam(m,[(x-.005,y-.024,-.023),(x+.004,y-.026,-.023)],.0008,'stitch',6)
# Shoes: layered modeled outsole, rounded toe, quarter panels, authentic eyelet lacing and heel.
def shoe(m,heavy=False):
 rows=[(-.104,.004,-.450,-.390),(-.092,.043,-.460,-.350),(-.073,.056,-.464,-.328),(-.029,.064,-.464,-.320),(.018,.060,-.464,-.332),(.089,.066,-.460,-.354),(.140,.059,-.453,-.369),(.166,.044,-.444,-.382),(.182,.004,-.431,-.400)]
 a=np.asarray(rows,float);f=PchipInterpolator(a[:,0],a[:,1:],axis=0);zz=np.linspace(a[0,0],a[-1,0],34);th=np.arange(42)*TAU/42
 pts=[];cols=[];ex=.63
 for z in zz:
  w,lo,hi=f(z)
  X=w*np.sign(np.cos(th))*abs(np.cos(th))**ex;Y=(hi+lo)/2+(hi-lo)*.5*np.sign(np.sin(th))*abs(np.sin(th))**ex
  pts.append(np.column_stack([X,Y,np.full(len(th),z)]))
  upper='pine' if heavy else 'cream';mid='tread' if heavy else 'canvas';end='guard' if heavy else 'canvas'
  cm=blend(upper,end,smooth(.107,.129,z)+1-smooth(-.086,-.060,z))
  c=np.tile(cm,(len(th),1))
  bottom=1-smooth(-.421,-.414,Y);c=blend(c,mid,bottom)
  outsole=1-smooth(-.445,-.437,Y);c=blend(c,'rubber',outsole)
  cols.append(c)
 def hint(q):
  w,lo,hi=f(q[:,2]).T
  return np.column_stack([q[:,0],q[:,1]-(lo+hi)*.5,np.zeros(len(q))])
 grid(m,pts,np.asarray(cols),True,True,hint=hint)
 def surface(x,z):
  w,lo,hi=f(z);c2=np.clip((abs(x)/w)**(2/ex),0,1)
  return (hi+lo)*.5+(hi-lo)*.5*(1-c2)**(ex/2)
 # Raised sole stitch line and quarter-panel stitching, follow exactly the same profile.
 for side in (-1,1):
  seam(m,[(side*(f(z)[0]+.001),-.430,z) for z in np.linspace(-.073,.148,22)],.00125,'rubber',7)
  seam(m,[(side*(f(z)[0]*.78),surface(side*f(z)[0]*.78,z)+.0016,z) for z in np.linspace(-.065,.117,23)],.0012,'stitch',7)
 for j in range(6):
  z=-.007+j*.016
  for side in (-1,1):
   x=side*.032;y=surface(x,z)+.002
   ell(m,(x,y,z),(.009,.004,.009),'blackMetal',segments=12,ny=8)
  pts=[]
  for x in np.linspace(-.032,.032,11):
   t=(x+.032)/.064;zz=z+.010*math.sin(math.pi*t)
   pts.append((x,surface(x,zz)+.0027,zz))
  seam(m,pts,.0017,'ochreDark' if heavy else 'linen' if 'linen' in PALETTE else 'cream',7)
 # Grip pads only near the ground, clipped to the actual sole silhouette.
 for j in range(8):
  z=-.069+j*.027;w,lo,hi=f(z)
  box(m,(0,lo+.001,z),(max(.029,w*1.56),.008,.013),'rubber',.003,sub=2)
 # Heel tab and real back pull loop.
 w,lo,hi=f(-.091);seam(m,[(-.014,-.350,-.080),(-.014,-.327,-.082),(.014,-.327,-.082),(.014,-.350,-.080)],.0024,'canvas',7)
def aurora():
 b=[Mesh() for _ in range(11)];m=b[BOD]
 # True adult proportions: 1.80m tall, ~.26m head, .43m shoulder width.
 # Hip, waist, rib cage, bust, shoulder girdle all continuous, not assembled spheres.
 torso=[(.063,.177,.125),(.085,.176,.124),(.12,.163,.110),(.165,.145,.096),(.265,.151,.101),(.345,.172,.122),(.435,.189,.128),(.527,.195,.114),(.589,.205,.099),(.644,.166,.083),(.685,.075,.061)]
 def tailoring(Y,T,P):
  # Curved side panels and front/back yoke formed in vertex colors, no interpenetrating material patches.
  front=np.sin(T);x=np.cos(T)
  mask=smooth(.68,.84,abs(x));c=grad('jacket','jacketDark',mask*.83)
  top=smooth(.536,.565,Y+.045*abs(x));c=blend(c,'jacketLight',top*.67)
  rear=np.maximum(0,-front);race=rear**.6*smooth(.49,.53,Y+.055*abs(x))*(1-smooth(.615,.646,Y))
  c=blend(c,'aqua',race*.88)
  shoulder=smooth(.572,.599,Y)*smooth(.40,.64,abs(x))
  c=blend(c,'raceOchre',shoulder*.76)
  hem=1-smooth(.065,.098,Y);c=blend(c,'jacketDark',hem*.70)
  micro=.04*np.sin(Y*73+T*9)*np.sin(Y*33-T*6)
  c[:,:,:3]+=micro[...,None]*12;return c
 f=loft(m,torso,tailoring,segments=56,ny=52,fold=.0032,seed=1.1)
 # Slim matching trousers tie into jacket hem; torso overlap remains concealed.
 loft(m,[(-.105,.105,.087),(-.067,.163,.108),(.006,.176,.117),(.094,.164,.105),(.131,.147,.099)],'pants',48,28,fold=.0020)
 # Main front coil zip path and type fabric seams. Follow actual garment curve.
 ys=np.linspace(.105,.642,24);seam_curve(m,f,ys,np.full(len(ys),math.pi/2),.0025,'jacketDark',.006)
 for y in np.linspace(.15,.61,21):
  rx,rz,cx,cz=f(y);box(m,(cx,y,cz+rz+.007),(.007,.005,.004),'metal',.0012,sub=1)
 box(m,(0,.561,ellipse_on(f,.561,math.pi/2,.013)[2]),(.014,.028,.007),'ochre',.004,sub=2)
 for side in (-1,1):
  a=0 if side==1 else math.pi
  ys=np.linspace(.12,.59,24);ths=np.array([a+.11*math.sin(y*12) for y in ys]);seam_curve(m,f,ys,ths,.0018,'stitch',.005)
  for sgn in(-1,1):
   y2=np.linspace(.535,.607,14);th2=np.linspace(a+sgn*.32,a+sgn*.90,14)
   seam_curve(m,f,y2,th2,.0017,'jacketDark',.004)
  # Slanted zipped hand pockets on both sides, reinforced folded opening.
  th=(.44 if side==1 else math.pi-.44);ys=np.linspace(.195,.31,13)
  ths=th+np.linspace(.10,-.08,13)*side
  seam_curve(m,f,ys,ths,.0043,'jacketDark',.004)
  seam_curve(m,f,ys,ths+.026*side,.0014,'metal',.008)
 # Back yoke reflector and low-profile running messenger pouch with real canvas stitches.
 for side in (-1,1):
  y=.505
  ths=np.linspace(math.pi*1.5+side*.18,math.pi*1.5+side*.67,17)
  seam_curve(m,f,[y-.015*i/16 for i in range(17)],ths,.003,'reflectCool',.007)
 # Diagonal strap follows actual surface, not floating detached bars.
 for back in (False,True):
  ys=np.linspace(.109,.607,35);angles=[]
  for y in ys:
   t=(y-.109)/(.607-.109);x=(.67-1.34*t)
   angle=math.acos(x);angles.append(TAU-angle if back else angle)
  pts=[ellipse_on(f,float(y),float(a),.008) for y,a in zip(ys,angles)]
  # Ribbon surface width defined across tangent; flat strap is not an inflated solid tube.
  rows=[]
  for i,q in enumerate(pts):
   v=unit(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]);nn=unit([q[0],0,q[2]])
   side=unit(np.cross(v,nn));rows.append([q+side*t+.0015*nn for t in (-.018,-.015,.015,.018)])
  grid(m,rows,'ink',False,False,hint=lambda ps:np.column_stack([ps[:,0],np.zeros(len(ps)),ps[:,2]]))
  if back:
   for j in(-1,1):
    seam(m,[r[0 if j<0 else -1] for r in rows],.0015,'stitch',7)
 # Pouch conforms to lumbar curve, rounded bevels, webbing flaps and seams.
 box(m,(.066,.177,-.141),(.209,.155,.091),'bag',.028,e=(4,-8,-10))
 box(m,(.063,.207,-.187),(.196,.082,.026),'ochreDark',.008,e=(4,-8,-10))
 seam(m,[(-.018,.217,-.19),(.03,.209,-.205),(.124,.193,-.205),(.159,.185,-.19)],.0018,'stitch')
 box(m,(.054,.182,-.207),(.039,.032,.011),'blackMetal',.005,e=(0,0,-10))
 box(m,(.054,.182,-.216),(.019,.011,.004),'reflect',.0015,e=(0,0,-10))
 # Sculpt neck/collar and face/hair.
 loft(m,[(.637,.084,.063),(.665,.077,.061),(.705,.051,.051,0,.009),(.742,.048,.045,0,.014),(.784,.051,.052,0,.020)],'skin',42,29)
 loft(m,[(.626,.091,.073),(.654,.083,.068),(.679,.066,.059),(.686,.061,.055)],'ochreDark',40,20,fold=.0011)
 face(m);hair(m)
 for side,hip,knee,arm,elbow in [(-1,LH,LK,LA,LE),(1,RH,RK,RA,RE)]:
  a=b[hip]
  def trouser(Y,T,P):
   outer=smooth(.60,.84,np.cos(T)*side);C=grad('pants','pantsDark',outer*.40)
   shade=.075*np.sin(Y*48+T*6)*np.sin(Y*71-T*3)
   C[:,:,:3]+=shade[...,None]*21;return C
  tf=loft(a,[(-.44,.029,.045),(-.39,.060,.065),(-.31,.069,.076),(-.18,.081,.087),(-.055,.091,.098),(.03,.086,.084),(.09,.058,.063),(.11,.005,.006)],trouser,segments=48,ny=38,fold=.0025,seed=side*.9)
  seam_curve(a,tf,np.linspace(-.37,.024,24),np.full(24,0 if side==1 else math.pi),.0014,'stitch',.005)
  # Functional thigh pocket with subtle silhouette.
  box(a,(side*.073,-.163,-.001),(.038,.157,.098),'pantsDark',.011,e=(0,side*3,side*-4),sub=3)
  seam(a,[(side*.089,-.10,.048),(side*.09,-.116,.02),(side*.09,-.126,-.035)],.0016,'stitch')
  a=b[knee]
  def calf(Y,T,P):
   c=trouser(Y,T,P);width=np.exp(-((T-TAU*.75)/.27)**6)
   mask=width*smooth(-.323,-.303,Y)*(1-smooth(-.115,-.086,Y))
   return blend(c,'aqua',mask*.94)
  kf=loft(a,[(-.357,.041,.045),(-.305,.047,.049),(-.23,.060,.065),(-.125,.066,.074),(-.03,.061,.062),(.039,.061,.064),(.085,.039,.037),(.103,.004,.004)],calf,segments=46,ny=33,fold=.0038,seed=side*1.3)
  seam_curve(a,kf,np.linspace(-.33,.047,23),np.full(23,0 if side==1 else math.pi),.0014,'stitch',.006)
  seam_curve(a,kf,np.linspace(-.277,-.136,15),np.full(15,math.pi*1.5),.0017,'reflectCool',.0065)
  # Concentric lower cuff contours.
  for y in(-.32,-.337):seam_curve(a,kf,[y]*28,np.linspace(0,TAU-.08,28),.0016,'pantsDark',.003)
  foot=b[LF if side<0 else RF];shoe(foot);foot.p=(np.asarray(foot.p)-np.array([0.,-.35,.025])).tolist()
  a=b[arm]
  sf=loft(a,[(-.323,.043,.043),(-.284,.049,.048),(-.195,.056,.055),(-.10,.068,.064),(-.032,.073,.068),(.008,.066,.061),(.035,.063,.056,-side*.013,-.002),(.054,.047,.044,-side*.037,-.004),(.064,.027,.026,-side*.057,-.004),(.068,.004,.004,-side*.071,-.005)],'jacket',46,33,fold=.0024,seed=side*2.7)
  # A bound shoulder seam curves down the sleeve cap; stays with the weighted shell in action.
  theta=0 if side==1 else math.pi
  ts=np.linspace(-1.28,1.28,25)
  seam(a,[ellipse_on(sf,float(-.085+.088*math.cos(t)),float(theta+t),.0044) for t in ts],.0024,'jacketLight',8)
  seam_curve(a,sf,np.linspace(-.269,.043,22),np.full(22,(0 if side==1 else math.pi)+.07),.0012,'stitch',.004)
  for y in(-.22,-.235):
   seam_curve(a,sf,[y]*24,np.linspace(.45,2.4,24),.0017,'reflect',.0035)
  a=b[elbow]
  ef=loft(a,[(-.276,.028,.031),(-.24,.037,.036),(-.17,.043,.044),(-.08,.050,.054),(.016,.052,.054),(.057,.046,.048),(.075,.004,.004)],lambda Y,T,P:blend(blend('jacketDark','jacket',smooth(-.125,-.025,Y)), 'ochreDark',1-smooth(-.23,-.216,Y)),38,35,fold=.0035,seed=side*.4)
  seam_curve(a,ef,np.linspace(-.245,.02,17),np.full(17,0 if side==1 else math.pi),.0013,'stitch',.0045)
  seam_curve(a,ef,[-.230]*28,np.linspace(0,TAU-.06,28),.0014,'stitch',.0036)
  hand(a,side,False)
  if side==-1:
   box(a,(side*.033,-.225,.012),(.021,.055,.042),'guard',.008,e=(0,0,-4),sub=3)
   box(a,(side*.043,-.225,.012),(.006,.036,.025),'visor',.003,sub=2)
   box(a,(side*.046,-.216,.012),(.002,.006,.014),'signal',.001,sub=1)
 return b
# Aerodynamic adult-sized sports helmet, sculpted jaw chin guard, visor follows shell surface.
HELM=[(.738,.044,.071,0,.010),(.762,.077,.097,0,.022),(.79,.089,.111,0,.031),(.825,.095,.113,0,.023),(.864,.108,.103,0,.008),(.902,.112,.104,0,.001),(.947,.111,.099,0,-.006),(.987,.10,.092,0,-.013),(1.022,.075,.069,0,-.018),(1.046,.043,.046,0,-.020),(1.056,.002,.003,0,-.020)]
hf,_,_=profile(HELM)
def helmet_surface(y,theta,offset=.003):
 rx,rz,cx,cz=hf(y)
 # Subtle visor indentation and rear aero notch in original shell.
 front=max(0,math.sin(theta));rear=max(0,-math.sin(theta));a=1-.015*rear*math.exp(-((y-.94)/.05)**2)
 return np.array([cx+(rx+offset)*math.cos(theta),y,cz+(rz*a+offset)*math.sin(theta)])
def helmet(m):
 def decals(Y,T,P):
  # Motor sport-inspired panels following the shell with inlaid satin paint.
  front=np.sin(T);side=np.abs(np.cos(T));mask=smooth(.88,.95,side)*smooth(.82,.86,Y)
  base=grad('shell','shellDark',mask)
  band=1-smooth(.15,.22,np.abs(np.cos(T)));band*=smooth(.925,.963,Y)
  base=blend(base,'shellLight',band*.85)
  lower=1-smooth(.78,.83,Y);base=blend(base,'shellDark',lower*.90)
  base[:,:,3]=150;return base
 loft(m,HELM,decals,segments=88,ny=66)
 # True panoramic visor patch with custom wrap along y profile, slightly raised rubber gasket.
 def visor(mat,ylo,yhi,span,offset):
  pts=[]
  for t in np.linspace(0,1,19):
   row=[]
   for a in np.linspace(-span,span,57):
    y=ylo+(yhi-ylo)*t+.010*(abs(a)/span)**1.5 - .005*math.sin(math.pi*t)
    row.append(helmet_surface(y,math.pi/2+a,offset))
   pts.append(row)
  grid(m,pts,mat,False,False,hint=lambda p:np.column_stack([p[:,0],np.zeros(len(p)),p[:,2]]))
 visor('visorEdge',.831,.941,1.24,.005)
 visor('visor',.842,.932,1.16,.007)
 # Narrow smoked seal and visor latch, chin air intake and fine streamlining.
 for lo in (.84,.934):
  pts=[helmet_surface(lo+.009*(abs(a)/1.16)**1.5,math.pi/2+a,.009) for a in np.linspace(-1.16,1.16,35)]
  seam(m,pts,.0013,'blackMetal',8)
 for side in(-1,1):
  x=side*.110
  box(m,(x,.891,.012),(.014,.043,.039),'visorEdge',.007,sub=3)
  ell(m,(x+side*.008,.89,.009),(.012,.024,.024),'metal',segments=14,ny=10)
  seam(m,[helmet_surface(y,a,.0038) for y,a in zip(np.linspace(.779,.941,25),np.linspace((.10 if side==1 else math.pi-.10),(.45 if side==1 else math.pi-.45),25))],.0014,'visorEdge')
 # Deep black mesh vent in front bumper; intake louvers are tiny actual beveled geometry.
 for j in range(4):
  y=.786+j*.007;rx,rz,cx,cz=hf(y)
  box(m,(0,y,cz+rz+.003),(.057,.004,.005),'visorEdge',.0013,sub=2)
 # A SINGLE rear nape ventilation strip, no paired eye-like holes.
 for j in range(3):
  pts=[helmet_surface(.795+j*.008,math.pi*1.5+v,.005) for v in np.linspace(-.38,.38,23)]
  seam(m,pts,.0017,'blackMetal')
 pts=[helmet_surface(.900,math.pi*1.5+v,.0045) for v in np.linspace(-.48,.48,26)]
 seam(m,pts,.0025,'reflect')
def helios():
 b=[Mesh() for _ in range(11)];m=b[BOD]
 torso=[(.066,.187,.134),(.105,.179,.122),(.20,.164,.112),(.345,.185,.125),(.47,.215,.139),(.57,.232,.119),(.624,.205,.099),(.685,.082,.071)]
 def fabric(Y,T,P):
  x=np.cos(T);f=np.sin(T);C=grad('ink','pine',smooth(.38,.60,np.abs(x))*.8)
  yoke=smooth(.53,.56,Y+.022*np.cos(2*T));C=blend(C,'shellDark',yoke*.8)
  rear=np.maximum(0,-f);shoulder=rear**.6*smooth(.47,.51,Y+.045*abs(x))*(1-smooth(.59,.626,Y))
  C=blend(C,'raceOchre',shoulder*.83)
  C[:,:,3]=90
  return C
 f=loft(m,torso,fabric,56,48,fold=.0035,seed=.66)
 loft(m,[(-.11,.102,.087),(-.061,.177,.114),(.032,.184,.122),(.122,.161,.112),(.145,.147,.101)],'pantsDark',44,28,fold=.0025)
 # Curved protective chest panels embedded over fabric. Low profile leather and flexible ceramic ribs.
 def protection(m,ylo,yhi,center,span,mat,offset=.006):
  pts=[]
  for u in np.linspace(0,1,23):
   row=[]
   for t in np.linspace(-1,1,31):
    y=ylo+(yhi-ylo)*u+.013*(1-t*t)
    a=center+span*t*(.62+.38*math.sin(math.pi*u)**.60)
    row.append(ellipse_on(f,y,a,offset+.014*math.sin(math.pi*u)*math.cos(t*1.48)))
   pts.append(row)
  grid(m,pts,mat,False,False,hint=lambda p:np.column_stack([p[:,0],np.zeros(len(p)),p[:,2]]))
 for side in(-1,1):
  protection(m,.36,.53,math.pi/2+side*.46,.43,'shell',.006)
  protection(m,.24,.347,math.pi/2+side*.48,.38,'guard',.005)
  # Outer shoulder flanks and rib seams.
  a=0 if side==1 else math.pi
  seam_curve(m,f,np.linspace(.12,.58,26),np.full(26,a),.002,'stitch',.005)
  seam_curve(m,f,np.linspace(.15,.55,30),np.linspace(math.pi/2+side*.42,math.pi/2+side*.5,30),.002,'ochre',.009)
 # Single tapered hard-shell battery case, not oversized cubic backpack.
 box(m,(0,.405,-.138),(.280,.336,.107),'guard',.034,e=(-3,0,0),sub=4)
 box(m,(0,.408,-.194),(.244,.294,.046),'shellDark',.019,e=(-3,0,0),sub=4)
 box(m,(0,.415,-.224),(.133,.223,.022),'shell',.010,sub=3)
 for side in (-1,1):
  seam(m,[(side*.103,.531,-.201),(side*.111,.454,-.214),(side*.109,.339,-.218),(side*.097,.272,-.202)],.003,'reflect')
  box(m,(side*.114,.31,-.198),(.026,.085,.012),'visorEdge',.006,sub=2)
 for y in (.365,.382,.399,.416):
  box(m,(0,y,-.239),(.057,.008,.006),'blackMetal',.002,sub=2)
 box(m,(0,.48,-.240),(.054,.021,.005),'signal',.003,sub=1)
 # Integrated harness and waist pack, modest adult scale.
 loft(m,[(.056,.17,.124),(.072,.18,.13),(.111,.181,.132),(.128,.165,.119)],'rubber',38,18)
 box(m,(0,.094,.139),(.081,.042,.016),'blackMetal',.007,sub=3)
 for side in(-1,1):
  box(m,(side*.135,.107,-.097),(.064,.062,.060),'shell',.014,sub=3)
 # Helmet neck gaiter with rib seams.
 gaiter=loft(m,[(.633,.102,.085),(.665,.089,.079),(.72,.060,.057),(.766,.066,.065)],'rubber',40,29,fold=.001)
 for y in (.678,.693,.709):
  seam_curve(m,gaiter,[y]*28,np.linspace(0,TAU,28),.0012,'tread',.003)
 helmet(m)
 for side,hip,knee,arm,elbow in [(-1,LH,LK,LA,LE),(1,RH,RK,RA,RE)]:
  a=b[hip]
  tf=loft(a,[(-.441,.034,.045),(-.392,.069,.072),(-.30,.078,.082),(-.16,.091,.098),(-.03,.099,.098),(.04,.087,.085),(.093,.053,.058),(.11,.004,.006)],'pantsDark',46,36,fold=.0038,seed=.7*side)
  seam_curve(a,tf,np.linspace(-.37,.014,25),np.full(25,0 if side==1 else math.pi),.0018,'stitch',.005)
  box(a,(side*.073,-.165,.006),(.050,.179,.113),'pine',.016,e=(0,side*6,side*-5),sub=3)
  box(a,(side*.102,-.135,.018),(.013,.079,.077),'guard',.005,sub=2)
  a=b[knee]
  def calf(Y,T,P):
   width=np.exp(-((T-TAU*.75)/.33)**6)
   mask=width*smooth(-.326,-.305,Y)*(1-smooth(-.117,-.090,Y))
   return blend('pine','raceOchre',mask*.93)
  kf=loft(a,[(-.356,.047,.050),(-.31,.052,.056),(-.21,.069,.071),(-.12,.071,.074),(-.031,.066,.068),(.037,.067,.067),(.087,.043,.039),(.107,.003,.004)],calf,46,36,fold=.0034,seed=side*.4)
  # Anatomical knee protection follows bent leg instead of an oversized cube.
  pts=[]
  for y in np.linspace(-.095,.055,19):
   row=[]
   for q in np.linspace(-1,1,27):
    t=math.pi/2+q*.90;row.append(ellipse_on(kf,y,t,.006+.013*(1-q*q)*math.sin((y+.095)/.15*math.pi)))
   pts.append(row)
  grid(a,pts,'guard',False,False,hint=lambda p:np.column_stack([p[:,0],np.zeros(len(p)),p[:,2]]))
  seam_curve(a,kf,np.linspace(-.32,-.14,18),np.full(18,math.pi*1.5),.002,'reflect',.006)
  foot=b[LF if side<0 else RF];shoe(foot,True);foot.p=(np.asarray(foot.p)-np.array([0.,-.35,.025])).tolist()
  a=b[arm]
  sf=loft(a,[(-.321,.05,.052),(-.278,.056,.055),(-.18,.068,.067),(-.08,.079,.076),(-.012,.084,.077),(.02,.076,.067),(.044,.068,.059,-side*.013,-.002),(.062,.049,.043,-side*.042,-.004),(.072,.021,.022,-side*.060,-.005),(.075,.003,.003,-side*.073,-.005)],'ink',46,34,fold=.0027,seed=side*.9)
  # Contoured deltoid plate follows form, tapers to edges rather than cube shoulder.
  pts=[]
  for y in np.linspace(-.13,.061,23):
   row=[]
   for t in np.linspace(-1,1,31):
    q=(0 if side==1 else math.pi)+t*1.30
    row.append(ellipse_on(sf,y,q,.005+.010*math.sin((y+.13)/.191*math.pi)*math.cos(t*1.4)))
   pts.append(row)
  grid(a,pts,'shell',False,False,hint=lambda p:np.column_stack([p[:,0],np.zeros(len(p)),p[:,2]]))
  seam_curve(a,sf,np.linspace(-.24,-.14,16),np.full(16,0 if side==1 else math.pi),.0018,'reflect',.006)
  a=b[elbow]
  ef=loft(a,[(-.276,.032,.033),(-.238,.043,.046),(-.165,.052,.054),(-.078,.057,.058),(.018,.056,.059),(.055,.049,.050),(.079,.003,.003)],lambda Y,T,P:blend('pine','ink',np.maximum(1-smooth(-.218,-.201,Y),smooth(-.095,-.025,Y))),40,32,fold=.0028)
  # Reinforced glove cuff and gauntlet panel.
  seam_curve(a,ef,[-.214]*28,np.linspace(0,TAU-.08,28),.002,'blackMetal',.003)
  seam_curve(a,ef,np.linspace(-.188,-.08,17),np.full(17,math.pi*1.5),.002,'metal',.007)
  hand(a,side,True)
 return b

def write():
 models=[aurora(),helios()];total=0
 with out.open('wb') as f:
  f.write(struct.pack('<III',0x4e585348,2,11))
  for hero in models:
   vs=ts=0;counts=[]
   for bone,m in enumerate(hero):
    p=np.asarray(m.p,dtype='<f4');n=np.asarray(m.n,dtype='<f4');c=np.asarray(m.c,dtype='u1');idx=np.asarray(m.i,dtype='<i4')
    assert len(p)==len(n)==len(c) and len(idx)%3==0 and idx.min()>=0 and idx.max()<len(p)
    assert np.isfinite(p).all() and np.isfinite(n).all(),bone
    # Ensure no float32 collapsed triangle survives or invalid winding.
    ii=idx.reshape(-1,3);cp=np.cross(p[ii[:,1]]-p[ii[:,0]],p[ii[:,2]]-p[ii[:,0]])
    mask=np.linalg.norm(cp,axis=1)>1.2e-8;ii=ii[mask];cp=cp[mask]
    flip=np.einsum('ij,ij->i',cp,n[ii].sum(1))<0;ii[flip]=ii[flip][:,[0,2,1]]
    cp=np.cross(p[ii[:,1]]-p[ii[:,0]],p[ii[:,2]]-p[ii[:,0]])
    fn=(cp/np.linalg.norm(cp,axis=1)[:,None]).astype('<f4')
    # A true hard edge at any rare corner whose existing averaged normal is behind its own triangle.
    # Split that corner and set its face normal, so shader interpolation stays on the correct hemisphere.
    dots=np.einsum('ij,ikj->ik',fn,n[ii]);bad=np.argwhere(dots<.00001)
    if len(bad):
     origins=ii[bad[:,0],bad[:,1]].copy();newids=np.arange(len(p),len(p)+len(bad))
     p=np.vstack([p,p[origins]]);n=np.vstack([n,fn[bad[:,0]]]);c=np.vstack([c,c[origins]])
     ii[bad[:,0],bad[:,1]]=newids
    idx=ii.flatten().astype('<i4')
    assert (np.linalg.norm(n,axis=1)>.98).all(),bone
    cp=np.cross(p[ii[:,1]]-p[ii[:,0]],p[ii[:,2]]-p[ii[:,0]])
    assert (np.einsum('ij,ikj->ik',cp,n[ii])>=0).all(),bone
    assert len(p)<65000,(bone,len(p))
    rec=np.zeros(len(p),dtype=[('p','<f4',(3,)),('n','<f4',(3,)),('c','u1',(4,))]);rec['p']=p;rec['n']=n;rec['c']=c
    f.write(struct.pack('<ii',len(p),len(idx)));f.write(rec.tobytes());f.write(idx.tobytes())
    vs+=len(p);ts+=len(idx)//3;counts.append((len(p),len(idx)//3))
   print('V',vs,'T',ts, 'BONES',counts);total+=ts
 print('wrote',out,out.stat().st_size,'bytes',total,'triangles')
if __name__=='__main__':
 parser=argparse.ArgumentParser(description='Build original sculpted Unity hero geometry')
 parser.add_argument('--resources',type=Path,required=True,help='Unity project Assets/Resources output directory')
 args=parser.parse_args()
 args.resources.mkdir(parents=True,exist_ok=True)
 for name,density in [('SolarHeroes.bytes',1.0),('SolarHeroesBalanced.bytes',.66)]:
  DETAIL=density;out=args.resources/name;write()
