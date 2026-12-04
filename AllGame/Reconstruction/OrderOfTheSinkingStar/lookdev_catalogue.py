"""Generate the spaced-plane catalogue from shipped material definitions (no scene bake).
Run with --original NAME to export a single original-resolution RGBA map for inspection.
"""
from pathlib import Path
import argparse,collections,struct,re,json,functools,math,sys
from PIL import Image
import numpy as np
from extract_region import root,pc,mf,mt,texpaths,decode,project
here=Path(__file__).resolve().parent
gallery=project/'Assets/_SinkingStarStudy/LookDev'
warnings=[]
def raw_image(f):
    b=f.read_bytes(); w,h=struct.unpack_from('<HH',b,12);fmt=b[20];n=struct.unpack_from('<I',b,8)[0]-40
    d=b[40:] if len(b)-40==n else decode(f,40)[0]
    block={0:8,1:16,2:8,3:16,5:4}[fmt]; row=w*4 if fmt==5 else ((w+3)//4)*block
    height=h if fmt==5 else (h+3)//4;stride=(row+255)//256*256
    raw=b''.join(d[y*stride:y*stride+row] for y in range(height))
    if fmt==5:return Image.frombytes('RGBA',(w,h),raw),fmt
    mode,codec,label={0:('RGBA',1,'DXT1'),1:('RGBA',3,'DXT5'),2:('L',4,'BC4'),3:('RGB',5,'BC5')}[fmt]
    im=Image.frombytes(mode,(w,h),raw,'bcn',(codec,label))
    if fmt==3:
        rg=np.asarray(im)[:,:,:2];xy=rg.astype('f4')/127.5-1
        z=np.rint((np.sqrt(np.maximum(0,1-(xy*xy).sum(axis=2)))*.5+.5)*255).astype('u1')
        im=Image.fromarray(np.dstack((rg,z)))
    return im.convert('RGBA'),fmt
@functools.lru_cache(None)
def prop(k):
    o,z=mt[k];mf.seek(o);kv={};defaults={}
    for ln in mf.read(z).decode('utf8','replace').splitlines():
        m=re.match(r'^(# )?([\w.-]+)\s+(.+?)\s*$',ln)
        if m:(defaults if m[1] else kv)[m[2]]=m[3].strip('"')
    parent=kv.get('parent','').lower()
    return {**defaults,**(prop(parent) if parent in mt and parent!=k else {}),**kv}
def char(name,p):
    return p.get('shader','').lower() in ('guy','guy_hair','guy_face') or re.match(r'^(?:char|gob_acc|queen|warrior|bard|thief|wizard|guy|moonman|necromancer)(?:_|$)',name) is not None
def omit(k):
    return re.search(r'probe_array|(?:^|_)lightmap(?:s|_|$)|baked_irradiance|baked_lighting',k) is not None
def cat(k,keys):
    label=k.split('~')[0]
    if re.search(r'(?:diffuse|diffr|albedo|basecolor|[-_]bc)(?:$|[-_])',label):return '基础色'
    if re.search(r'(?:normal|nrml|[-_]nrm)(?:$|[-_])',label):return '法线'
    if re.search(r'(?:mask|opacity|roughness)(?:$|[-_])',label):return '遮罩与通道'
    if 'tint_map_A' in keys or 'tint_map_B' in keys or k.startswith(('tint_a','tint_b','islandtint','oceantint')):return '区域染色'
    if re.search(r'normal|nrml|(?:_|-)nrm(?:_|-|$)',k) or any(x in keys for x in ('NRML_tex','NRML_tex_A','NRML_tex_B','normal_map')):return '法线'
    if any(x in keys for x in ('DIFFR_A','DIFFR_B','DIFFR_tex','color_map','paintable_DIFFR_tex','diffuse_tex')) and not re.search(r'mask|alpha',k):return '基础色'
    if re.search(r'mask|(?:_|-)ao(?:_|-|$)|rough|alpha|opacity|metalness',k) or any('mask' in x.lower() for x in keys):return '遮罩与通道'
    if re.search(r'water|ocean|wave|foam|caustic|noise|gradient|fire|smoke|particle|cloud|flow|fx',k):return '水面与特效'
    return '其他纹理'
def family(k):
    if re.search(r'fol_|tree|leaf|leav|flower|hedge|grass_blade|bush|shroom|coral|weed|plant',k):return '植被'
    if re.search(r'water|ocean|caustic|fx|particle|force_field|gradient|cloud|flame|shader',k):return '水面与特效'
    if re.search(r'grnd|terrain|isle|sand|ground|rock|mountain|dirt|cobble|grass|mtn_|pebble|ter_',k):return '地形与岩石'
    if re.search(r'arch_|brick|plaster|marble|wall|roof|tile|stone_trim|wood|trim|castle',k):return '建筑与铺装'
    return '道具与其他'
def material_group(k):return k.split('~',1)[0]
def num(p,key,d):
    try:return float(p.get(key,d))
    except ValueError:return d
def col(p,key):return [float(v) for v in p.get(key,'(1 1 1)').strip('()').split()][:3]
def main():
    parser=argparse.ArgumentParser();parser.add_argument('--original');args=parser.parse_args()
    if args.original:
        f=texpaths[args.original.lower()];d=here/'原尺寸贴图';d.mkdir(exist_ok=True);file=d/(f.stem+'.png');im,_=raw_image(f);im.save(file);print(file);return
    (gallery/'Atlases').mkdir(parents=True,exist_ok=True)
    use=collections.defaultdict(lambda:collections.defaultdict(set));kept={};allraw=set();skipped=0
    for name in mt:
        p=prop(name);refs=[(k,v.lower()) for k,v in p.items() if k not in ('parent','shader','flag','material') and v.lower() in texpaths];allraw.update(v for _,v in refs)
        if char(name,p):skipped+=1;continue
        kept[name]=p
        for k,v in refs:
            if not omit(v) and not v.startswith('char_'):use[v][k].add(name)
    roles={n:cat(n,set(dd)) for n,dd in use.items()};order=['基础色','法线','遮罩与通道','区域染色','水面与特效','其他纹理']
    names=sorted(use,key=lambda n:(order.index(roles[n]),family(n),n));ix={k:i for i,k in enumerate(names)}
    raw=[];archive={}
    for ofs in range(0,len(names),64):
        atlas=Image.new('RGBA',(2048,2048))
        for j,k in enumerate(names[ofs:ofs+64]):
            f=texpaths[k];im,fmt=raw_image(f);width,height=im.size
            # Fit instead of stretching non-square source maps when displayed on their plane.
            im=Image.merge('RGBA',[band.resize((248,248),Image.Resampling.LANCZOS) for band in im.split()])
            padded=Image.fromarray(np.pad(np.asarray(im),((4,4),(4,4),(0,0)),mode='edge'));atlas.paste(padded,(j%8*256,j//8*256))
            users=sorted(set.union(*use[k].values()));raw.append(dict(name=f.stem,group=roles[k],family=family(k),width=width,height=height,page=ofs//64,slot=j,refs=len(users),example=users[0],fmt=fmt))
            archive[f.stem]={'roles':sorted(use[k]),'materials':users}
        atlas.save(gallery/'Atlases'/('Page%03d.png'%(ofs//64)),compress_level=2)
        if ofs%512==0:print('decoded',ofs+min(64,len(names)-ofs),'/',len(names),flush=True)
    by=collections.defaultdict(list)
    for n in kept:by[material_group(n)].append(n)
    samples=[];aliases={};noColour=0;seen={}
    for familyname,variants in sorted(by.items()):
        representative=familyname if familyname in variants else next((v for v in variants if v.endswith('~overworld')),variants[0]);p=kept[representative]
        def take(*keys):
            for key in keys:
                v=p.get(key,'').lower()
                if v in ix and v not in ('white','black','default','default-normal'):return ix[v]
            return -1
        base=take('DIFFR_tex','DIFFR_A','color_map','diffuse_tex','diffuse_texture','paintable_DIFFR_tex','detail_tex','albedo_tex','main_texture','base_color');layer=take('DIFFR_B')
        normal=take('NRML_tex','NRML_tex_A','normal_map','base_normal');mask=take('MASKS_tex','masks_tex','mask_A');tint=take('tint_map_A','tint_map');tintB=take('tint_map_B');normalB=take('NRML_tex_B');cut='masked' in p.get('shader','').lower()
        ca=col(p,'tint_color_A');cb=col(p,'tint_color_B')
        if base<0 and layer<0 and tint<0 and ca==[1.,1.,1.]:noColour+=1;continue
        val=dict(a=base,b=layer,n=normal,nB=normalB,tint=tint,tintB=tintB,mask=mask,opacity=take('OPAC_tex','opacity_tex'),color=ca,colorB=cb,cut=cut,metal=num(p,'metalness',num(p,'metalness_A',0)),rough0=num(p,'rough_min',num(p,'rough_A_min',.12)),rough1=num(p,'rough_max',num(p,'rough_A_max',.92)),shader=p.get('shader',''))
        sig=json.dumps(val,sort_keys=True)
        if sig in seen:aliases[seen[sig]].extend(variants);continue
        seen[sig]=representative;aliases[representative]=variants[:];samples.append(dict(name=representative,group=family(familyname+' '+(names[base] if base>=0 else '')),**val))
    for v in samples:v['refs']=len(aliases[v['name']])
    samples.sort(key=lambda i:(i['group'],i['name']))
    (gallery/'Catalogue.json').write_text(json.dumps(dict(raw=raw,samples=samples),ensure_ascii=False,separators=(',',':')),encoding='utf8')
    (here/'lookdev_sources.json').write_text(json.dumps(dict(textures=archive,materialFamilies=aliases),ensure_ascii=False,separators=(',',':')),encoding='utf8')
    stats=dict(totalDefinitions=len(mt),sourceTextureReferences=len(allraw),excludedCharacterDefinitions=skipped,uniqueTexturePlanes=len(raw),materialPlanes=len(samples),representedDefinitions=sum(v['refs'] for v in samples),sourceFamilyWithoutSurfaceSwatch=noColour,rawGroups=dict(collections.Counter(roles.values())),atlasPages=(len(raw)+63)//64)
    (here/'lookdev_counts.json').write_text(json.dumps(stats,ensure_ascii=False,indent=2),encoding='utf8');print(stats)
if __name__=='__main__':main()

