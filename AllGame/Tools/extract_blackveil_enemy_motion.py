"""Recover selected original rigs, native mesh streams and generic animation curves.

Requires UnityPy 1.25.4 + TypeTreeGeneratorAPI in Temp/PythonDeps. No game code is
executed. Streamed cubic polynomials become equivalent Unity Hermite keys;
unsupported bindings and unresolvable bone paths stop the export.
"""
from pathlib import Path
import argparse, hashlib, json, math, struct, sys, zlib

PROJECT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(PROJECT / 'Temp/PythonDeps'))
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
from original_typetree import create_generator, read_behaviour

SELECTED = [(8001, 'SapMite', '树液螨', 1160),
            (5639, 'Servant', '副厨师', 1141),
            (8915, 'CursedBook', '诅咒魔书', 1023)]
ROOT = 'Assets/_BlackveilStudy/Art/EnemyMotion'

def vec(v):
    return [float(getattr(v, k)) for k in ('x', 'y', 'z')]

def flat(rows):
    return [n for row in rows for n in row]

def controller_record(tree):
    tos=dict(tree['m_TOS']); raw=tree['m_Controller']; defaults=raw['m_DefaultValues']['data']
    params=[]
    for p in raw['m_Values']['data']['m_ValueArray']:
        group={1:'m_FloatValues',3:'m_IntValues',4:'m_BoolValues',9:'m_BoolValues'}[p['m_Type']]
        params.append({'name':tos[p['m_ID']],'type':p['m_Type'],'value':float(defaults[group][p['m_Index']])})
    layers=[]
    for li,layer in enumerate(raw['m_LayerArray']):
        ld=layer['data']; sm=raw['m_StateMachineArray'][ld['m_StateMachineIndex']]['data']
        def transition(t):
            t=t['data']; dest=t['m_DestinationState']; seen=set()
            while dest>=30000:
                if dest in seen: raise ValueError('Cyclic selector')
                seen.add(dest); sel=sm['m_SelectorStateConstantArray'][dest-30000]['data']['m_TransitionConstantArray']
                if len(sel)!=1 or sel[0]['data']['m_ConditionConstantArray']: raise ValueError('Conditional selector not supported')
                dest=sel[0]['data']['m_Destination']
            return {'destination':dest,'duration':t['m_TransitionDuration'],'offset':t['m_TransitionOffset'],
                'exitTime':t['m_ExitTime'],'hasExitTime':t['m_HasExitTime'],'fixedDuration':t['m_HasFixedDuration'],
                'interruption':t['m_InterruptionSource'],'ordered':t['m_OrderedInterruption'],'canSelf':t['m_CanTransitionToSelf'],
                'conditions':[{'mode':c['data']['m_ConditionMode'],'parameter':tos[c['data']['m_EventID']],
                 'threshold':c['data']['m_EventThreshold']} for c in t['m_ConditionConstantArray']]}
        states=[]
        for state in sm['m_StateConstantArray']:
            s=state['data']; motions=[]
            for bt in s['m_BlendTreeConstantArray']:
                for node in bt['data']['m_NodeArray']:
                    n=node['data']; clipid=n['m_ClipID']
                    motions.append({'clipId':tree['m_AnimationClips'][clipid]['m_PathID'] if clipid<len(tree['m_AnimationClips']) else 0,
                       'children':n['m_ChildIndices'],'parameter':tos.get(n['m_BlendEventID'],''),
                       'thresholds':n['m_Blend1dData']['data']['m_ChildThresholdArray']})
            states.append({'name':tos[s['m_NameID']],'speed':s['m_Speed'],'cycleOffset':s['m_CycleOffset'],
               'writeDefaults':s['m_WriteDefaultValues'],'motions':motions,
               'transitions':[transition(t) for t in s['m_TransitionConstantArray']]})
        layers.append({'name':tos[ld['m_Binding']],'weight':1 if li==0 else ld['m_DefaultWeight'],
            'blending':ld['(int&)m_LayerBlendingMode'],'defaultState':sm['m_DefaultState'],'states':states,
            'anyTransitions':[transition(t) for t in sm['m_AnyStateTransitionConstantArray']]})
    return {'parameters':params,'layers':layers}

