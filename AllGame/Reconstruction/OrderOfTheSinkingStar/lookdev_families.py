"""Group original maps by material; derive exhibit looks from material, entity and tint-map bindings."""
import collections,json,re,math
from functools import lru_cache
from PIL import Image,ImageDraw,ImageFont
import numpy as np
from lookdev_catalogue import here,gallery,prop,num,root
read=lambda p:json.loads(p.read_text(encoding='utf-8-sig'))
cat=read(gallery/'Catalogue.json');raw=cat['raw'];samples=cat['samples']
sources=read(here/'lookdev_sources.json');world=read(gallery.parent/'Data/Overworld.json')
ix={x['name'].lower():i for i,x in enumerate(raw)}
entities=collections.defaultdict(list)
paintdata=(gallery.parent/'Data/WorldPaint.sstable').read_bytes()
@lru_cache(maxsize=64)
def meshverts(mesh):
 b=(gallery.parent/'Meshes'/(mesh+'.ssmesh')).read_bytes();nv=int.from_bytes(b[4:8],'little')
 return np.frombuffer(b,'<f4',nv*3,16).reshape(-1,3)
def painted(e):
 if not e or e.get('paint',-1)<0:return .43
 v=meshverts(e['mesh']);red=np.frombuffer(paintdata,'u1',len(v)*4,12+e['paint']*4).reshape(-1,4)[:,0]
 # Use the upward part of the source mesh; a LookDev plane represents one surface, not the shoreline walls.
 return float(np.median(red[v[:,1]>=np.quantile(v[:,1],.65)])/255)
for e in world['items']:
 if not e['actor']:
  for n in e['mat']:entities[n.lower()].append(e)
def stem(n):
 return re.sub(r'[-_](?:diffr|diffuse|diffa|diff|bc|albedo|basecolor|normal|nrml|mask[s]?|blend|opacity)(?=$|~)','',n.lower())
@lru_cache(maxsize=4)
def page(p):return Image.open(gallery/'Atlases'/('Page%03d.png'%p)).convert('RGB')
def thumb(i):
 r=raw[i];x=r['slot']%8*256+4;y=r['slot']//8*256+4
 return np.asarray(page(r['page']).crop((x,y,x+248,y+248)).resize((32,32)))
