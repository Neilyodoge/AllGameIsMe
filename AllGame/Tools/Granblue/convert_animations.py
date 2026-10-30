"""Bake original MOT local transforms on the original skeleton at 60 Hz."""
import bpy,pathlib,sys,json,math,bisect,traceback
from mathutils import Matrix,Vector,Quaternion,Euler
r=pathlib.Path(__file__).resolve().parents[2];sys.path.insert(0,str(r/'Tools/Granblue/ThirdParty/GBFRMotionTool-main'))
from package.mot import MotFile
src=r/'RecoveredArt/GranblueFantasyRelink';out=r/'Assets/_GranblueFantasyRelinkStudy/Art/Motions';out.mkdir(parents=True,exist_ok=True)
jobs={m:['6000'] for m in ['np0000','pl0200','pl0300','pl0400','pl0500','pl0600']}
for m in ['pl0000','pl0100']:jobs[m]=['0000','0001','0010','0011','0020','0021','0030','0040','0100','0101','0110','0200']
jobs['np0100']=['0000'];reports=[]
if '--jobs' in sys.argv:jobs=json.loads(pathlib.Path(sys.argv[sys.argv.index('--jobs')+1]).read_text())
if '--output' in sys.argv:out=pathlib.Path(sys.argv[sys.argv.index('--output')+1]);out.mkdir(parents=True,exist_ok=True)
def sample(ip,frame):
 if hasattr(ip,'value'):return ip.value
 if hasattr(ip,'values'):return ip.values[min(frame,len(ip.values)-1)] if ip.values else 0
 spl=ip.splines
 if not spl:return 0
 if frame<=spl[0].frame:return spl[0].value
 if frame>=spl[-1].frame:return spl[-1].value
 i=bisect.bisect_right([s.frame for s in spl],frame)-1;a,b=spl[i:i+2];t=(frame-a.frame)/(b.frame-a.frame)
 return (2*t**3-3*t*t+1)*a.value+(t**3-2*t*t+t)*a.m1+(-2*t**3+3*t*t)*b.value+(t**3-t*t)*b.m0
for mid,ids in jobs.items():
 for ident in ids:
  target=out/mid/(mid+'_'+ident+'.fbx'); target.parent.mkdir(exist_ok=True)
  if target.exists():continue
  f=src/'Raw'/mid[:2]/mid/(mid+'_'+ident+'.mot')
  if not f.exists():reports.append(dict(model=mid,motion=ident,missing=True));continue
  try:
   bpy.ops.wm.open_mainfile(filepath=str(src/'Converted/Models'/(mid+'.blend')));a=next(o for o in bpy.data.objects if o.type=='ARMATURE');bpy.context.view_layer.objects.active=a
   mot=MotFile();mot.fromFile(f.open('rb'));records={};ignored=[]
   for rec in mot.records:
    if rec.boneIndex<0:continue
    name='_'+format(rec.boneIndex,'03x')
    if rec.propertyIndex not in [0,1,2,3,4,5,7,8,9] or name not in a.pose.bones:ignored.append([rec.boneIndex,rec.propertyIndex]);continue
    records.setdefault(name,{})[rec.propertyIndex]=rec.interpolation
   action=bpy.data.actions.new(mid+'_'+ident);a.animation_data_create();a.animation_data.action=action
   rest={}
   for name in records:
    bone=a.data.bones[name];local=bone.parent.matrix_local.inverted()@bone.matrix_local if bone.parent else bone.matrix_local.copy();rest[name]=(local,local.decompose())
   for frame in range(max(1,mot.header.frameCount)):
    for name,rec in records.items():
     pb=a.pose.bones[name];local,(t,q,s)=rest[name];t=t.copy();e=q.to_euler('XYZ');s=s.copy()
     for prop,ip in rec.items():
      value=sample(ip,frame)
      if prop<3:t[prop]=value
      elif prop<6:e[prop-3]=value
      else:s[prop-7]=value
     basis=local.inverted()@Matrix.LocRotScale(t,e.to_quaternion(),s);bt,bq,bs=basis.decompose();pb.location=bt;pb.rotation_mode='QUATERNION';pb.rotation_quaternion=bq;pb.scale=bs
     pb.keyframe_insert('location',frame=frame);pb.keyframe_insert('rotation_quaternion',frame=frame);pb.keyframe_insert('scale',frame=frame)
   scene=bpy.context.scene;scene.render.fps=60;scene.frame_start=0;scene.frame_end=max(0,mot.header.frameCount-1);scene.frame_set(0)
   bpy.ops.object.select_all(action='DESELECT');a.select_set(True)
   bpy.ops.export_scene.fbx(filepath=str(target),use_selection=True,object_types={'ARMATURE'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y')
   reports.append(dict(model=mid,motion=ident,frames=mot.header.frameCount,bones=len(records),ignored_properties=ignored,source=str(f.relative_to(r))))
   print('MOTION_DONE',mid,ident,mot.header.frameCount,flush=True)
  except Exception as e:reports.append(dict(model=mid,motion=ident,error=str(e)));traceback.print_exc()
(r/'Tools/Granblue/animation_conversion_report.json').write_text(json.dumps(reports,indent=2));print('MOTIONS_COMPLETE',len(reports),flush=True)