def unpack_curves(tree, paths):
    muscle = tree['m_MuscleClip']; end = muscle['m_StopTime']
    packed = muscle['m_Clip']['data']; stream = packed['m_StreamedClip']
    raw = struct.pack('<%dI' % len(stream['data']), *stream['data'])
    channels = [[] for _ in range(stream['curveCount'])]; pos = 0
    while pos < len(raw):
        time, count = struct.unpack_from('<fI', raw, pos); pos += 8
        for _ in range(count):
            index, a, b, c, d = struct.unpack_from('<I4f', raw, pos); pos += 20
            channels[index].append((time, a, b, c, d))
    scalar = []; polynomial_error = 0.0
    for channel in channels:
        keys = []; previous = None
        for t, a, b, c, d in channel:
            if t > 1e20: break
            if t < -1e20:
                previous = (t,a,b,c,d); continue
            slope_in = c
            if previous and previous[0] >= 0:
                pt,pa,pb,pc,pd = previous; dt = t-pt
                expected = ((pa*dt+pb)*dt+pc)*dt+pd
                # Zero coefficients are Unity's stepped/constant segment encoding.
                if pa == pb == pc == 0:
                    slope_in = 0
                    if abs(pd-d) > 1e-6 and keys: keys[-1][3] = 1e30
                else:
                    polynomial_error = max(polynomial_error, abs(expected-d))
                    slope_in = (3*pa*dt+2*pb)*dt+pc
            keys.append([t,d,slope_in,c]); previous=(t,a,b,c,d)
        if not keys:
            if not previous: raise ValueError('Empty streamed channel')
            keys=[[0,previous[4],0,0],[max(end,0.001),previous[4],0,0]]
        scalar.append(keys)
    dense=packed['m_DenseClip']; n=dense['m_CurveCount']
    for i in range(n):
        keys=[]
        for f in range(dense['m_FrameCount']):
            t=dense['m_BeginTime']+f/dense['m_SampleRate']
            value=dense['m_SampleArray'][f*n+i]
            before=dense['m_SampleArray'][max(0,f-1)*n+i]
            after=dense['m_SampleArray'][min(dense['m_FrameCount']-1,f+1)*n+i]
            keys.append([t,value,(value-before)*dense['m_SampleRate'],(after-value)*dense['m_SampleRate']])
        scalar.append(keys)
    for value in packed['m_ConstantClip']['data']:
        scalar.append([[0,value,0,0],[max(end,0.001),value,0,0]])
    result=[]; cursor=0
    for binding in tree['m_ClipBindingConstant']['genericBindings']:
        attr=binding['attribute']; width=4 if attr==2 else 3
        if binding['typeID']!=4 or attr not in [1,2,3,4]:
            raise ValueError(f'Unsupported binding {binding}')
        path=paths.get(binding['path'])
        if path is None: raise ValueError(f'Unresolved bone hash {binding}')
        prop={1:'m_LocalPosition',2:'m_LocalRotation',3:'m_LocalScale',4:'localEulerAnglesRaw'}[attr]
        for axis in 'xyzw'[:width]:
            result.append({'path':path,'property':prop+'.'+axis,'keys':flat(scalar[cursor])})
            cursor+=1
    if cursor!=len(scalar): raise ValueError(f'Channel coverage {cursor}/{len(scalar)}')
    if polynomial_error>0.015: raise ValueError(f'Invalid cubic decode: {polynomial_error}')
    return result, polynomial_error

