"""Rebuild a small selection of native LookDev props. Does not modify the courtyard meshes."""
from pathlib import Path
import json,struct,tempfile,sys
import numpy as np
from PIL import Image,ImageFont,ImageDraw
import extract_region as ex
from lookdev_catalogue import gallery,here,raw_image,prop,col,num,root
from reader import meshslots
out=gallery/'Models';out.mkdir(exist_ok=True)
items=[('GAME_SKIP_Lilypad_'+k,'跳石荷叶 '+k,'game_skip_lilypad_'+k.lower()) for k in 'ABCD']+[
('FOL_SWAM_Aquatic_Lotus_Flower_A','水生莲花','fol_swam_aquatic_lotus_flower_bb'),('FOL_SWAM_Aquatic_Lotus_Leaf_B','荷叶丛','fol_swam_aquatic_lotus_leaf_bb'),('GAME_SKIP_Stone_A','覆叶跳石 A','skipping_stone_fol_a'),('GAME_SKIP_Stone_B','覆叶跳石 B','skipping_stone_fol_b'),('TER_DET_Boulder_A','散落岩块','base_rock_a'),('TER_Cliff_Boulder_C','峭壁岩块','disp_rockcraggy_b_pbr'),('GAME_PROM_Boulder_A','机关巨石','boulder_a'),('STAT_Lotus_H','石雕莲花','stat_lotus')]
world=json.loads((gallery.parent/'Data/Overworld.json').read_text(encoding='utf8'));records={}
for e in world['items']:records.setdefault(e['mesh'],(e['tint'],e['tintB'],'城门地图实例'))
lf,table=ex.packtable('levels')
for level in ['skipping_stones','overworld']:
 off,sz=table[level];lf.seek(off);data=lf.read(sz)
 for name,p,st,end in meshslots(data):
  if name not in {n for n,_,_ in items} or name in records:continue
  try:
   _,_,a=ex.xf(data,st,p);pre=data[max(0,st-2600):st];start=pre.rindex(struct.pack('<Hff',0,0,p[0]));seg=pre[start+10:];bb=[]
   for k in range(26,29):
    q=seg.find(b'\xfd'+struct.pack('<Hf',k,1.));bb.append(struct.unpack_from('<f',seg,q+7)[0] if q>=0 else 1.)
   if all(0<=v<=8 for v in a+bb):records[name]=(a,bb,level+' 地图实例')
  except (ValueError,struct.error):pass
cat=json.loads((gallery/'Catalogue.json').read_text(encoding='utf8'));plan=json.loads((gallery/'Families.json').read_text(encoding='utf8'));alias=json.loads((here/'lookdev_sources.json').read_text(encoding='utf8'))['materialFamilies']
sid={a:j for j,s in enumerate(cat['samples']) for a in [s['name'],*alias.get(s['name'],[])]}
def family(j):return next(f['key'] for f in plan['families'] if j in f['variants'])
def texture(p,*keys):
 for k in keys:
  n=p.get(k,'').lower()
  if n in ex.texpaths and n not in ['white','black','default','default-normal','flat-normal']:
   f=ex.texpaths[n];dst=out/(f.stem+'.png')
   if not dst.exists():
    im,_=raw_image(f);size=np.array(im.size);target=tuple(np.maximum(1,np.rint(size*min(1,1024/max(size))).astype(int)))
    Image.merge('RGBA',[b.resize(target,Image.Resampling.LANCZOS) for b in im.split()]).save(dst)
   return dst.name
 return ''
def writefull(n,tmp):
 b,_=ex.decode(ex.meshpaths[n.lower()],12);v=struct.unpack_from('<I',b,4)[0];start=56+(20 if b[14] else 12)*v
 def att(k,dt,count):return np.ndarray((v,count),dt,b,start+k,(20,np.dtype(dt).itemsize))
 def packed(i):
  x=att(i,'<u4',1)[:,0];return (np.column_stack([(x>>j)&1023 for j in [0,20,10]])/511.5-1).astype('<f4')
 uv=att(8,'<u2',2).astype('<f4')/65535;uv[:,1]=1-uv[:,1]
 base=(tmp/'Meshes'/(n+'.ssmesh')).read_bytes();(out/(n+'.ssmesh')).write_bytes(b'SSM2'+base[4:]+packed(12).tobytes()+packed(16).tobytes()+uv.tobytes()+b[start+v*20:start+v*24])
def main():
 result=[]
 with __import__('contextlib').nullcontext(here.parents[1]/'Logs'/'SinkingStarModelStage') as tmp:
  tmp=Path(tmp);(tmp/'Meshes').mkdir(parents=True,exist_ok=True);ex.out=tmp;ex.material=lambda name:None
  for name,label,primary in items:
   slots=ex.exportmesh(name);writefull(name,tmp);parts=[]
   for n in slots:
    key=n.lower();p=prop(key);j=sid.get(key);s=cat['samples'][j] if j is not None else {};look=plan['looks'][j] if j is not None else {}
    a,b,src=records.get(name,(look.get('ea',[1,1,1]),look.get('eb',[1,1,1]),look.get('reason','材质默认')))
    if 'lilypad' in key and max(a)-min(a)<.03 and max(b)-min(b)<.03 and 'GAME_SKIP_Lilypad_A' in records:a,b,_=records['GAME_SKIP_Lilypad_A'];src='借用原版同系列 A 的颜色'
    if p.get('swap_entity_colors')=='true' and name in records:a,b=b,a
    op=texture(p,'OPAC_tex','opacity_tex','MASKS_tex') if 'masked' in p.get('shader','') else ''
    parts.append(dict(name=n,base=texture(p,'DIFFR_tex','DIFFR_A','color_map','diffuse_tex'),normal=texture(p,'NRML_tex','NRML_tex_A'),mask=texture(p,'tint_mask_tex') if p.get('use_tint_mask')=='true' else '',opacity=op,oc=int(num(p,'opacity_channel',0)),mc=int(num(p,'tint_mask_channel',0)),a=(np.array(a)*col(p,'tint_color_A')).tolist(),b=(np.array(b)*col(p,'tint_color_B')).tolist(),src=src))
   result.append(dict(mesh=name,label=label,family=family(sid[primary]),parts=parts))
 (out/'Models.json').write_text(json.dumps(dict(models=result),ensure_ascii=False,indent=1),encoding='utf8')
 im=Image.new('RGB',(1024,1024),'#203136');d=ImageDraw.Draw(im);font=ImageFont.truetype(str(root/'data/fonts/NotoSansCJKsc-Regular.otf'),38)
 for i,x in enumerate(result):d.text((i%2*512+12,i//2*128+32),f"{i+1:02}   "+x['label'],font=font,fill='#dbefde')
 im.save(out/'模型铭牌.png');print([(x['mesh'],[p['name'] for p in x['parts']]) for x in result])
if __name__=='__main__':main()

