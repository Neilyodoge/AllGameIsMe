import pathlib,json,concurrent.futures,subprocess,time
root=pathlib.Path(__file__).resolve().parents[2];plans=root/'Tools/Granblue/TexturePlans';out=root/'RecoveredArt/GranblueFantasyRelink/Converted/Granite';out.mkdir(parents=True,exist_ok=True)
jobs=[]
for p in plans.glob('*_plan.json'):
 tile=p.stem.split('_')[0];j=json.loads(p.read_text());weights={}
 for v in j['jobs']:weights[v['hash']]=weights.get(v['hash'],0)+v['width']*v['height']
 groups=[[] for _ in range(4)];loads=[0]*4
 for h,area in sorted(weights.items(),key=lambda x:-x[1]):i=loads.index(min(loads));groups[i].append(h);loads[i]+=area
 for i,group in enumerate(groups):
  if not group:continue
  request=plans/f'{tile}_batch_{i}.json';request.write_text(json.dumps(group));jobs.append((tile,i,request,j['tileSet']))
def run(job):
 tile,i,request,gts=job;log=plans/f'{tile}_batch_{i}.log';t=time.monotonic()
 with log.open('w',encoding='utf-8') as stream:
  proc=subprocess.run([str(root/'Temp/WayfinderTools/dotnet10/dotnet.exe'),str(root/'Tools/Granblue/GraniteBridge/bin/Release/net10.0/GraniteBridge.dll'),'extract',gts,str(request),str(out/tile)],cwd=root,stdout=stream,stderr=subprocess.STDOUT,creationflags=subprocess.CREATE_NO_WINDOW)
 print('GRANITE_BATCH',tile,i,proc.returncode,round(time.monotonic()-t,2),flush=True);return dict(tile=tile,batch=i,code=proc.returncode,seconds=time.monotonic()-t)
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:results=list(pool.map(run,jobs))
missing=[];count=0
for p in plans.glob('*_plan.json'):
 tile=p.stem.split('_')[0]
 for j in json.loads(p.read_text())['jobs']:
  file=out/tile/j['hash']/(j['name']+'.tga')
  if not file.exists():missing.append(str(file))
  else:count+=1
report=dict(batches=results,expected=count+len(missing),converted=count,missing=missing);(plans/'conversion_report.json').write_text(json.dumps(report,indent=2));print('GRANITE_COMPLETE',count,'missing',len(missing),flush=True)
raise SystemExit(1 if missing or any(r['code'] for r in results) else 0)