def extract(data, project):
    env=UnityPy.load(str(data/'sharedassets0.assets'))
    gen=create_generator(data,env.file.unity_version)
    objects=env.file.objects
    gos={o.path_id:o.read() for o in env.objects if o.type.name=='GameObject'}
    transforms={o.path_id:o.read() for o in env.objects if o.type.name=='Transform'}
    by_go={t.m_GameObject.path_id:t for t in transforms.values()}
    output=project/ROOT; output.mkdir(parents=True,exist_ok=True)
    evidence=[]; manifest=[]
    for rid,kind,label,mesh_id in SELECTED:
        records=[]; components=[]; skinned=[]; animator=None
        def walk(t,parent=-1,path=''):
            nonlocal animator
            g=t.m_GameObject.read(); i=len(records)
            records.append({'name':g.m_Name,'id':t.object_reader.path_id,'parent':parent,
                'position':vec(t.m_LocalPosition),'rotation':vec(t.m_LocalRotation)+[t.m_LocalRotation.w],
                'scale':vec(t.m_LocalScale),'active':bool(g.m_IsActive)})
            for c in g.m_Component:
                r=c.component.deref()
                if r.type.name=='Animator': animator=(i,r.read())
                if r.type.name=='SkinnedMeshRenderer' and r.read().m_Mesh.path_id==mesh_id: skinned.append((i,r.read()))
                if parent==-1 and r.type.name=='MonoBehaviour':
                    script=r.parse_monobehaviour_head().m_Script.read()
                    if script.m_ClassName=='NetworkObjectPrefabData': continue
                    cls,values=read_behaviour(r,gen)
                    components.append({'className':cls,'pathId':r.path_id,'values':values})
            for child in t.m_Children: walk(child.read(),i)
        walk(by_go[rid])
        if not animator or len(skinned)!=1: raise ValueError(f'{kind}: unexpected rig')
        ai,anim=animator; controller=anim.m_Controller.read()
        paths={0:''}
        for i,r in enumerate(records):
            chain=[]; j=i
            while j>=0 and j!=ai: chain.append(records[j]['name']); j=records[j]['parent']
            if j==ai:
                path='/'.join(reversed(chain)); paths[zlib.crc32(path.encode())]=path
        clips=[]; clip_ids=set(); max_error=0
        for ref in controller.m_AnimationClips:
            if not ref.path_id or ref.path_id in clip_ids: continue
            clip_ids.add(ref.path_id); tree=ref.deref().read_typetree()
            curves,error=unpack_curves(tree,paths); max_error=max(max_error,error)
            clip={'name':tree['m_Name'],'sourceId':ref.path_id,'length':tree['m_MuscleClip']['m_StopTime'],
                  'frameRate':tree['m_SampleRate'],'loop':tree['m_MuscleClip']['m_LoopTime'],'curves':curves}
            clipfile=f'{ROOT}/{kind}_{ref.path_id}.json'; (project/clipfile).write_text(json.dumps(clip,separators=(',',':')),encoding='utf-8')
            clips.append({'name':clip['name'],'path':clipfile,'sourceId':ref.path_id})
        i,skin=skinned[0]; mesh=skin.m_Mesh.read(); handler=MeshHandler(mesh); handler.process()
        indices={r['id']:i for i,r in enumerate(records)}
        matrices=[]
        for matrix in mesh.m_BindPose:
            matrices.extend(float(getattr(matrix,f'e{row}{col}')) for row in range(4) for col in range(4))
        mesh_data={'name':mesh.m_Name,'vertices':flat(handler.m_Vertices),'normals':flat([v[:3] for v in handler.m_Normals]),
            'uv':flat(handler.m_UV0),'tangents':flat(handler.m_Tangents or []),'bindposes':matrices,
            'boneIndices':flat([list(v)+[0]*(4-len(v)) for v in handler.m_BoneIndices]),
            'boneWeights':flat([list(v)+[0]*(4-len(v)) for v in handler.m_BoneWeights]),
            'submeshes':[{'triangles':flat(triangles)} for triangles in handler.get_triangles() ]}
        meshfile=f'{ROOT}/{kind}_mesh.json'; (project/meshfile).write_text(json.dumps(mesh_data,separators=(',',':')),encoding='utf-8')
        materials=[]
        for matref in skin.m_Materials:
            mat=matref.read(); props=mat.m_SavedProperties; texs=dict(props.m_TexEnvs); colors=dict(props.m_Colors)
            textures={}
            for role,keys in [('base',['_B','_BaseMap','_MainTex']),('normal',['_N','_BumpMap']),('mask',['_RMA','_M'])]:
                for key in keys:
                    entry=texs.get(key)
                    if entry and entry.m_Texture.path_id:
                        tex=entry.m_Texture.read(); path=f'{ROOT}/{tex.m_Name}_{entry.m_Texture.path_id}.png'
                        tex.image.save(project/path); textures[role]=path; break
            color=colors.get('_Color') or colors.get('_BaseColor')
            materials.append({'name':mat.m_Name,'sourceId':matref.path_id,**textures,
                 'color':[color.r,color.g,color.b,color.a] if color else [1,1,1,1]})
        cap=next(c.component.read() for c in gos[rid].m_Component if c.component.deref().type.name=='CapsuleCollider')
        record={'kind':kind,'displayName':label,'sourceId':rid,'nodes':records,'animatorNode':ai,'meshNode':i,
            'bones':[indices[p.path_id] for p in skin.m_Bones],'rootBone':indices[skin.m_RootBone.path_id],
            'meshPath':meshfile,'materials':materials,'clips':clips,
            'capsuleRadius':cap.m_Radius,'capsuleHeight':cap.m_Height,'capsuleCenter':vec(cap.m_Center)}
        values={c['className']:c['values'] for c in components}
        npc=next(v for k,v in values.items() if k.startswith('RR.Game.Enemies.NetworkEnemy'))
        ability_ref=npc['EnemyActions'][0]['m_PathID']; ability=next(c for c in components if c['pathId']==ability_ref)
        a=ability['values']; active_type=ability['className']
        hit_node=-1; hit_box=False
        if active_type=='EnemyAbilityMeleeAttack':
            collider=objects[a['AttackPhases'][0]['damageCol']['m_PathID']].read()
            hit_node=indices[by_go[collider.m_GameObject.path_id].object_reader.path_id]
            hit_box=collider.object_reader.type.name=='BoxCollider'
        elif active_type=='EnemyAbilitySpinAttack': hit_node=indices[by_go[a['Collider']['m_PathID']].object_reader.path_id]
        record['controller']=controller_record(controller.object_reader.read_typetree())
        record['tuning']={'speed':values['RR.Game.Stats.Movement']['Speed'],'health':values['RR.Game.Stats.Health']['BaseHP'],
           'moveTurn':npc['_turnSpeedMove'],'prepareTurn':npc['_turnSpeedPrepare'],'idleTime':npc['_idleTime'],
           'preSpawnTime':npc['PreSpawnTime'],'spawnTime':npc['SpawnAnimLength'],'deathTime':npc['_deathSequenceDuration'],
           'repositionDistance':npc['_repositionDistance'],'animDampTime':npc['MovementAnimDampTime'],
           'damage':a['BaseDamage'],'cooldown':a['CoolDownTime'],'startCooldown':bool(a['StartInCoolDownState']),
           'range':a['AbilityActivateRange'],'angle':a['AbilityActivateAngle'],'hitNode':hit_node,'hitBox':hit_box,
           'aimSpeed':a.get('AimSpeed',0),'windup':a.get('windUpTime',a.get('WindUpTime',0)),
           'activeTime':a.get('spinTime',a.get('AttackTime',0)),
           'recovery':a.get('followThrough',a.get('followThroughTime',a.get('FollowThrough',0))),
           'damageInterval':a.get('damageInterval',0),'spinSpeedMultiplier':a.get('MoveSpeedMultiplier',1),
           'homingDegrees':a.get('HomingDegrees',0),'stopDistance':a.get('StopDistance',0),'resumeDistance':a.get('ResumeMoveDistance',0),
           'projectileCount':a.get('NumberOfProjectiles',0),'orbitRadius':a.get('RadiusStart',0),'orbitHeight':a.get('ProjectileHeight',0),
           'orbitDegrees':a.get('RotationSpeed',0),'orbitOrientation':a.get('StartOrientation',0),
           'strikes':[{'windup':s['WindUp'],'attackTime':s['attackTime'],'lungeDistance':s['LungeDistance'] if s['canLunge'] else 0,
              'lungeDuration':s['LungeDuration'],'angle':s['dealDamageAngle'],'damageMultiplier':s['BaseDamageModifier']} for s in a.get('AttackPhases',[])]}
        if 'Caster' in a:
            _,caster=read_behaviour(objects[a['Caster']['m_PathID']],gen)
            _,bullet=read_behaviour(objects[caster['_bulletPrefab']['m_PathID']],gen)
            evidence.append({'kind':kind+'_projectile','caster':caster,'bullet':bullet})
            record['tuning']['orbitSpeed']=bullet['_speed']
            record['tuning']['projectileRadius']=bullet['_projectileRadius']
        # Keep the exact controller and ability fields as evidence, separately from the import DTO.
        controller_tree=controller.object_reader.read_typetree()
        evidence.append({'kind':kind,'sourceId':rid,'components':components,'controller':controller_tree,
                         'decodedClipCount':len(clips),'maxCubicContinuityError':max_error})
        manifest.append(record)
        print(kind, len(records),'transforms',len(mesh_data['vertices'])//3,'vertices',len(clips),'clips', 'error',max_error,flush=True)
    doc=project/'Assets/_BlackveilStudy/Documentation/enemy_motion_source.json'
    source={'sourceFile':str(data/'sharedassets0.assets'),'sha256':hashlib.sha256((data/'sharedassets0.assets').read_bytes()).hexdigest(),
            'assemblySha256':hashlib.sha256((data/'Managed/Assembly-CSharp.dll').read_bytes()).hexdigest(),
            'method':'Strict serialized decoding; original mesh/bone streams; streamed cubic animation curves', 'enemies':evidence}
    doc.write_text(json.dumps(source,ensure_ascii=False,indent=2),encoding='utf-8')
    (output/'manifest.json').write_text(json.dumps({'enemies':manifest},ensure_ascii=False,indent=2),encoding='utf-8')

if __name__=='__main__':
    parser=argparse.ArgumentParser(); parser.add_argument('--data',type=Path,required=True); parser.add_argument('--project',type=Path,default=PROJECT)
    args=parser.parse_args(); extract(args.data,args.project)
