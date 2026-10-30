"""Restore serialized runtime material snapshots and the selected morning lighting.

Run after inspect_cult_render_source.py and before prepare_cult_render_bindings.py.
Only the local export manifests are changed, never the installed game files.
"""
import copy
import json
from inspect_cult_render_source import OUT, ROOT, obj, bundle, ref_key, Catalog

MODES = 'Darken Multiply ColorBurn LinearBurn DarkerColor Lighten Screen ColorDodge LinearDodge LighterColor Overlay SoftLight HardLight VividLight LinearLight PinLight HardMix Difference Exclusion Subtract Divide Hue Saturation Color Luminosity'.split()

def main():
    path = OUT / 'render_materials.json'
    source = json.loads(path.read_text(encoding='utf-8'))
    shader_key = next(k for k,v in source['shaders'].items() if v['m_Name'] == 'Hidden/BlendModes/DecalSpriteLighting/Grab')
    evidence = []
    lighting_managers = []
    catalog = Catalog()
    for label, asset_path in [('home','Assets/Scenes/Base Biome 1.unity'),
                              ('battle','Assets/Scenes/Dungeon Boss 1.unity')]:
        env,_ = bundle(catalog.resolve(asset_path)['main_bundle'])
        for reader in env.objects:
            if reader.type.name != 'MonoBehaviour': continue
            tree = reader.read_typetree()
            if 'morningSettings' not in tree: continue
            settings = {}
            for name in ['morningSettings','afternoonSettings','nightSettings']:
                key = ref_key(reader,tree[name])
                settings[name] = {'key':key,'source':obj(key).read_typetree()}
            lighting_managers.append({'label':label,'key':reader.assets_file.name.lower()+'_'+str(reader.path_id),
                'source':tree,'settings':settings})
    (OUT/'lighting_manager_source.json').write_text(json.dumps(lighting_managers,ensure_ascii=False,indent=2),encoding='utf-8')
    for path_h in OUT.glob('*_hierarchy.json'):
        h = json.loads(path_h.read_text(encoding='utf-8'))
        env,_ = bundle(h['bundle'])
        nodes = {n['gameObjectId']:n for n in h['nodes']}
        by_transform = {n['id']:n for n in h['nodes']}
        decals = {}
        for reader in env.objects:
            if reader.type.name != 'MonoBehaviour': continue
            t = reader.read_typetree()
            n = nodes.get(str(t.get('m_GameObject',{}).get('m_PathID')))
            if not n: continue
            if 'woolhavenDLCName' in t and not t.get('IN_DUNGEON'):
                n['runtimeStartActive'] = False
                n['runtimeStateSource'] = 'Interaction_DLCShrine.Start: !RevealedBaseYngyaShrine (new-game preview)'
            if 'constrainChildTransform' in t and 'BlendHeight' in t:
                decals[n['id']] = t
            if not n.get('normalActive') or not n.get('mesh'): continue
            mats = n.get('meshRenderer',{}).get('materials',[])
            # Empty serialized material means BlendModeEffect creates it at Awake.
            if t.get('shaderFamily') != 'DecalSpriteLighting' or not mats or (mats[0] and not mats[0].startswith('dynamic_')): continue
            key = 'dynamic_' + reader.assets_file.name.lower() + '_' + str(reader.path_id)
            props = {'m_Floats':[], 'm_Colors':[], 'm_TexEnvs':[]}
            textures = []
            snapshots = t['componentExtensionState']['shaderProperties']
            for p in snapshots:
                name,typ = p['name'],p['type']
                if typ == 0: props['m_Colors'].append([name,p['colorValue']])
                elif typ == 1: props['m_Colors'].append([name,dict(zip('rgba',p['vectorValue'].values()))])
                elif typ == 2: props['m_Floats'].append([name,p['floatValue']])
                elif typ == 3:
                    textures.append({'name':name,'key':ref_key(reader,p['textureValue']),
                        'scale':{'x':1,'y':1},'offset':{'x':0,'y':0}})
            source['materials'][key] = {'name':n['name']+'_'+str(reader.path_id), 'count':1,
                'shader':shader_key,'shaderName':source['shaders'][shader_key]['m_Name'],
                'textures':textures,'source':{'m_CustomRenderQueue':-1,
                'm_ValidKeywords':['BLENDMODES_MODE_'+MODES[t['blendMode']].upper()],
                'm_SavedProperties':props}}
            n['meshRenderer']['materials'] = [key]
            evidence.append({'hierarchy':path_h.name,'node':n['id'],'component':str(reader.path_id),'source':t})
        for n in h['nodes']:
            parent = decals.get(n['parent'])
            if parent and n.get('meshRenderer'):
                if parent['constrainChildTransform']: n['worldEuler'] = [-135,0,0]
                if parent.get('useInfluenceOverride'): n['stencilInfluence'] = parent['overrideInfluence']
        inherited = {}
        for n in h['nodes']:
            enabled = n['selfActive']
            season = n.get('season')
            if season:
                if season['onlyWinterMode']: enabled = False
                elif not season['useRenderer']: enabled = season['disableOnWinter']
            n['normalActive'] = enabled and n.get('runtimeStartActive',True) and inherited.get(n['parent'],True)
            inherited[n['id']] = n['normalActive']
        path_h.write_text(json.dumps(h,ensure_ascii=False,separators=(',',':')),encoding='utf-8')
    lighting = []
    for record in json.loads((OUT/'lighting_manager_source.json').read_text(encoding='utf-8')):
        setting = record['settings']['morningSettings']
        t = setting['source']
        reader = obj(setting['key'])
        d = {'kind':record['label'],'sourceKey':setting['key'],'source':t}
        for field in ['m_LutTexture_Shadow','m_LutTexture_Lit']:
            key = ref_key(reader,t[field])
            image = obj(key).read().image
            output = ROOT/'Assets/_CultOfTheLambStudy/Resources/CultLightingTextures'
            output.mkdir(exist_ok=True,parents=True)
            image.save(output/(key+'.png'))
            d[field] = 'CultLightingTextures/'+key
        lighting.append(d)
    (ROOT/'Assets/_CultOfTheLambStudy/Resources/CultLightingSource.json').write_text(json.dumps({'settings':lighting},ensure_ascii=False,indent=2),encoding='utf-8')
    path.write_text(json.dumps(source,ensure_ascii=False,indent=2),encoding='utf-8')
    (OUT/'dynamic_material_restore.json').write_text(json.dumps(evidence,ensure_ascii=False,indent=2),encoding='utf-8')
    print('Restored dynamic materials:',len(evidence),'lighting presets:',len(lighting))

if __name__ == '__main__': main()
