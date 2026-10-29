"""Stage original compiled shaders and texture bindings for the selected scenes.

Shaders remain in the shipped Windows bundles. Materials are reconstructed from
their serialized source values at Editor/runtime load, avoiding lossy substitutes.
"""
from __future__ import annotations
import hashlib
import json
from pathlib import Path
import re
import shutil
from inspect_cult_render_source import ROOT, OUT, INDEX, BUNDLES, obj, bundle

RESOURCE = ROOT / 'Assets/_CultOfTheLambStudy/Resources'
TEXTURES = RESOURCE / 'CultMaterialTextures'
SHADERS = ROOT / 'Assets/StreamingAssets/CultOfTheLamb/Shaders'

def stage_shader_bundle(filename):
    env, _ = bundle(filename)
    reader = next(o for o in env.objects if o.type.name == 'AssetBundle')
    tree = reader.read_typetree()
    adapted = bool(tree['m_IsStreamedSceneAssetBundle'])
    output_name = filename.replace('.bundle','-shaders.bundle') if adapted else filename
    dst = SHADERS / output_name
    if adapted:
        # Expose the scene's embedded shaders as ordinary assets. Shader object
        # bytecode stays unchanged; no GameObject or MonoBehaviour is instantiated.
        shaders = [o for o in env.objects if o.type.name == 'Shader' and o.assets_file is reader.assets_file]
        refs = [{'m_FileID':0,'m_PathID':o.path_id} for o in shaders]
        tree['m_Name'] = tree['m_AssetBundleName'] = 'cult-original-shaders-' + filename[:32]
        tree['m_IsStreamedSceneAssetBundle'] = False
        tree['m_PreloadTable'] = refs
        tree['m_Container'] = [('shaders/'+str(o.path_id)+'.shader',
            {'preloadIndex':i,'preloadSize':1,'asset':refs[i]}) for i,o in enumerate(shaders)]
        tree['m_SceneHashes'] = []
        reader.save_typetree(tree)
        dst.write_bytes(env.file.save(packer='lz4'))
    elif not dst.exists() or (BUNDLES/filename).stat().st_size != dst.stat().st_size:
        shutil.copy2(BUNDLES/filename,dst)
    return output_name, {'name':output_name,'sourceName':filename,'bytes':dst.stat().st_size,
        'internalName':tree['m_Name'],'containerAdapted':adapted,
        'sha256':hashlib.sha256(dst.read_bytes()).hexdigest()}

def main():
    source = json.loads((OUT / 'render_materials.json').read_text(encoding='utf-8'))
    TEXTURES.mkdir(parents=True, exist_ok=True)
    SHADERS.mkdir(parents=True, exist_ok=True)
    textures, bundles, records, errors = {}, {}, [], {}
    for key, mat in source['materials'].items():
        shader_cab = re.search(r'cab-[a-f0-9]+', mat['shader']).group(0)
        shader_bundle = INDEX['cabToBundle'][shader_cab]
        if shader_bundle not in bundles:
            _, bundles[shader_bundle] = stage_shader_bundle(shader_bundle)
        staged_shader_bundle = bundles[shader_bundle]['name']
        props = mat['source']['m_SavedProperties']
        record = {'key':key, 'name':mat['name'], 'shaderName':mat['shaderName'],
                  'shaderBundle':staged_shader_bundle, 'queue':mat['source'].get('m_CustomRenderQueue', -1),
                  'keywords':mat['source'].get('m_ValidKeywords', mat['source'].get('m_ShaderKeywords','').split()),
                  'disabledPasses':mat['source'].get('disabledShaderPasses', []),
                  'floats':[{'name':k,'value':v} for k,v in props['m_Floats'] + props.get('m_Ints',[])],
                  'colors':[{'name':k,**v} for k,v in props['m_Colors']], 'textures':[]}
        for ref in mat['textures']:
            texture_key = ref['key']
            if texture_key and texture_key not in textures:
                try:
                    reader = obj(texture_key)
                    tree = reader.read_typetree()
                    tex = {'key':texture_key,'name':tree.get('m_Name',''), 'kind':reader.type.name}
                    if reader.type.name == 'Texture2D':
                        output = TEXTURES / (texture_key + '.png')
                        if not output.exists(): reader.read().image.save(output)
                        tex.update({'resourcePath':'CultMaterialTextures/'+texture_key,
                                    'width':tree['m_Width'],'height':tree['m_Height'],
                                    'colorSpace':tree.get('m_ColorSpace',1),
                                    'settings':tree.get('m_TextureSettings',{})})
                    textures[texture_key] = tex
                except Exception as exc:
                    errors[texture_key] = str(exc)
            record['textures'].append({'name':ref['name'],'key':texture_key,
                'resourcePath':textures.get(texture_key,{}).get('resourcePath',''),
                'scale':[ref['scale']['x'],ref['scale']['y']],
                'offset':[ref['offset']['x'],ref['offset']['y']]})
        records.append(record)
    result = {'materials':records,'bundles':list(bundles.values()),'textures':list(textures.values()),
              'spine':[{'group':k,'materialKeys':v} for k,v in source['spineMaterials'].items()],
              'errors':errors}
    (RESOURCE / 'CultRenderSource.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
    print('materials',len(records),'shader bundles',len(bundles),'textures',len(textures),'errors',errors)
    print('runtime textures',[(v['name'],v['kind']) for v in textures.values() if v['kind'] != 'Texture2D'])
    if errors: raise RuntimeError('Source texture bindings are incomplete')

if __name__ == '__main__': main()
