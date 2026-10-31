"""Restore original CursedBook projectile particle/trail modules and source textures.

Version fields are required for EditorJsonUtility's native particle importer.
The small schema map comes from Unity 2022.3.62f3c1 Editor serialization.
Custom VFX shader graph math is retained as evidence, not claimed as ported.
"""
from extract_blackveil_enemy_motion import *

def run(data,project):
    env=UnityPy.load(str(data/'sharedassets0.assets'))
    versions=json.loads((PROJECT/'Tools/blackveil_particle_schema_versions.json').read_text())
    records=[]; components=[]; out=project/ROOT; out.mkdir(parents=True,exist_ok=True)
    unresolved=[]
    def convert(d,path):
        if isinstance(d,dict):
            if 'm_FileID' in d:
                if d['m_PathID'] and not any(k in path for k in ['m_GameObject','m_Materials']): unresolved.append({'path':path,'reference':d})
                return {'fileID':0}
            r={k:convert(v,path+'.'+k) for k,v in d.items()}
            ver=versions.get(path)
            if ver is None:
                if 'time' in d and 'inSlope' in d: ver='3'
                elif 'm_Curve' in d or 'minMaxState' in d or 'key0' in d: ver='2'
            if ver: r['serializedVersion']=ver
            return r
        if isinstance(d,list): return [convert(v,path+'.*') for v in d]
        return d
    def walk(t,parent=-1):
        go=t.m_GameObject.read(); i=len(records)
        records.append({'name':go.m_Name,'parent':parent,'position':vec(t.m_LocalPosition),
            'rotation':vec(t.m_LocalRotation)+[t.m_LocalRotation.w],'scale':vec(t.m_LocalScale),'active':bool(go.m_IsActive)})
        for c in go.m_Component:
            r=c.component.deref(); typ=r.type.name
            if typ not in ['ParticleSystem','ParticleSystemRenderer','TrailRenderer']: continue
            raw=r.read_typetree(); converted=convert(raw,typ)
            path=f'{ROOT}/projectile_{r.path_id}.json'
            (project/path).write_text(json.dumps({typ:converted},separators=(',',':')),encoding='utf-8')
            mats=[]
            if typ!='ParticleSystem':
                for ref in r.read().m_Materials:
                    if not ref.path_id: continue
                    mat=ref.read(); texs=dict(mat.m_SavedProperties.m_TexEnvs); colors=dict(mat.m_SavedProperties.m_Colors)
                    entry=texs.get('_MainTex'); tex_path=''
                    if entry and entry.m_Texture.path_id:
                        tex=entry.m_Texture.read(); tex_path=f'{ROOT}/{tex.m_Name}_{entry.m_Texture.path_id}.png'; tex.image.save(project/tex_path)
                    color=colors.get('_BaseColor') or colors.get('_Color')
                    mats.append({'name':mat.m_Name,'sourceId':ref.path_id,'base':tex_path,
                        'color':[color.r,color.g,color.b,color.a] if color else [1,1,1,1]})
                    (out/f'projectile_material_{ref.path_id}_source.json').write_text(json.dumps(ref.deref().read_typetree(),indent=2),encoding='utf-8')
            components.append({'node':i,'type':typ,'path':path,'materials':mats,'sourceId':r.path_id,
                'builtinMeshId':raw.get('m_Mesh',{}).get('m_PathID',0),
                'subEmitterIds':[s['emitter']['m_PathID'] for s in raw.get('SubModule',{}).get('subEmitters',[])]})
        for ch in t.m_Children: walk(ch.read(),i)
    walk(env.file.objects[18340].read())
    (out/'projectile_manifest.json').write_text(json.dumps({'nodes':records,'components':components,'unresolvedReferences':unresolved},indent=2),encoding='utf-8')
    print(len(records),'nodes',len(components),'particle/trail components; deferred references',unresolved)

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--data',type=Path,required=True);args=parser.parse_args();run(args.data,PROJECT)
