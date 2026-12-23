import numpy as np, pathlib,json,base64,struct,hashlib
from PIL import Image
P=pathlib.Path('.').resolve(); PROJECT=pathlib.Path(__file__).resolve().parents[1]
out=PROJECT/'Assets/Scripts/PolyHavenPropsData.cs'
defs=[]; reports={}
for kind in ['street_lamp_01','rock_face_02']:
 arrays=[np.load(P/'prop041qa'/(kind+'-'+str(i)+'.npy')) for i in [0,1]]
 allco=np.concatenate(arrays)[:,:3]; lo=allco.min(0); hi=allco.max(0); span=hi-lo
 # Center horizontally, anchor lowest vertex to the ground. Keep natural scale.
 maps=np.array(Image.open(next((P/'inputs041'/kind/'textures').glob('*diff*'))).convert('RGB'))
 h,w,_=maps.shape
 source=json.loads((PROJECT/'ArtSource/PolyHavenPropsSources.json').read_text())[kind]
 source['bounds_min']=lo.tolist();source['bounds_max']=hi.tolist()
 source['actual_geometry']=[]
 for lod,arr in enumerate(arrays):
  q=np.round((arr[:,:3]-lo)/span*65535).clip(0,65535).astype(np.uint16)
  # Check after position quantization, not merely before.
  f=q.astype('float32')/65535*span
  tri=f.reshape(-1,3,3); nondeg=np.linalg.norm(np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]),axis=1)>1.2e-5
  idx=np.repeat(nondeg,3);q=q[idx];arr=arr[idx]
  uv=arr[:,3:5]%1
  rgb=maps[np.clip((uv[:,1]*h).astype(int),0,h-1),np.clip((uv[:,0]*w).astype(int),0,w-1)].astype(float)
  mat=arr[:,5].astype(int)
  if kind=='street_lamp_01':
   # Retain photographic texture variation; iron is a lighter muted blue in this winter art.
   rgb=np.clip(rgb*np.array([1.37,1.42,1.55])+np.array([28,39,50]),0,255)
   lum=rgb[mat==1].mean(axis=1)/255. if np.any(mat==1) else np.array([])
   rgb[mat==1]=np.stack([220+35*lum,149+65*lum,78+65*lum],axis=1)
   rgb[mat==2]=[255,221,155]; alpha=np.where(mat==0,0,255)
  else:
   # Red sandstone art-direction: texture's own tone range guides colour;
   # preserve colour variation, lift orange strata only.
   rgb=np.clip(rgb*.88+np.array([68,27,6]),0,255);alpha=np.full(len(rgb),41)
  rec=np.zeros(len(q),dtype=[('xyz','<u2',(3,)),('rgba','u1',(4,))])
  rec['xyz']=q; rec['rgba'][:,:3]=np.round(rgb).astype('u1');rec['rgba'][:,3]=alpha
  b=rec.tobytes();enc=base64.b64encode(b).decode()
  name=('Lamp' if kind=='street_lamp_01' else 'Rock')+('Ultra' if lod==0 else 'Balanced')
  defs.append('internal static readonly string[] '+name+'={\n'+',\n'.join('"'+enc[i:i+4096]+'"' for i in range(0,len(enc),4096))+'};')
  source['actual_geometry'].append({'variant':name,'triangles':len(rec)//3,'vertex_records':len(rec),'packed_sha256':hashlib.sha256(b).hexdigest(),'packed_color_min':rgb.min(0).tolist(),'packed_color_max':rgb.max(0).tolist()})
 # coordinates normalized relative to center/ground; span meters retained
 vname=('Lamp' if kind=='street_lamp_01' else 'Rock')+'Size'
 defs.append('internal static readonly float[] '+vname+'={'+(','.join(f'{v:.9f}f' for v in span))+'};')
 reports[kind]=source
out.write_text('namespace NeonExpress {\ninternal static class PolyHavenPropsData {\n'+'\n'.join(defs)+'\n}\n}\n')
(PROJECT/'ArtSource/PolyHavenPropsSources.json').write_text(json.dumps(reports,indent=2))
