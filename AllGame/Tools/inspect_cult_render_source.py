"""Recover the selected scenes' material states and the gameplay camera source."""
from __future__ import annotations
from collections import Counter
from functools import lru_cache
import json
from pathlib import Path
import re
import original_typetree
import UnityPy
from cult_catalog import BUNDLES, Catalog, DATA
from extract_cult_scenes import ref_key
from extract_cult_spine import GROUPS, read_asset

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / 'Assets/_CultOfTheLambStudy/Documentation/Source'
INDEX = json.loads((OUT / 'bundle_index.json').read_text(encoding='utf-8'))

@lru_cache(maxsize=8)
def bundle(name):
    env = UnityPy.load(str(BUNDLES / name))
    return env, {(o.assets_file.name.lower(), o.path_id): o for o in env.objects}

def obj(key):
    cab, pid = key.rsplit('_', 1)
    base = re.search(r'cab-[a-f0-9]+', cab).group(0)
    env, items = bundle(INDEX['cabToBundle'][base])
    return items[(cab, int(pid))]

def main():
    counts = Counter()
    catalog = Catalog()
    spine_materials = {}
    for group, paths in GROUPS.items():
        _, _, reader = read_asset(catalog, paths[1])
        spine_materials[group] = [ref_key(reader, ref) for ref in reader.read_typetree()['materials']]
        counts.update(spine_materials[group])
    for path in OUT.glob('*_hierarchy.json'):
        hierarchy = json.loads(path.read_text(encoding='utf-8'))
        env, _ = bundle(hierarchy['bundle'])
        seasons = {}
        renderer_settings = {}
        for reader in env.objects:
            if reader.type.name in ('SpriteRenderer', 'MeshRenderer'):
                tree = reader.read_typetree()
                renderer_settings[(str(tree['m_GameObject']['m_PathID']),reader.type.name)] = {
                    'shadowCastingMode':tree.get('m_CastShadows',0),
                    'receiveShadows':bool(tree.get('m_ReceiveShadows',False))}
                continue
            if reader.type.name != 'MonoBehaviour': continue
            tree = reader.read_typetree()
            if 'ActivateOnWinter' not in tree: continue
            seasons[str(tree['m_GameObject']['m_PathID'])] = {
                'activateOnWinter':bool(tree['ActivateOnWinter']),
                'disableOnWinter':bool(tree['DisableOnWinter']),
                'onlyWinterMode':bool(tree['OnlyInOnlyWinterMode']),
                'useRenderer':bool(tree['useRenderer'])}
        normal_active = {}
        for n in hierarchy['nodes']:
            for field,typ in [('sprite','SpriteRenderer'),('meshRenderer','MeshRenderer')]:
                if field in n: n[field].update(renderer_settings.get((n['gameObjectId'],typ),{}))
            season = seasons.get(n['gameObjectId'])
            enabled = n['selfActive']
            if season:
                n['season'] = season
                if season['onlyWinterMode']: enabled = False
                elif not season['useRenderer']: enabled = season['disableOnWinter']
            n['normalActive'] = enabled and n.get('runtimeStartActive', True) and normal_active.get(n['parent'], True)
            normal_active[n['id']] = n['normalActive']
        path.write_text(json.dumps(hierarchy,ensure_ascii=False,separators=(',',':')),encoding='utf-8')
        for n in hierarchy['nodes']:
            if not n['normalActive']: continue
            if n.get('sprite'):
                counts[n['sprite']['material']] += 1
            if n.get('meshRenderer'):
                counts.update(n['meshRenderer']['materials'])
    materials, shaders, errors = {}, {}, {}
    for key, count in counts.items():
        if not key: continue
        try:
            reader = obj(key)
            tree = reader.read_typetree()
            shader_key = ref_key(reader, tree['m_Shader'])
            if shader_key not in shaders:
                shader = obj(shader_key).read_typetree()
                shaders[shader_key] = shader.get('m_ParsedForm', {'m_Name': shader.get('m_Name')})
            textures = []
            for name, value in tree['m_SavedProperties']['m_TexEnvs']:
                textures.append({'name': name, 'key': ref_key(reader, value['m_Texture']),
                                 'scale': value['m_Scale'], 'offset': value['m_Offset']})
            materials[key] = {'name': tree['m_Name'], 'count': count, 'shader': shader_key,
                              'shaderName': shaders[shader_key].get('m_Name'),
                              'textures': textures, 'source': tree}
        except Exception as exc:
            errors[key] = repr(exc)
    (OUT / 'render_materials.json').write_text(json.dumps(
        {'materials': materials, 'shaders': shaders, 'spineMaterials': spine_materials,
         'errors': errors}, ensure_ascii=False, indent=2), encoding='utf-8')
    print('Materials', len(materials), 'Shaders', len(shaders), 'Errors', errors)
    print('Renderer uses per shader:', Counter({s: sum(m['count'] for m in materials.values()
        if m['shaderName'] == s) for s in {m['shaderName'] for m in materials.values()}}))
    data = []
    for asset in ('Assets/Prefabs/Game Prefab (Non-Dungeon Variant).prefab',
                  'Assets/Scenes/Dungeon Boss 1.unity'):
        location = catalog.resolve(asset)
        env, _ = bundle(location['main_bundle'])
        gos = {o.path_id: o.read_typetree() for o in env.objects if o.type.name == 'GameObject'}
        for o in env.objects:
            if o.type.name not in ('Camera', 'MonoBehaviour', 'Transform'): continue
            t = o.read_typetree()
            name = gos.get(t.get('m_GameObject', {}).get('m_PathID'), {}).get('m_Name','')
            if o.type.name == 'Camera' or 'targetDistance' in t or (o.type.name == 'Transform' and 'camera' in name.lower()):
                data.append({'asset': asset, 'bundle': location['main_bundle'], 'type': o.type.name,
                             'pathID': str(o.path_id), 'name': name, 'source': t})
    (OUT / 'gameplay_camera_source.json').write_text(json.dumps(
        {'objects': data}, ensure_ascii=False, indent=2), encoding='utf-8')
    print('Camera source objects', len(data))

if __name__ == '__main__': main()
