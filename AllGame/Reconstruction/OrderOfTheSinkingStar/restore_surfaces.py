"""World-space material inputs for the original overworld courtyard, Build 26825502."""
import json, struct, math, re
from functools import lru_cache
import numpy as np
from PIL import Image
from extract_region import out,root,entry,pc,project,decode,meshpaths,texpaths,mf,mt
data=json.loads((out/'Data/Overworld.json').read_text())
here=__import__('pathlib').Path(__file__).parent
params={};textures={};evidence={}; texstats={}
@lru_cache(None)
def props(name):
    k=name.lower()
    if k not in mt:return {}
    off,size=mt[k];mf.seek(off);lines=mf.read(size).decode('utf8','replace').splitlines()
    kv={}; inherited={}
    for line in lines:
        m=re.match(r'^(# )?([\w]+)\s+(.+?)\s*$',line)
        if m:
            key=m[2];v=m[3].strip('"'); (inherited if m[1] else kv)[key]=v
    parent=kv.get('parent','')
    return {**inherited,**(props(parent) if parent and k!=parent.lower() else {}),**kv}
def num(p,key,default):
    try:return float(p.get(key,default))
    except (ValueError,TypeError):return default
def vec(p,key,default):
    return [float(x) for x in p[key].strip('()').split()][:3] if key in p else list(default)
