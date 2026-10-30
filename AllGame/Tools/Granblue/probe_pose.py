import bpy,pathlib
r=pathlib.Path.cwd();bpy.ops.wm.open_mainfile(filepath=str(r/'RecoveredArt/GranblueFantasyRelink/Converted/Models/pl0000.blend'));a=next(o for o in bpy.data.objects if o.type=='ARMATURE')
for n in ['_900','_000','_001']:
 b=a.data.bones[n];p=a.pose.bones[n];print(n,'rest',list(b.matrix_local.to_euler()),'basis',list(p.matrix_basis.to_euler()),'pose',list(p.matrix.to_euler()))
