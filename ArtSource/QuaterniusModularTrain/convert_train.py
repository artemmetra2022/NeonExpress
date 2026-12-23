#!/usr/bin/env python3
"""Data-only conversion from public Quaternius GLB to compact C# vertex batches.
No Blender plug-ins or downloaded code required; Python+numpy. Each JSON mesh node
transform is applied exactly. Preserve material groups and wheel nodes; balanced
clusters separately per source node/material. Original file SHA-256s recorded.
"""
from pathlib import Path
import base64, hashlib, json, struct, numpy as np
HERE=Path(__file__).resolve().parent
ROOT=HERE.parent.parent if HERE.name=='QuaterniusModularTrain' else HERE
SRC=ROOT/'ArtSource/QuaterniusModularTrain'
FILES=['CargoTrain_Front','CargoTrain_Wagon','CargoTrain_Container','CargoTrain_CoalContainer']

def glb(path):
 b=path.read_bytes(); magic,ver,size=struct.unpack_from('<4sII',b);assert magic==b'glTF' and ver==2 and size==len(b)
 n,t=struct.unpack_from('<II',b,12);assert t==0x4e4f534a; j=json.loads(b[20:20+n]);nn,tt=struct.unpack_from('<II',b,20+n);assert tt==0x004e4942
 return j,b[28+n:28+n+nn]
def read(j,b,idx):
 a=j['accessors'][idx];v=j['bufferViews'][a['bufferView']]; types={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'};shape={'VEC3':3,'SCALAR':1,'VEC4':4,'VEC2':2}[a['type']]
 dt=np.dtype(types[a['componentType']]);return np.ndarray((a['count'],shape),dtype=dt,buffer=b,offset=a.get('byteOffset',0)+v.get('byteOffset',0),strides=(v.get('byteStride',dt.itemsize*shape),dt.itemsize)).copy()
def transform(n):
 if 'matrix' in n:return np.array(n['matrix']).reshape(4,4).T
 x,y,z,w=n.get('rotation',[0,0,0,1]);r=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]],dtype=float);m=np.eye(4);m[:3,:3]=r@np.diag(n.get('scale',[1,1,1]));m[:3,3]=n.get('translation',[0,0,0]);return m

def data(path):
 j,b=glb(path);groups=[]
 def visit(idx,parent):
  n=j['nodes'][idx];m=parent@transform(n)
  if 'mesh' in n:
   for pr in j['meshes'][n['mesh']]['primitives']:
    assert pr.get('mode',4)==4
    p=read(j,b,pr['attributes']['POSITION']);p=p@m[:3,:3].T+m[:3,3];idxs=read(j,b,pr['indices']).ravel().reshape(-1,3)
    mat=j['materials'][pr['material']];fac=mat['pbrMetallicRoughness']['baseColorFactor'][:3];assert not mat['pbrMetallicRoughness'].get('baseColorTexture')
    rgb=np.round(np.array([12.92*c if c<=.0031308 else 1.055*c**(1/2.4)-.055 for c in fac])*255).astype('u1'); tag=32 if 'window' in mat['name'].lower() or 'glass' in mat['name'].lower() else 255 if 'lights' in mat['name'].lower() else 43
    # Source train runs along world X; rotate about Y into +Z. Individual source wheelsets are separate.
    p=p[:,[2,1,0]]*np.array([-1,1,1]);groups.append((n['name'],p,idxs,tuple(rgb)+(tag,)))
  for i in n.get('children',[]):visit(i,m)
 for i in j['scenes'][j.get('scene',0)]['nodes']:visit(i,np.eye(4))
 # Normalize body length to the original 8.6m rail vehicle envelope, exact axle placement at rail gauge.
 xyz=np.concatenate([x[1] for x in groups]);lo=xyz.min(0);hi=xyz.max(0); wheel=np.concatenate([p for nm,p,_,_ in groups if nm.startswith('Wheels')]);wmin=wheel[:,1].min();scaleZ=8.6/(hi[2]-lo[2]);zc=(hi[2]+lo[2])/2
 out=[]
 for name,p,tri,col in groups:
  # Body width remains source-proportional; only source wheelsets widened to the existing track gauge.
  # Match outer tyre rim to rail top, source wheels span ±0.451m including their axle.
  p=p.copy();p[:,0]*=1.15 if not name.startswith('Wheels') else 1.86;p[:,1]=(p[:,1]-wmin)*1.12-.1155;p[:,2]=(p[:,2]-zc)*scaleZ
  out.append((name,p,tri,col))
 return out

