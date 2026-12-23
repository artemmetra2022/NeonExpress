# Blender Python. Reads author GLTF data only. No scripts/imported executable from asset.
import bpy, json, pathlib, numpy as np, struct, os
from mathutils import Vector
ROOT=pathlib.Path(os.getcwd()); OUT=ROOT/'prop041qa'; OUT.mkdir(parents=True,exist_ok=True)
def read_acc(d,buf,index):
 a=d['accessors'][index]; bv=d['bufferViews'][a['bufferView']]
 dtype={5126:np.float32,5123:np.uint16,5125:np.uint32}[a['componentType']]
 nc={'SCALAR':1,'VEC2':2,'VEC3':3}[a['type']]
 offset=bv.get('byteOffset',0)+a.get('byteOffset',0);sz=np.dtype(dtype).itemsize
 return np.ndarray((a['count'],nc),dtype=dtype,buffer=buf,offset=offset,strides=(bv.get('byteStride',sz*nc),sz)).copy()
for name,goals in [('street_lamp_01',(2400,600)),('rock_face_02',(3200,900))]:
 P=ROOT/'inputs041'/name; d=json.loads((P/(name+'.gltf')).read_text()); raw=(P/(name+'.bin')).read_bytes()
 for lod,goal in enumerate(goals):
  records=[]
  for p in d['meshes'][0]['primitives']:
   mat=p['material']; attrs=p['attributes']
   # Preserve original glass mesh; convert to opaque warm emissive approximation for a single static mesh.
   v=read_acc(d,raw,attrs['POSITION']); uv=read_acc(d,raw,attrs['TEXCOORD_0']); faces=read_acc(d,raw,p['indices']).reshape(-1,3)
   mesh=bpy.data.meshes.new('source');mesh.from_pydata(v.tolist(),[],faces.tolist());mesh.update()
   layer=mesh.uv_layers.new(name='SourceUV')
   for loop in mesh.loops: layer.data[loop.index].uv = uv[loop.vertex_index]
   obj=bpy.data.objects.new('source',mesh);bpy.context.collection.objects.link(obj)
   bpy.context.view_layer.objects.active=obj;obj.select_set(True)
   if mat==0:
    dec=obj.modifiers.new('Mobile decimation','DECIMATE');dec.decimate_type='COLLAPSE';dec.ratio=min(1.,goal/len(faces));dec.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=dec.name)
   else:
    dec=obj.modifiers.new('Bulb simplification','DECIMATE');dec.ratio=.22 if lod==0 else .1;dec.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=dec.name)
   mesh=obj.data;mesh.calc_loop_triangles(); uv_layer=mesh.uv_layers.active.data
   for tri in mesh.loop_triangles:
    xyz=np.array([mesh.vertices[i].co[:] for i in tri.vertices]); uvs=np.array([uv_layer[l].uv[:] for l in tri.loops])
    if np.linalg.norm(np.cross(xyz[1]-xyz[0],xyz[2]-xyz[0]))<1e-8:continue
    for xyz_i,uv_i in zip(xyz,uvs):
     records.append([*xyz_i,*uv_i,mat])
   bpy.data.objects.remove(obj,do_unlink=True)
   if mesh.users==0:bpy.data.meshes.remove(mesh)
  arr=np.array(records,dtype='float32')
  np.save(OUT/(name+'-'+str(lod)+'.npy'),arr)
  print(name,lod,'TRIS',len(arr)//3,'bounds',arr[:,:3].min(0),arr[:,:3].max(0), flush=True)
