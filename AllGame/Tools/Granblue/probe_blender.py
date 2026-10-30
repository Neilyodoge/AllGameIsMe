import importlib.util,sys,json,pathlib
import bpy
root=pathlib.Path(r'D:/other/Fork/AllGameIsMe/AllGame');addon=root/'Tools/Granblue/BlenderTools/GBFRBlenderTools-main'
spec=importlib.util.spec_from_file_location('gbfr_tools',addon/'__init__.py',submodule_search_locations=[str(addon)]);mod=importlib.util.module_from_spec(spec);sys.modules['gbfr_tools']=mod;spec.loader.exec_module(mod)
from gbfr_tools.gbfr_import import read_some_data
bpy.ops.wm.read_factory_settings(use_empty=True)
source=root/'RecoveredArt/GranblueFantasyRelink/ModelProbe';read_some_data(bpy.context,str(source/'model/pl/pl0000/pl0000.minfo'),[str(source/'model_streaming/lod0/pl0000.mmesh')])
out=root/'RecoveredArt/GranblueFantasyRelink/Converted';out.mkdir(exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.export_scene.fbx(filepath=str(out/'pl0000.fbx'),use_selection=True,object_types={'ARMATURE','MESH','EMPTY'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
report={'meshes':[{'name':o.name,'vertices':len(o.data.vertices),'faces':len(o.data.polygons),'materials':[m.name for m in o.data.materials]} for o in bpy.data.objects if o.type=='MESH'],'bones':sum(len(o.data.bones) for o in bpy.data.objects if o.type=='ARMATURE')};(out/'pl0000_geometry_report.json').write_text(json.dumps(report,indent=2));print('GBFR_GEOMETRY',json.dumps(report))
