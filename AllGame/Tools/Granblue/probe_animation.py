import bpy, pathlib, json
r=pathlib.Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(r/'RecoveredArt/GranblueFantasyRelink/Converted/Models/pl0000.blend'))
a=next(o for o in bpy.data.objects if o.type=='ARMATURE')
print('RIG',a.name,[list(row) for row in a.matrix_world], [(b.name,b.parent.name if b.parent else None,list(b.head_local)) for b in list(a.data.bones)[:12]],flush=True)
