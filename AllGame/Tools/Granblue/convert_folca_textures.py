import json,subprocess,concurrent.futures,time
from pathlib import Path
r=Path(__file__).resolve().parents[2];plans=r/'RecoveredArt/GranblueFantasyRelink/Folca/TexturePlans';out=r/'RecoveredArt/GranblueFantasyRelink/Converted/Granite'
exe=r/'Tools/Granblue/Runtime/dotnet10/dotnet.exe';dll=r/'Tools/Granblue/GraniteBridge/bin/Release/net10.0/GraniteBridge.dll';jobs=[]
for p in plans.glob('*_plan.json'):
 tile=p.name.split('_')[0];data=json.loads(p.read_text());assert not data.get('missingTextures'), (p,data['missingTextures']);hashes={j['hash'] for j in data['jobs'] if not (out/tile/j['hash']/(j['name']+'.tga')).exists()};req=plans/f'{tile}_missing.json';req.write_text(json.dumps(sorted(hashes)))
 if hashes:jobs.append((tile,data,req))
def run(job):
 tile,data,req=job;t=time.monotonic()
 with (plans/f'{tile}_extract.log').open('w') as log:
  proc=subprocess.run([str(exe),str(dll),'extract',data['tileSet'],str(req),str(out/tile)],stdout=log,stderr=subprocess.STDOUT,creationflags=subprocess.CREATE_NO_WINDOW)
 print('TILE_DONE',tile,proc.returncode,round(time.monotonic()-t,1),flush=True)
with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:list(pool.map(run,jobs))
missing=[];count=0
for p in plans.glob('*_plan.json'):
 tile=p.name.split('_')[0]
 for j in json.loads(p.read_text())['jobs']:
  f=out/tile/j['hash']/(j['name']+'.tga');count+=1
  if not f.exists():missing.append(str(f))
(plans/'conversion_report.json').write_text(json.dumps(dict(expected=count,missing=missing),indent=2));print('FOLCA_TEXTURES_COMPLETE',count,'missing',len(missing),flush=True)
