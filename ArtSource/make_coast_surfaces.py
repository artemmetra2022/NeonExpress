"""Author original, deterministic tileable albedo and tangent-normal/roughness sheets for Coast Studio."""
from pathlib import Path
import numpy as np
from scipy import ndimage as ndi
from PIL import Image,ImageDraw
from scipy.spatial import cKDTree
import math
P=Path(__file__).resolve().parents[1]/'Assets'/'Art';N=1024
rng=np.random.default_rng(907112)
Y,X=np.mgrid[0:N,0:N].astype('f4');u=X/N;v=Y/N
def noise(n):
 f=rng.random((n,n),dtype='f4');coord=np.array([v*n,u*n]);return ndi.map_coordinates(f,coord,mode='grid-wrap',order=3,prefilter=True)
def unit(a,low=.015,high=.985):
 lo,hi=np.quantile(a,[low,high]);return np.clip((a-lo)/max(.001,hi-lo),0,1)
def stone(count):
 pts=rng.random((count,2))*N;tree=cKDTree(pts,boxsize=N);q=np.c_[Y.ravel(),X.ravel()]
 dist,ind=tree.query(q,k=2,workers=2);near=dist[:,0].reshape(N,N);ridge=(dist[:,1]-dist[:,0]).reshape(N,N)
 cell=rng.random(count)[ind[:,0]].reshape(N,N)
 return near,ridge,cell
def cmul(l, hue):
 return np.dstack([l*(np.asarray(q) if np.ndim(q)>0 else q) for q in hue])
out=[];pack=[]
def finish(color,height,rough,amount,grainAO):
 gy=(np.roll(height,-1,0)-np.roll(height,1,0))*.5;gx=(np.roll(height,-1,1)-np.roll(height,1,1))*.5;
 z=np.ones_like(gx);nn=np.sqrt(z+gx*gx*amount*amount+gy*gy*amount*amount)
 norm=np.dstack([.5-.5*gx*amount/nn,.5+.5*gy*amount/nn,rough]);color=np.clip(color*grainAO[:,:,None],.03,.96)
 out.append((255*color+.5).astype('u1'));pack.append((255*np.clip(norm,0,1)+.5).astype('u1'))
# 0. Dense asphalt binder, angular aggregate with irregular light/dark stone faces, branching hairline fractures.
n,r,c=stone(43000);macro=noise(5)*.49+noise(17)*.28+noise(47)*.23
grain=unit(.33*noise(135)+.3*noise(256)+.37*rng.random((N,N),dtype='f4'))
tops=unit(r,0,.95)**.48; quartz=np.clip((c-.35)*1.6,0,1)*tops
nb,rb,cb=stone(64);crack=np.exp(-np.power(rb/(1.3+.64*noise(33)),1.6))*np.clip((noise(7)-.32)*3,0,1)
microcrack=np.exp(-np.power(rb/(.56+.35*noise(63)),1.7))
l=.395+.14*(macro-.5)+.23*(grain-.5)+.23*quartz-.17*crack
amber=(noise(31)-.5)*.045
finish(cmul(l,(1+amber,1+amber*.2,1.016-amber)),.35*tops+.32*grain-.62*microcrack,.72+.18*(grain-.5)+.11*quartz,2.5, .99-.05*crack)
# 1. Cast coastal concrete: tiny pores, rubbed quartz, soft laitance, diluted warmth and hairline marks.
n,r,c=stone(14000);big=noise(6)*.5+noise(18)*.29+noise(64)*.21
fine=noise(206)*.49+rng.random((N,N),dtype='f4')*.51
pores=np.exp(-(n/(.49+c*1.77))**2)*np.clip((c-.41)*2.1,0,1);chips=np.exp(-((n-1.6)/1.4)**2)*c*.10
slight=np.clip((noise(6)-.72)*2.5,0,1)
l=.57+.085*(big-.5)+.115*(fine-.5)-.20*pores+.14*chips-.046*slight
finish(cmul(l,(1.026+slight*.027,1.004,.963-slight*.014)),.20*fine+.23*big-.78*pores+.12*chips,.72+.20*(fine-.5)+.14*pores,2.65,.995-.04*pores)
# 2. Stained oak, ring contours bend around knots; contiguous planks, fine fissures and worn edges.
warp=.018*np.sin(2*np.pi*v)+.012*np.sin(4*np.pi*v+3*np.sin(2*np.pi*u))+.009*(noise(6)-.5)
centers=[(.28,.23),(.72,.76),(.07,.87),(.58,.42)];knot=0;dent=0;wr=0
for cx,cy in centers:
 dx=(u-cx+.5)%1-.5;dy=(v-cy+.5)%1-.5;env=np.exp(-((dx/.076)**2+(dy/.132)**2));
 wr+=.071*np.sin(dx*17)*env; knot+=env*(.53+.47*np.sin(np.sqrt((dx*9.5)**2+(dy*5.4)**2)*86));dent+=np.exp(-((dx/.008)**2+(dy/.020)**2))
