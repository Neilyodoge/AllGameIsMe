import pathlib,json,sys,subprocess
r=pathlib.Path.cwd();sys.path.insert(0,str(r/'Tools/Granblue'));from granblue_archive import Archive
arc=Archive('D:/game/steam/steamapps/common/Granblue Fantasy Relink');raw=r/'RecoveredArt/GranblueFantasyRelink/Raw';plans=r/'Tools/Granblue/TexturePlans';exe=r/'Temp/WayfinderTools/dotnet10/dotnet.exe';dll=r/'Tools/Granblue/GraniteBridge/bin/Release/net10.0/GraniteBridge.dll'
for req in plans.glob('*_faces.json'):
 tile=req.name.split('_')[0];gts=f'granite/4k/gts/{tile}/{tile}.gts';arc.export([gts],raw);plan=plans/f'{tile}_faces_plan.json'
 subprocess.run([str(exe),str(dll),'plan',str(raw/gts),str(req),str(plan)],check=True,creationflags=subprocess.CREATE_NO_WINDOW)
 p=json.loads(plan.read_text());arc.export([f'granite/4k/gts/{tile}/{page}' for page in p['pages']],raw)
 with (plans/f'{tile}_faces_extract.log').open('w') as log:subprocess.run([str(exe),str(dll),'extract',str(raw/gts),str(req),str(r/'RecoveredArt/GranblueFantasyRelink/Converted/Granite'/tile)],check=True,stdout=log,stderr=subprocess.STDOUT,creationflags=subprocess.CREATE_NO_WINDOW)
 print('FACE_TEXTURES_DONE',tile,len(p['jobs']),flush=True)
p=r/'Tools/Granblue/convert_models.py';s=p.read_text();s=s.replace(' t=time.monotonic()',' if (out/(name+".fbx")).exists() and (out/(name+".json")).exists():\n  reports.append(json.loads((out/(name+".json")).read_text()));continue\n t=time.monotonic()');p.write_text(s)
