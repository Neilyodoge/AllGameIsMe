"""Recover Folca's authored foliage instances; never scatter substitute vegetation."""
import json, struct, hashlib, sys
from pathlib import Path
from granblue_archive import Archive, ROOT
from granblue_formats import decode_msg, material

arc = Archive('D:/game/steam/steamapps/common/Granblue Fantasy Relink')
path = 'layout/pc00/redtown_foliage_00.scene.msg'
raw = arc.read(path)
source = decode_msg(raw)
groups, models = [], set()
identity = [1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1]

def visit(node, parent_active=True, parent_matrix=identity):
    for typ, v in node.items():
        if not isinstance(v, dict): continue
        active = parent_active and v.get('mActive', True)
        local = v.get('mLocalMatrix', identity)
        world = [sum(parent_matrix[k*4+r]*local[c*4+k] for k in range(4)) for c in range(4) for r in range(4)]
        if typ == 'FoliageGroupSceneObject':
            table = v['GrassRenderParamsVector']; b = table['Binary']
            assert table['Version'] == 4 and len(b) == table['Size']*128
            instances = []
            for i in range(table['Size']):
                off = i*128; f = struct.unpack_from('<32f',b,off)
                model_id, index, flags, packed = struct.unpack_from('<4I',b,off+64)
                assert model_id>>16 == 12
                model = f'bg{model_id&65535:04x}'
                if active: models.add(model)
                instances.append(dict(index=index,model=model,position=f[0:3],rotation=f[4:7],scale=f[8:11],color=f[12:16],paintColor=f[20:24],packedColor=packed,flags=flags,auxiliary=f[24:32]))
            groups.append(dict(name=v['mName'][0],uuid=str(v['mUuid'][1]),active=active,worldMatrix=world,parameters=v['GrassShaderParams'],normalMode=v['mNormalMode'],notDeferred=v['mNotDeferred'],instances=instances))
        for child in v.get('mpChild',[]): visit(child,active,world)

visit(source['SceneHierarchy']['mRootSceneObject'])
paths=[path]
materials={}
for m in sorted(models):
    base=f'model/bg/{m}/{m}'
    paths.extend([base+'.minfo',f'model/bg/{m}/vars/0.mmat',f'model_streaming/lod0/{m}.mmesh'])
    if base+'.skeleton' in arc.paths:paths.append(base+'.skeleton')
    materials[m]=material(arc.read(f'model/bg/{m}/vars/0.mmat'))
paths += ['system/foliage/noise_foliage_redtown_00_mmmx_r.wtb','system/foliage/wind_foliage_velocity1_00_mmmx_r.wtb']
files=arc.export(paths,ROOT/'RecoveredArt/GranblueFantasyRelink/Raw')
out=ROOT/'RecoveredArt/GranblueFantasyRelink/Folca/Grass';out.mkdir(parents=True,exist_ok=True)
report=dict(source=path,sha256=hashlib.sha256(raw).hexdigest(),index_sha256=arc.sha256,models=sorted(models),groups=groups,materials=materials,files=files)
(out/'extraction_manifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps(dict(models=len(models),activeInstances=sum(len(g['instances']) for g in groups if g['active']),disabledInstances=sum(len(g['instances']) for g in groups if not g['active']),bytes=sum(f['size'] for f in files))))
