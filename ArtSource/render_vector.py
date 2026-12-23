import bpy,math,os
from mathutils import Vector
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
for idx,name in enumerate(['Idle_Loop','Sprint_Loop','Jump_Loop','Roll']):
 bpy.ops.wm.ply_import(filepath=ROOT+'/'+name+'.ply')
 o=bpy.context.object;o.name=name;o.location.x=(idx-1.5)*1.6
 mat=bpy.data.materials.new(name);mat.use_nodes=True
 n=mat.node_tree.nodes;bs=n.get('Principled BSDF');a=n.new('ShaderNodeVertexColor');a.layer_name=o.data.color_attributes[0].name
 mat.node_tree.links.new(a.outputs['Color'],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.48
 o.data.materials.clear();o.data.materials.append(mat)
 for p in o.data.polygons:p.use_smooth=True
 bpy.ops.object.text_add(location=(o.location.x,.05,.03));t=bpy.context.object;t.data.body=['DEPOT','SPRINT','JUMP','ROLL'][idx];t.data.align_x='CENTER';t.data.size=.15;t.rotation_euler=(math.radians(80),0,0)
 m=bpy.data.materials.new('label');m.diffuse_color=(.8,.85,.85,1);t.data.materials.append(m)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.015));floor=bpy.context.object;m=bpy.data.materials.new('floor');m.diffuse_color=(.055,.075,.09,1);floor.data.materials.append(m)
def point(obj,target):obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
for loc,power,color,size in [((-3,-4,5),1100,(1,.85,.72),4),((4,-3,3),900,(.65,.84,1),3),((0,3,5),1100,(.58,.85,1),4)]:
 bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=power;l.data.color=color;l.data.shape='DISK';l.data.size=size;point(l,(0,0,1))
bpy.ops.object.camera_add(location=(4,-9,4));cam=bpy.context.object;point(cam,(0,0,.92));cam.data.type='ORTHO';cam.data.ortho_scale=7.2;bpy.context.scene.camera=cam
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.use_denoising=False;sc.render.resolution_x=1440;sc.render.resolution_y=650;sc.render.resolution_percentage=100;sc.world.color=(.07,.08,.1);sc.render.filepath=ROOT+'/Vector-Courier-Animation-Preview.png';bpy.ops.render.render(write_still=True)
cam.location=(3,9,4);point(cam,(0,0,.92))
for obj in bpy.context.scene.objects:
 if obj.type=='FONT':obj.hide_render=True
sc.render.filepath=ROOT+'/Vector-Courier-Rear-Preview.png';bpy.ops.render.render(write_still=True)