def tex(name,usage='rgb'):
    if not name or name.lower() in ['white','black','default','default-normal','flat-normal'] or name.lower() not in texpaths:return ''
    f=texpaths[name.lower()];key=(name.lower(),usage)
    if key in textures:return textures[key]
    h=f.read_bytes();size=struct.unpack_from('<I',h,8)[0]-40
    if len(h)-40==size:b=h[40:]
    else:
        try:b,_=decode(f,40)
        except Exception as e:raise ValueError((name,len(h),size,h[:40].hex())) from e
    w,ht=struct.unpack_from('<HH',h,12);fmt=h[20];row=((w+3)//4)*(8 if fmt in (0,2) else 16);pitch=(row+255)//256*256
    raw=b''.join(b[y*pitch:y*pitch+row] for y in range((ht+3)//4))
    if fmt==5:
        pitch=(w*4+255)//256*256; raw=b''.join(b[y*pitch:y*pitch+w*4] for y in range(ht));im=Image.frombytes('RGBA',(w,ht),raw)
    else:
        mode,bc,typ={0:('RGBA',1,'DXT1'),1:('RGBA',3,'DXT5'),2:('L',4,'BC4'),3:('RGB',5,'BC5')}[fmt]
        im=Image.frombytes(mode,(w,ht),raw,'bcn',(bc,typ))
    if usage=='lin' and fmt==2:im=im.convert('RGB')
    if name.lower()=='ter_grnd_sand_a-diffr':texstats['sourceSandMeanRGB']=np.round(np.asarray(im)[:,:,:3].mean((0,1)),2).tolist()
    dest=('Lin_' if usage=='lin' else '')+f.stem
    # Preserve source resolution on terrain colour maps; budget prop detail within the courtyard.
    im.thumbnail((1024,1024),Image.Resampling.LANCZOS)
    im.save(out/'Textures'/(dest+'.png'),compress_level=2);textures[key]=dest;return dest
def channel(p,key,default=0):return int(num(p,key,default))
for m in data['materials']:
    p=props(m['name']);s=p.get('shader',m['sourceShader']).lower()
    def first(*keys):return next((p[k] for k in keys if k in p),'')
    ground=s.startswith('ground_general');blend=ground or s=='blended2';guy=s=='guy';fol='foliage' in s
    base=first('color_map','DIFFR_A','DIFFR_tex','diffuse_tex','albedo_tex','DIFFR','detail_tex');bbase=first('DIFFR_B')
    cut='masked' in s;fx=s in ('world_merge','additive')
    opac=first('MASKS_tex','opacity_tex') if cut else (p.get('transparency_mask','') if p.get('transparency_mask_enabled')=='true' else '')
    m.update(tex=tex(base),layer=tex(bbase),normal=tex(first('NRML_tex_A','NRML_tex','normal_map'),'lin') if p.get('use_normals',p.get('use_normal_map','true'))!='false' else '',normalB=tex(p.get('NRML_tex_B',''),'lin'),mask=tex(first('MASKS_tex','masks_tex','blend_tex'),'lin') if blend else '',coverage=tex(opac,'lin'),tintA=tex(p.get('tint_map_A',p.get('tint_map','')) if ground or p.get('use_tint_map')=='true' else ''),tintB=tex(p.get('tint_map_B','')) if ground else '',colMask=tex(first('color_mask_tex','tint_mask_tex'),'lin') if p.get('use_color_mask',p.get('use_tint_mask'))=='true' else '',colorA=vec(p,'tint_color_A',vec(p,'color_modulate',(1,1,1))),colorB=vec(p,'tint_color_B',(1,1,1)),world=[num(p,'tint_map_offset_X',0),num(p,'tint_map_offset_Y',0),num(p,'tint_map_size_XY',0),num(p,'tint_map_rotation',0)],mapping=[int(ground and p.get('use_mesh_uvs_A')!='true'),int(ground and p.get('use_mesh_uvs_B')!='true'),num(p,'diffr_a_scale_XY',1),num(p,'diffr_b_scale_XY',1)],blendParams=[num(p,'blend_hardness',1),channel(p,'MASKS_blend_channel'),channel(p,'opacity_channel'),num(p,'NRML_str',1)],settings=[int(blend),int(guy),int(fol),int(ground)],cutout=cut,fx=(2 if s=='world_merge' else 1) if fx else 0,metal=num(p,'metalness',num(p,'metalness_A',0)),rough=[num(p,'rough_min',num(p,'rough_A_min',0)),num(p,'rough_max',num(p,'rough_A_max',1))],grid=tex(p.get('MASKS_grid_tex',''),'lin') if ground else '',gridParams=[channel(p,'MASKS_grid_channel',3),num(p,'grid_opac',0),num(p,'MASKS_scale_XY',1),num(p,'mask_cutoff',.4)])
# Validate record ids & vertex counts before attaching per-instance paint.
world=entry('levels','data-common/overworld.entities')
paint=(root/'data-common/overworld.all_paint_data').read_bytes()
n,g=struct.unpack_from('<II',paint,8);i=16;groups=[]
for _ in range(g):
    k,v=struct.unpack_from('<II',paint,i);groups.append((k,v,i+8));i+=8+v*4
assert len(paint)-i==n*8
refs=dict(np.frombuffer(paint,'<u4',offset=i).reshape(-1,2))
ld=(root/'data-common/overworld.all_lightmap_data').read_bytes();nl=struct.unpack_from('<I',ld,4)[0];lms={};i=8
for _ in range(nl):
    eid,ver,checksum,w,h,fmt,dim,pad,extra=struct.unpack_from('<5I4B',ld,i);assert ver==8 and fmt==4 and w%4==0 and h%4==0 and extra in (0,1)
    lms[eid]=(checksum,w,h,i+24);i+=44+w*h+(w*h*3//2)*extra
assert i==len(ld)
lmout=bytearray(1024*1024);lx=ly=rowH=0;lp=0
paintcolors=[];offsets={};current=0;before=[]
def packed(u):return (np.stack([(u>>(10*k))&1023 for k in range(3)],axis=1)/511.5-1).astype('<f4')[:,[0,2,1]]
@lru_cache(None)
def mesh(n):
    d,_=decode(meshpaths[n.lower()],12);v,checksum=struct.unpack_from('<II',d,4);stride=20 if d[14] else 12;start=56+stride*v
    def attrib(offset,dt,shape):return np.ndarray(shape,dt,d,start+offset,(20,np.dtype(dt).itemsize)) if len(shape)==2 else np.ndarray(shape,dt,d,start+offset,(20,))
    normals=packed(attrib(12,'<u4',(v,)));tangents=packed(attrib(16,'<u4',(v,)));uv2=attrib(8,'<u2',(v,2)).astype('<f4')/65535;uv2[:,1]=1-uv2[:,1]
    col=np.frombuffer(d,'u1',v*4,start+v*20)
    path=out/'Meshes'/(n+'.ssmesh');raw=path.read_bytes();assert raw[:4] in [b'SSM1',b'SSM2']
    v1,idx,sub=struct.unpack_from('<III',raw,4);length=16+v1*20+idx*4+sub*4
    path.write_bytes(b'SSM2'+raw[4:length]+normals.tobytes()+tangents.tobytes()+uv2.tobytes()+col.tobytes())
    return v,checksum
for it in data['items']:
    st=it['entityOffset'];seg=world[max(0,st-2600):st];start=seg.rfind(struct.pack('<Hff',0,0,80 if it['actor'] else it['p'][0]+80));assert start>=10
    eid=struct.unpack_from('<I',seg,start-10)[0]; it['id']=int(eid); v,ck=mesh(it['mesh']);ix=refs.get(eid);it['paint']=-1;it['light']=[0,0,0,0]
    tb=[]
    for k in range(26,29):
        a=seg.find(b'\xfd'+struct.pack('<Hf',k,1.),start+10);tb.append(struct.unpack_from('<f',seg,a+7)[0] if a>=0 else 1.)
    it['tintB']=tb
    if ix is not None:
        k,vc,off=groups[ix];assert (k,vc)==(ck,v)
        if ix not in offsets:
            offsets[ix]=current;paintcolors.append(paint[off:off+4*vc]);current+=vc
        it['paint']=offsets[ix]
    if eid in lms:
        k,w,h,o=lms[eid]
        if k==ck:
            if lx+w>1024:lx=0;ly+=rowH;rowH=0
            assert ly+h<=1024
            for j in range(h//4):
                pos=((ly//4+j)*256+lx//4)*16;lmout[pos:pos+w*4]=ld[o+j*w*4:o+(j+1)*w*4]
            it['light']=[lx/1024,ly/1024,w/1024,h/1024];lx+=w;rowH=max(rowH,h);lp+=1
w=2048;h=math.ceil(current/w);raw=b''.join(paintcolors);assert h and h<=8192
(out/'Data'/'WorldPaint.sstable').write_bytes(struct.pack('<4sii',b'PNT1',w,h)+raw+bytes(w*h*4-len(raw)))
(out/'Data'/'WorldIrradiance.sstable').write_bytes(struct.pack('<4sii',b'HDR1',1024,1024)+lmout)
wp=props('Ocean_Basic~overworld');data['water']={'wave':tex('water_ripple_directional_B-Mask','lin'),'caustic':tex(wp.get('caustics_texture','Water_Caustics_Flipbook_A'),'lin'),'base':vec(wp,'base_color',(0,.08,.18)),'deep':vec(wp,'depth_color',(0,.23,.46)),'fresnel':num(wp,'fresnel_pow',1.5)}
(out/'Data'/'Overworld.json').write_text(json.dumps(data,separators=(',',':')),encoding='utf8')
evidence.update(texstats,instances=len(data['items']),surfaceMaterials=len(data['materials']),meshCount=mesh.cache_info().currsize,paintInstances=sum(it['paint']>=0 for it in data['items']),uniquePaintStreams=len(offsets),bakedInstances=lp,sourceLightmaps=nl,terrainMaskTextures=len(textures),radius='courtyard and surrounding land; local scene only')
(here/'surface_sources.json').write_text(json.dumps(evidence,indent=2),encoding='utf8'); print(evidence)