wd=(u+warp+wr);rings=.5+.5*np.cos(wd*2*np.pi*46+2.7*np.sin(v*2*np.pi*3+.46*np.sin(u*2*np.pi*4)))
dgrain=.5+.5*np.cos(wd*2*np.pi*164+3.1*np.sin(v*2*np.pi*4));board=np.abs(((u*4+0.005*np.sin(2*np.pi*v)+.5)%1)-.5);seam=np.exp(-(board/.010)**2)
l=.50+.14*(rings-.5)+.065*(dgrain-.5)+.07*(noise(29)-.5)+.08*(noise(5)-.5)-.19*seam-.20*knot-.12*dent
finish(cmul(l,(1.075,1.,.865)),.23*rings+.12*dgrain-.78*seam-.46*knot-.23*dent,.55+.23*(1-rings)+.12*knot,2.45,.99-.07*seam)
# 3. Mown tuft/soil aggregate: real blade silhouettes at varying scales and directions on a soft moss surface.
base=.43+.19*(noise(8)-.5)+.17*(noise(37)-.5)+.17*(noise(201)-.5)
blades=Image.new('L',(N,N),128);dr=ImageDraw.Draw(blades)
for i in range(94000):
 x,y=rng.integers(0,N,size=2);a=math.pi*(.10+1.4*float(macro[y,x]))+rng.normal(0,.64);ll=rng.integers(2,12);w=int(rng.choice((1,1,1,2)))
 col=int(rng.integers(64,222));ex=int(x+ll*math.cos(a));ey=int(y+ll*math.sin(a))
 for xx in ((0,-N) if ex>=N else (0,N) if ex<0 else (0,)):
  for yy in ((0,-N) if ey>=N else (0,N) if ey<0 else (0,)):dr.line((int(x+xx),int(y+yy),ex+xx,ey+yy),col,width=w)
blade=np.asarray(blades).astype('f4')/255.-.5;earth=np.clip((noise(9)-.65)*2,0,1)
l=base+.25*blade-.065*earth
finish(cmul(l,(.965+.16*earth,1.068-.12*earth,.889-.06*earth)),.39*blade+.18*base,.81+.12*blade,1.85,.99-.07*earth)
# Atlas addressing in the shader uses lower-left origin, so the first two cells are the lower row.
def quilt(lst):
 top=np.concatenate((lst[2],lst[3]),axis=1);bottom=np.concatenate((lst[0],lst[1]),axis=1);return Image.fromarray(np.concatenate((top,bottom),axis=0))
color=quilt(out);nr=quilt(pack);color.save(P/'CoastSurfaceAlbedo.jpg',quality=93,subsampling=0,optimize=True)
nr.save(P/'CoastSurfaceNormalRough.png',optimize=True)

print('4 original surfaces, both atlases',color.size,nr.size,'tile',N)

