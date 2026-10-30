"""Stage exact grass vertex streams, without FBX color/axis conversion."""
import json,sys,struct,io,shutil
from pathlib import Path
from PIL import Image
from granblue_archive import ROOT
sys.path.insert(0,str(ROOT/'Tools/Granblue/BlenderTools/GBFRBlenderTools-main'))
from Entities.MInfo_ModelInfo.ModelInfo import ModelInfo
src=ROOT/'RecoveredArt/GranblueFantasyRelink'
report=json.loads((src/'Folca/Grass/extraction_manifest.json').read_text(encoding='utf8'))
dst=ROOT/'Assets/_GranblueFantasyRelinkStudy/Documentation/Folca'
meshes={}
for model in report['models']:
    info=ModelInfo.GetRootAs((src/f'Raw/model/bg/{model}/{model}.minfo').read_bytes())
    lod=info.Lods(0);b=(src/f'Raw/model_streaming/lod0/{model}.mmesh').read_bytes()
    flags=[i for i in range(7) if lod.BufferTypes() & (1<<i)]
    assert {0,5,6}.issubset(flags),(model,flags)
    count=lod.VertexCount();buf=lod.Buffers(0)
    assert buf.Size()==count*32
    vertices=[struct.unpack_from('<3f10e',b,buf.Offset()+i*32) for i in range(count)]
    co=lod.Buffers(flags.index(5));uv=lod.Buffers(flags.index(6))
    assert co.Size()==count*4 and uv.Size()==count*4
    idx=lod.Buffers(lod.BuffersLength()-1)
    indices=list(struct.unpack_from('<'+'I'*lod.IndexCount(),b,idx.Offset()))
    assert max(indices)<count
    meshes[model]=dict(positions=[v[:3] for v in vertices],normals=[v[3:6] for v in vertices],tangents=[v[6:10] for v in vertices],uv0=[v[11:13] for v in vertices],uv1=[struct.unpack_from('<2e',b,uv.Offset()+i*4) for i in range(count)],colors=[list(b[co.Offset()+i*4:co.Offset()+i*4+4]) for i in range(count)],indices=indices)
    print(model,'vertices',count,'triangles',len(indices)//3)
report['meshStreams']=meshes
for name in ['noise_foliage_redtown_00_mmmx_r','wind_foliage_velocity1_00_mmmx_r']:
    b=(src/f'Raw/system/foliage/{name}.wtb').read_bytes()
    im=Image.open(io.BytesIO(b[b.index(b'DDS '):]))
    dest=ROOT/f'Assets/_GranblueFantasyRelinkStudy/Art/Grass/{name}.png';dest.parent.mkdir(parents=True,exist_ok=True);im.save(dest)
(dst/'grass_instances.json').write_text(json.dumps(report,ensure_ascii=False,separators=(',',':')),encoding='utf8')
print('STAGED exact source meshes and instances')
