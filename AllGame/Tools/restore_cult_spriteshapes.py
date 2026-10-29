"""Export original SpriteShape splines, profiles and renderer bindings."""
import json
from collections import defaultdict
from inspect_cult_render_source import OUT, ROOT, INDEX, obj, bundle, ref_key
from extract_cult_scenes import export_assets

def main():
    art_path=OUT/'scene_art_manifest.json'
    art=json.loads(art_path.read_text(encoding='utf-8'))
    material_path=OUT/'render_materials.json'
    mats=json.loads(material_path.read_text(encoding='utf-8'))
    profiles={}; refs={}; texture_refs={}; material_keys=set(); total=0
    for path in OUT.glob('*_hierarchy.json'):
        h=json.loads(path.read_text(encoding='utf-8'))
        nodes={n['gameObjectId']:n for n in h['nodes'] if n.get('normalActive')}
        env,_=bundle(h['bundle'])
        for reader in env.objects:
            if reader.type.name not in ['SpriteShapeRenderer','MonoBehaviour']:continue
            t=reader.read_typetree(); n=nodes.get(str(t.get('m_GameObject',{}).get('m_PathID')))
            if not n:continue
            if reader.type.name=='SpriteShapeRenderer':
                n['shapeRenderer']={'enabled':bool(t['m_Enabled']),
                    'materials':[ref_key(reader,p) for p in t['m_Materials']],
                    'sortingLayerId':t['m_SortingLayerID']&0xffffffff,'sortingOrder':t['m_SortingOrder'],
                    'shadowCastingMode':t['m_CastShadows'],'receiveShadows':bool(t['m_ReceiveShadows'])}
                material_keys.update(n['shapeRenderer']['materials'])
            elif 'm_SpriteShape' in t and 'm_Spline' in t:
                key=ref_key(reader,t['m_SpriteShape'])
                if not key:continue
                if key not in profiles:
                    pr=obj(key); pt=pr.read_typetree()
                    profile={'key':key,'name':pt['m_Name'],'fillTexture':ref_key(pr,pt['m_FillTexture']),
                        'fillOffset':pt['m_FillOffset'],'useSpriteBorders':bool(pt['m_UseSpriteBorders']),
                        'angles':[],'corners':[]}
                    for a in pt['m_Angles']:
                        profile['angles'].append({'start':a['m_Start'],'end':a['m_End'],'order':a['m_Order'],
                            'sprites':[ref_key(pr,p) for p in a['m_Sprites']]})
                    for a in pt['m_CornerSprites']:
                        profile['corners'].append({'cornerType':a['m_CornerType'],
                            'sprites':[ref_key(pr,p) for p in a['m_Sprites']]})
                    for a in profile['angles']+profile['corners']:
                        for sprite in a['sprites']:
                            if sprite and sprite not in art['assets']:refs[sprite]={'kind':'Sprite','source':[key]}
                    if profile['fillTexture']: texture_refs[profile['fillTexture']]=key
                    profiles[key]=profile
                payload={k:v for k,v in t.items() if k not in ['m_GameObject','m_Script','m_Name','m_SpriteShape','m_Creator','m_Modifiers']}
                for k in ['m_AdaptiveUV','m_StretchUV','m_WorldSpaceUV','m_UpdateCollider','m_EnableTangents','m_GeometryCached','m_UTess2D','m_Enabled']:
                    if k in payload:payload[k]=bool(payload[k])
                payload['m_Spline']['m_IsOpenEnded']=bool(payload['m_Spline']['m_IsOpenEnded'])
                n['shape']={'key':key,'sourceComponent':str(reader.path_id),'json':json.dumps(payload)}
                total+=1
        path.write_text(json.dumps(h,ensure_ascii=False,separators=(',',':')),encoding='utf-8')
    for key in material_keys:
        if not key or key in mats['materials']:continue
        r=obj(key); t=r.read_typetree(); sk=ref_key(r,t['m_Shader']); st=obj(sk).read_typetree()['m_ParsedForm']
        mats['shaders'][sk]=st
        mats['materials'][key]={'name':t['m_Name'],'count':1,'shader':sk,'shaderName':st['m_Name'],
            'source':t,'textures':[{'name':name,'key':ref_key(r,v['m_Texture']),'scale':v['m_Scale'],'offset':v['m_Offset']}
            for name,v in t['m_SavedProperties']['m_TexEnvs']]}
    for key in texture_refs:
        output=ROOT/'Assets/_CultOfTheLambStudy/Resources/CultShapeTextures'/ (key+'.png')
        output.parent.mkdir(exist_ok=True,parents=True)
        obj(key).read().image.save(output)
    exported,missing=export_assets(refs,INDEX)
    if missing:raise ValueError(missing)
    art['assets'].update(exported)
    art['assetList']=[{'key':k,**v} for k,v in art['assets'].items()]
    art_path.write_text(json.dumps(art,ensure_ascii=False,indent=2),encoding='utf-8')
    material_path.write_text(json.dumps(mats,ensure_ascii=False,indent=2),encoding='utf-8')
    (OUT/'spriteshape_profiles.json').write_text(json.dumps({'profiles':list(profiles.values())},ensure_ascii=False,indent=2),encoding='utf-8')
    print('SpriteShapes',total,'profiles',len(profiles),'new edge sprites',len(exported),'fill textures',len(texture_refs))

if __name__=='__main__':main()
