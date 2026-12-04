"""Parse tagged UE5 Map<FGuid,FAtomColorId>, then match source AtomModel primitive UUIDs."""
from pathlib import Path
import json, struct, re, collections
import numpy as np
from PIL import Image
def read_colors(work):
 models=json.loads((work/'atom-models.json').read_text('utf8'))
 modelids={m:{p['id'].replace('-',''):i for i,p in enumerate(pr) if p.get('id')} for m,pr in models.items()}
 # Native Atom color is already sRGB floats, independent of converted Gobo linear overrides.
 extras={}
 for ps in models.values():
  for p in ps:
   for part in p['parts']:
    for surface in part.get('ColorSurfaces',[]):
     c=surface.get('Color',{});v=c.get('Color',{});k=c.get('Id')
     if k is not None and v:extras[k]=[round(255*v.get(t,0)) for t in 'RGB']
 instances={}; rows=[()]; dedup={():0}; matches=0;unknown=collections.Counter()
 for layer in ['Terrain','Render','Gameplay','Foliage']:
  a=json.loads((work/('B0_Room_003_'+layer+'.json')).read_text('utf8'));ns=(work/(layer+'-names.txt')).read_text('utf-8-sig').splitlines()
  names=lambda key:struct.pack('<II',ns.index(key),0)
  data=(work/('B0_Room_003_'+layer+'.umap')).read_bytes();base=struct.unpack_from('<I',data,4)[0]
  exports=[list(map(int,l.split())) for l in (work/(layer+'-exports.tsv')).read_text('utf-8-sig').splitlines()]
  marker=names('Overrides')+names('MapProperty')
  for i,x in enumerate(a):
   p=x.get('Properties',{});m=(p.get('AtomModel') or {}).get('ObjectPath','').split('.')[0]
   if not p.get('ModelColoringData') or not m in modelids:continue
   _,off,size=exports[i];b=data[base+off:base+off+size];loc=b.find(marker);assert loc>=0,(layer,i)
   start=loc+41;sz=struct.unpack_from('<i',b,loc+16)[0];discard,count=struct.unpack_from('<ii',b,start);assert discard==0 and sz==8+count*53,(i,sz,count)
   ov={}
   for j in range(count):
    k=start+8+53*j;guid=''.join('%08X'%v for v in struct.unpack_from('<4I',b,k));v=struct.unpack_from('<i',b,k+41)[0];assert b[k+16:k+32]==names('AtomColorId')+names('IntProperty')
    ix=modelids[m].get(guid)
    if ix is None:unknown[layer]+=1
    else:ov[ix]=v;matches+=1
   row=tuple(sorted(ov.items()))
   if row not in dedup:dedup[row]=len(rows);rows.append(row)
   instances[layer,i]=dedup[row]
 print('Override rows:',len(rows),'exact GUID matches:',matches,'unresolved:',unknown,flush=True)
 return instances,rows,extras,dict(matches=matches,unresolved=dict(unknown))
def atlas(dest,rows,palette):
 width=max(1,max((key for row in rows for key,_ in row),default=0)+1);h=len(rows)
 out=np.zeros((h,width,4),np.uint8)
 for i,row in enumerate(rows):
  for index,k in row:
   if k in palette:out[h-1-i,index]=[*palette[k],255]
 Image.fromarray(out).save(dest)
