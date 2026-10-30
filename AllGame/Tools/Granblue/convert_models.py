import importlib.util,sys,json,pathlib,time,traceback
import bpy
root=pathlib.Path(__file__).resolve().parents[2];addon=root/'Tools/Granblue/BlenderTools/GBFRBlenderTools-main'
spec=importlib.util.spec_from_file_location('gbfr_tools',addon/'__init__.py',submodule_search_locations=[str(addon)]);mod=importlib.util.module_from_spec(spec);sys.modules['gbfr_tools']=mod;spec.loader.exec_module(mod)
from gbfr_tools.gbfr_import import read_some_data
source=root/'RecoveredArt/GranblueFantasyRelink/Raw';out=root/'RecoveredArt/GranblueFantasyRelink/Converted/Models';out.mkdir(parents=True,exist_ok=True);reports=[]
manifest_path=pathlib.Path(sys.argv[sys.argv.index('--manifest')+1]) if '--manifest' in sys.argv else root/'Assets/_GranblueFantasyRelinkStudy/Documentation/Source/extraction_manifest.json'
manifest=json.loads(manifest_path.read_text(encoding='utf-8'))
for name in manifest['models']:
 if (out/(name+".fbx")).exists() and (out/(name+".json")).exists():
  reports.append(json.loads((out/(name+".json")).read_text()));continue
 t=time.monotonic()
 try:
  minfo=source/f'model/{name[:2]}/{name}/{name}.minfo';mmesh=source/f'model_streaming/lod0/{name}.mmesh'
  bpy.ops.wm.read_factory_settings(use_empty=True);read_some_data(bpy.context,str(minfo),[str(mmesh)])
  mats={m.name:int(m.get('MaterialID',-1)) for m in bpy.data.materials}
  bpy.ops.object.select_all(action='SELECT');bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'ARMATURE','MESH','EMPTY'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
  meshes=[dict(name=o.name,vertices=len(o.data.vertices),faces=len(o.data.polygons),materials=[m.name for m in o.data.materials]) for o in bpy.data.objects if o.type=='MESH'];rigs=[o for o in bpy.data.objects if o.type=='ARMATURE']
  report=dict(model=name,meshes=meshes,material_indices=mats,bones=sum(len(o.data.bones) for o in rigs),seconds=time.monotonic()-t)
  if rigs:bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),check_existing=False)
  (out/(name+'.json')).write_text(json.dumps(report,indent=2));reports.append(report);print('GBFR_MODEL_DONE',name,len(meshes),report['bones'],round(report['seconds'],2),flush=True)
 except Exception as e:reports.append(dict(model=name,error=str(e)));traceback.print_exc();print('GBFR_MODEL_FAILED',name,flush=True)
(manifest_path.parent/'model_conversion_report.json').write_text(json.dumps(reports,indent=2));print('GBFR_MODELS_COMPLETE',len(reports),sum('error' in r for r in reports),flush=True)
