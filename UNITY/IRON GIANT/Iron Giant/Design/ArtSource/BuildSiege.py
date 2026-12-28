import bpy,bmesh,math
from pathlib import Path
from math import sin,cos,pi
bpy.ops.wm.read_factory_settings(use_empty=True)
out=Path('Assets/Resources/Siege')
out.mkdir(exist_ok=True)
def save(name,v,f):
 m=bpy.data.meshes.new(name)
 m.from_pydata(v,[],f)
 bm=bmesh.new();bm.from_mesh(m)
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
 bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);bpy.context.scene.collection.objects.link(o)
 o.location=((len(bpy.data.objects)-1)%4*2.7,0,(len(bpy.data.objects)-1)//4*2.7)
 with (out/(name+'.obj')).open('w') as stream:
  stream.write('o '+name+'\n')
  for a in m.vertices:
   x,y,z=a.co;stream.write('v %.7f %.7f %.7f\n'%(-x,z,-y))
  for p in m.polygons:stream.write('f '+' '.join(str(i+1) for i in p.vertices)+'\n')
def lathe(name,profile,n=32,arc=360):
 v=[];f=[];k=len(profile)
 for i in range(n+(arc<360)):
  a=math.radians(arc)*(i/n-.5)
  for r,z in profile:v.append((r*sin(a),-z,r*cos(a)))
 for i in range(n):
  b=i*k;c=((i+1)%(len(v)//k))*k
  for j in range(k):
   h=(j+1)%k;f.append((b+j,b+h,c+h,c+j))
 if arc<360:f.extend([list(range(k)),list(range(n*k,n*k+k))])
 save(name,v,f)
lathe('Bearing',[(.72,-.5),(.94,-.5),(1,-.28),(1,.23),(.93,.5),(.76,.5),(.72,.32)])
lathe('Tube',[(.65,-.5),(.89,-.5),(.94,-.39),(.94,.26),(1,.32),(1,.45),(.95,.5),(.66,.5)],16)
lathe('Plug',[(.001,-.5),(.85,-.5),(1,-.32),(1,.28),(.85,.5),(.001,.5)],20)
lathe('Shutter',[(.02,.08),(.81,-.49),(.99,-.48),(1,.06),(.94,.29),(.32,.45),(.02,.5)],6,59)
lathe('Armor',[(.71,-.5),(.98,-.49),(1,.04),(.89,.36),(.77,.5),(.67,.46)],7,42)
lathe('Collar',[(.24,-.5),(.92,-.5),(1,-.36),(1,.36),(.92,.5),(.24,.5)],24)
lathe('Lens',[(.001,-.5),(.7,-.36),(1,0),(.86,.23),(.62,.39),(.24,.49),(.001,.5)])
lathe('Skull',[(.001,-.5),(.76,-.5),(.92,-.4),(1,.04),(.97,.21),(.83,.34),(.65,.42),(.4,.48),(.001,.5)],32)
lathe('Glass',[(.985,0),(1,.07),(.97,.22),(.89,.45),(.72,.69),(.46,.89),(.19,.98),(.001,1),(.001,.95),(.45,.83),(.67,.64),(.87,.36),(.94,0)])
lathe('Vertebra',[(.001,-.5),(.64,-.5),(.7,-.18),(.99,-.14),(1,.14),(.76,.38),(.65,.5),(.001,.5)],10)
lathe('Claw',[(.001,-.5),(.97,-.5),(1,-.23),(.62,.15),(.18,.5),(.001,.5)],8)
bpy.ops.wm.save_as_mainfile(filepath=str(Path('Design/ArtSource/Siege.blend').resolve()))