def process(groups,balanced):
 vertices=[];indices=[];unique={};raw=0;bad=0;wheelmins=[]
 for name,p,tri,col in groups:
  # Protect wheel profile at rail contact in Ultra and Balanced; Balanced clusters only body.
  if balanced and not name.startswith('Wheels'):
   key=np.floor(p/.075+.5).astype(np.int32);_,inv=np.unique(key,axis=0,return_inverse=True);size=inv.max()+1;sums=np.zeros((size,3));np.add.at(sums,inv,p);counts=np.bincount(inv);p=sums/counts[:,None];tri=inv[tri]
  # Quantize to 0.5mm: geometry and normals stored in signed shorts; collapse only degenerate triangles.
  qp=np.round(p*2000).astype(np.int16);p=qp.astype(float)/2000;raw+=len(tri)
  normals=np.cross(p[tri[:,1]]-p[tri[:,0]],p[tri[:,2]]-p[tri[:,0]]);magn=np.linalg.norm(normals,axis=1);ok=magn>1e-8;bad+=int((~ok).sum());tri=tri[ok];normals=normals[ok]/magn[ok,None];qn=np.round(normals*32767).astype(np.int16)
  for t,n in zip(tri,qn):
   for v in t:
    key=tuple(qp[v])+tuple(n)+col
    if key not in unique:unique[key]=len(vertices);vertices.append(key)
    indices.append(unique[key])
 # source index count valid <=16-bit per car; exact face normals from converted positions.
 assert max(indices)<65535;v=np.array(vertices,dtype=np.int32); assert np.isfinite(v).all()
 raw=bytearray(struct.pack('<II',len(vertices),len(indices)))
 for item in vertices:raw.extend(struct.pack('<hhhhhhBBBB',*item))
 raw.extend(np.array(indices,dtype='<u2').tobytes())
 return bytes(raw),len(vertices),len(indices)//3,bad

def generate():
 blobs=[];meta=[]
 for name in FILES:
  file=SRC/(name+'.glb');groups=data(file);rows=[]
  for balanced in [False,True]:
   blob,n,tri,removed=process(groups,balanced);blobs.append(blob);rows.append({'vertices':n,'triangles':tri,'degenerate_or_collapsed_removed':removed,'runtime_bytes':len(blob)})
  meta.append({'model':name,'sha256':hashlib.sha256(file.read_bytes()).hexdigest(),'quality':rows})
 out=ROOT/'Assets/Scripts/QuaterniusRailData.cs';text='''// Generated by convert_train.py; CC0 model mesh data by Quaternius, adapted for Neon Express.\nusing System;\nnamespace NeonExpress {\n internal static class QuaterniusRailData {\n  public static byte[] Get(int kind,bool detailed){int id=kind*2+(detailed?0:1);switch(id){\n'''
 for i,b in enumerate(blobs):text+='   case '+str(i)+':return Convert.FromBase64String(Load'+str(i)+'());\n'
 text+='   default:throw new ArgumentOutOfRangeException(nameof(kind));}}\n'
 for i,b in enumerate(blobs):
  s=base64.b64encode(b).decode();chunks=[s[j:j+10000] for j in range(0,len(s),10000)];text+='  static string Load'+str(i)+'(){return string.Concat(new[]{\n'+',\n'.join('   "'+q+'"' for q in chunks)+'});}\n'
 text+=' }\n}\n';out.write_text(text);(SRC/'conversion.json').write_text(json.dumps(meta,indent=2)+'\n');print(json.dumps(meta,indent=2))
if __name__=='__main__':generate()