def tintpos(i):
 a=thumb(i).astype(float); hi=a.max(2);lo=a.min(2)
 ok=(hi>45)&(hi<250)&(hi-lo>14)
 if not ok.any():return [.5,.5]
 keys=(a//32).astype(int);ids=keys[:,:,0]*64+keys[:,:,1]*8+keys[:,:,2];key=np.bincount(ids[ok]).argmax(); yy,xx=np.where(ok&(ids==key));j=len(xx)//2;return [(xx[j]+.5)/32,1-(yy[j]+.5)/32]
def cname(n):
 for pat,title in [('sand','沙地'),('rose','玫瑰'),('lilac','丁香'),('wood','木材'),('brick','砖墙'),('rock','岩石'),('grass','草地'),('dirt','泥土'),('leaf|leav','叶片'),('tile','地砖'),('tree','树木'),('metal','金属'),('water','水面')]:
  if re.search(pat,n):return title
 return '材质'
def palette(n):
 for pat,c in [('rose|blossom|flower',[.78,.22,.35]),('fol_|grass|moss|leaf|bush',[.25,.48,.12]),('sand',[.95,.76,.45]),('wood|bark|parquet',[.59,.34,.16]),('brick|clay',[.68,.35,.21]),('rock|stone|slate',[.66,.71,.76]),('dirt|soil',[.52,.36,.23])]:
  if re.search(pat,n):return c
 return [1,1,1]
families={};looks=[];assigned=set()
def family(k):return families.setdefault(k,dict(key=k,variants=[],maps=[]))
def add(f,i):
 if i>=0 and i not in f['maps']:f['maps'].append(i);assigned.add(i)
def bindings(s,l):return [s['a'],l['mix'],s['n'],s['tint'],s['b'],s['nB'],s['tintB'],l['cm'],s['opacity']]
for j,s in enumerate(samples):
 n=s['name'];p=prop(n);a=s['a'];key=stem(raw[a]['name']) if a>=0 else ('材质色_'+n.split('~')[0]);f=family(key);f['variants'].append(j)
 e=next((e for alias in [n,*sources['materialFamilies'].get(n,[])] for e in entities.get(alias,[]) if max(e['tint'])-min(e['tint'])>.025),None)
 if not e:e=next((e for alias in [n,*sources['materialFamilies'].get(n,[])] for e in entities.get(alias,[])),None)
 if s['shader'].startswith('ground'):
  e=next((it for it in entities.get(n,[]) if it['mesh'].upper().startswith(('ISLE','TER_'))),e)
 if 'fol_deci_flowers_rose_b' in key:
  e=next((it for it in entities.get(n,[]) if re.search('flower|lilac|rose',it['mesh'],re.I)),e)
 ea=e['tint'] if e else [1,1,1];eb=e['tintB'] if e else [1,1,1]
 if p.get('swap_entity_colors')=='true':ea,eb=eb,ea
 uv=[.5,.5];scale=1.;reason=('原版实例：'+e['mesh']) if e else '原版材质参数'
 if s['tint']>=0 and s['shader'].startswith('ground'):
  size=max(.01,num(p,'tint_map_size_XY',1));scale=min(.12,3/size)
  if e:
   x,z=e['p'][0]+80,e['p'][2]+69;rot=num(p,'tint_map_rotation',0)*math.pi/2;c=math.cos(rot);sn=math.sin(rot)
   uv=[((c*x+sn*z-num(p,'tint_map_offset_X',0))/size)%1,((c*z-sn*x-num(p,'tint_map_offset_Y',0))/size+1)%1]
  else:uv=tintpos(s['tint']);reason+=' · 区域图代表色'
 if not e and a>=0 and s['tint']<0 and s['color']==[1,1,1] and s['colorB']==[1,1,1]:
  ar=thumb(a).astype(float);gray=np.mean(ar.max(2)-ar.min(2))<22
  if gray:
   ea=eb=palette(key)
   if ea!=[1,1,1]:reason='展厅估色 · 无实例色'
 cm=ix.get(p.get('tint_mask_tex','').lower(),-1) if p.get('use_tint_mask')=='true' else -1
 mix=next((ix[p[k].lower()] for k in ('MASKS_tex','blend_tex','mask_A','masks_tex') if p.get(k,'').lower() in ix and p[k].lower() not in ('white','black','default')),-1)
 if mix<0:mix=s['mask']
 l=dict(ea=ea,eb=eb,uv=uv,scale=scale,mix=mix,cm=cm,mc=int(num(p,'MASKS_blend_channel',0)),cc=int(num(p,'tint_mask_channel',0)),strength=num(p,'blend_hardness',1),paint=painted(e),reason=reason)
 looks.append(l)
 for i in bindings(s,l):add(f,i)
# Collect sibling channels and variant references under their owning surface.
aliases={alias:key for key,f in families.items() for j in f['variants'] for alias in sources['materialFamilies'].get(samples[j]['name'],[])}
for i,r in enumerate(raw):
 k=stem(r['name'])
 if k in families:add(families[k],i)
 elif i not in assigned:
  counts=collections.Counter(aliases[z] for z in sources['textures'][r['name']]['materials'] if z in aliases)
  if counts:k=counts.most_common(1)[0][0]
  add(family(k),i)
def score(j):
 s=samples[j];return (s['name']=='ow_terrainblend_skipping_stones_a~overworld',bool(re.search('flower|lilac|rose',looks[j]['reason'],re.I)),looks[j]['reason'].startswith('原版实例'),s['tint']>=0,looks[j]['reason']!='展厅估色 · 无实例色',s['refs'])
featured=['ter_grnd_sand_a','fol_deci_flowers_rose_b','arch_thai_woodfloor_a','ter_grnd_rock_a','order_tile_sunset_radial_e','roof_tile_slate_b']
out=sorted(families.values(),key=lambda f:(featured.index(f['key']) if f['key'] in featured else 99,not bool(f['variants']),f['key']))
for f in out:
 f['variants'].sort(key=score,reverse=True);vs=f['variants']
 pref=bindings(samples[vs[0]],looks[vs[0]]) if vs else []
 f['maps']=list(dict.fromkeys(i for i in pref+f['maps'] if i>=0))
 f['label']=cname(f['key']) if vs else '辅助贴图'
 if f['key']=='fol_deci_flowers_rose_b' and 'Canopy' in looks[vs[0]]['reason']:f['label']='树冠'
assert assigned==set(range(len(raw)))
(gallery/'Families.json').write_text(json.dumps(dict(families=out,looks=looks),ensure_ascii=False,separators=(',',':')),encoding='utf8')
# Two columns of 1024x64 type strips per atlas; blank pixels separate cards.
dpath=gallery/'FamilySigns';dpath.mkdir(exist_ok=True)
font=ImageFont.truetype(str(root/'data/fonts/NotoSansCJKsc-Regular.otf'),34)
small=ImageFont.truetype(str(root/'data/fonts/NotoSansCJKsc-Regular.otf'),28)
def signs(names,stemname):
 for ofs in range(0,len(names),64):
  im=Image.new('RGB',(2048,2048),'#18282e');d=ImageDraw.Draw(im)
  for k,(label,desc) in enumerate(names[ofs:ofs+64]):
   x=k%2*1024;y=k//2*64
   d.rectangle((x+5,y+9,x+12,y+54),fill='#86c8a9');d.text((x+24,y+5),label,font=font,fill='#e5eee2',anchor='lt')
   d.text((x+24+d.textlength(label,font=font)+16,y+10),desc[:45],font=small,fill='#afc6c4',anchor='lt')
  im.save(dpath/(stemname+'%03d.png'%(ofs//64)),optimize=True)
signs([(f"{i+1:03}  {f['label']}",f['key']) for i,f in enumerate(out)],'Names')
signs([(v,'') for v in ['着色效果','原始输入','基础色','混合 / 遮罩','法线','区域染色','水面 / 特效','其他纹理']],'Roles')
print(len(out),'families;',len(assigned),'maps;',collections.Counter(l['reason'].split('：')[0].split(' ·')[0] for l in looks))

