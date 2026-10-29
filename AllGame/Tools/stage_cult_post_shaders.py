"""Put unchanged shipped Shader objects into local shader-only bundle containers."""
import hashlib
import json
from inspect_cult_render_source import ROOT, OUT, DATA, BUNDLES, UnityPy
from prepare_cult_render_bindings import SHADERS, RESOURCE

def main():
    manifest_path = RESOURCE/'CultRenderSource.json'
    manifest = json.loads(manifest_path.read_text(encoding='utf-8'))
    template = min((b for b in manifest['bundles'] if b.get('sourceName','').endswith('.bundle')
        and not b.get('containerAdapted')),key=lambda b:b['bytes'])
    entries = []
    for source_file, pid in [('resources.assets',1240),('globalgamemanagers.assets',4)]:
        original_env = UnityPy.load(str(DATA/source_file))
        original = next(o for o in original_env.objects if o.path_id==pid)
        assert original.type.name=='Shader'
        source_tree = original.read_typetree()
        assert not source_tree['m_Dependencies']
        shader_name = source_tree['m_ParsedForm']['m_Name']
        unique = 'cult-post-'+hashlib.sha256(shader_name.encode()).hexdigest()[:24]
        env = UnityPy.load(str(BUNDLES/template['sourceName']))
        shader = next(o for o in env.objects if o.type.name=='Shader')
        asset = next(o for o in env.objects if o.type.name=='AssetBundle')
        assert asset.assets_file is shader.assets_file
        # Native Shader layout is identical in these files from the same player.
        shader.set_raw_data(original.get_raw_data())
        tree = asset.read_typetree()
        ref = {'m_FileID':0,'m_PathID':shader.path_id}
        tree['m_Name'] = tree['m_AssetBundleName'] = unique
        tree['m_Dependencies'] = []
        tree['m_IsStreamedSceneAssetBundle'] = False
        tree['m_PreloadTable'] = [ref]
        tree['m_Container'] = [('shader',{ 'preloadIndex':0,'preloadSize':1,'asset':ref})]
        asset.save_typetree(tree)
        file = asset.assets_file
        file.objects = {asset.path_id:asset,shader.path_id:shader}
        old_name = next(k for k,v in env.file.files.items() if v is file)
        env.file.files = {unique:file}
        file.name = unique
        output = SHADERS/(unique+'.bundle')
        output.write_bytes(env.file.save(packer='lz4'))
        check = UnityPy.load(str(output))
        restored = next(o for o in check.objects if o.type.name=='Shader')
        assert restored.get_raw_data()==original.get_raw_data(),shader_name
        entries.append({'name':output.name,'internalName':unique,'sourceName':source_file,
            'sourcePathID':str(pid),'shaderName':shader_name,'bytes':output.stat().st_size,
            'sha256':hashlib.sha256(output.read_bytes()).hexdigest(),
            'shaderPayloadSHA256':hashlib.sha256(original.get_raw_data()).hexdigest()})
    manifest['bundles'] = [b for b in manifest['bundles'] if not b['name'].startswith('cult-post-')]+entries
    manifest_path.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    (OUT/'post_shader_restore.json').write_text(json.dumps(entries,indent=2),encoding='utf-8')
    print('Original post-process shader payloads verified:',[e['shaderName'] for e in entries])

if __name__=='__main__':main()
