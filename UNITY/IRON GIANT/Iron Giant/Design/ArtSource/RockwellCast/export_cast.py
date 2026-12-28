import bpy,json,os
from pathlib import Path
src=Path('Design/ArtSource/RockwellCast').resolve()
dest=Path('Assets/Art/RockwellCast').resolve()
for name in [*json.loads((src/'Tasks.json').read_text()),*json.loads((src/'Tasks2.json').read_text())]:
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.gltf(filepath=str(src/(name+'.glb')))
 meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
 print('CHECK',name,len(meshes),sum(len(o.data.polygons) for o in meshes),[tuple(round(x,2) for x in o.dimensions) for o in meshes],flush=True)
 assert len(meshes)==1
 o=meshes[0]
 o.name=name
 o.data.name=name
 bpy.context.view_layer.objects.active=o
 bpy.ops.object.select_all(action='DESELECT')
 o.select_set(True)
 bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 from mathutils import Vector
 pts=[Vector(p) for p in o.bound_box]
 center=sum(pts,Vector())/8
 center.z=min(p.z for p in pts)
 h={'Jeep':2.28,'Suspenders':1.83,'Mustache':1.79,'Veteran':1.74,'Soldier':1.71,'Glasses':1.34,'Schoolboy':1.37,'Teen':1.63,'Blonde':1.32,'RedHat':1.36}.get(name,1.76)
 factor=h/o.dimensions.z
 for v in o.data.vertices:v.co=(v.co-center)*factor
 o.data.update()
 d=dest/name
 d.mkdir(parents=True,exist_ok=True)
 if not (d/(name+'.fbx')).exists():bpy.ops.export_scene.fbx(filepath=str(d/(name+'.fbx')),use_selection=True,object_types={'MESH'},bake_anim=False,path_mode='COPY',embed_textures=True,add_leaf_bones=False)
 if name!='Jeep':
  # Estimate shoulder height and trunk radius from this particular T-pose.
  verts=o.data.vertices
  w=max(abs(v.co.x) for v in verts)
  ends=[v.co.z for v in verts if abs(v.co.x)>.81*w]
  z=sum(ends)/len(ends)
  width=max([abs(v.co.x) for v in verts if z-.18*h<v.co.z<z-.11*h]+[.09*h])
  width=min(width,.46*w)
  hip=h*.465
  print('FIT',name,round(z/h,2),round(width/h,2),flush=True)
  arm=bpy.data.armatures.new(name+'Skeleton')
  rig=bpy.data.objects.new('Skeleton',arm)
  bpy.context.scene.collection.objects.link(rig)
  bpy.context.view_layer.objects.active=rig
  rig.select_set(True)
  bpy.ops.object.mode_set(mode='EDIT')
  def bone(n,start,end,parent=None):
   b=arm.edit_bones.new(n);b.head=start;b.tail=end
   if parent:b.parent=arm.edit_bones[parent]
   o.vertex_groups.new(name=n)
  bone('Hips',(0,0,hip),(0,0,hip+.05*h))
  bone('Spine',(0,0,hip+.05*h),(0,0,z),'Hips')
  bone('Head',(0,0,z),(0,0,h),'Spine')
  for sign,side in [(-1,'Right'),(1,'Left')]:
   x=sign*width
   k=sign*.065*h
   bone(side+'Arm',(x,0,z),(sign*w*.64,0,z),'Spine')
   bone(side+'ForeArm',(sign*w*.64,0,z),(sign*w,0,z),side+'Arm')
   bone(side+'UpLeg',(k,0,hip),(k,0,h*.25),'Hips')
   bone(side+'Leg',(k,0,h*.25),(k,0,h*.06),side+'UpLeg')
   bone(side+'Foot',(k,0,h*.06),(k,-.09*h,h*.035),side+'Leg')
  bpy.ops.object.mode_set(mode='OBJECT')
  def smooth(d):return max(0,min(1,.5+d/(h*.055)))
  for v in verts:
   x,y,t=v.co
   side='Left' if x>0 else 'Right'
   def put(n,q):
    if q>0:o.vertex_groups[n].add([v.index],q,'REPLACE')
   a=smooth(abs(x)-width)*smooth(t-z+.10*h)*smooth(z+.10*h-t)
   e=smooth(abs(x)-.64*w)
   put(side+'Arm',a*(1-e));put(side+'ForeArm',a*e)
   leg=smooth(hip-t)*(1-a)
   knee=smooth(.25*h-t);foot=smooth(.06*h-t)
   put(side+'UpLeg',leg*(1-knee));put(side+'Leg',leg*(knee-foot));put(side+'Foot',leg*foot)
   body=1-a-leg
   head=smooth(t-z-.045*h);spine=smooth(t-hip-.05*h)
   put('Hips',body*(1-spine));put('Spine',body*spine*(1-head));put('Head',body*spine*head)
  o.parent=rig
  o.modifiers.new('Skin','ARMATURE').object=rig
  o.select_set(True)
  bpy.ops.export_scene.fbx(filepath=str(d/(name+'Rig.fbx')),use_selection=True,object_types={'MESH','ARMATURE'},bake_anim=False,path_mode='STRIP',add_leaf_bones=False)
print('COMPLETE')
