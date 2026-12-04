using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace DuckovStudy
{
    public static partial class BuildDuckovCombat
    {
        private const string ScenePath=Root+"/Scenes/逃离鸭科夫·教学关卡.unity";
        private static readonly Dictionary<string,DuckovWeaponDefinition> weapons=new Dictionary<string,DuckovWeaponDefinition>();

        [MenuItem("鸭科夫/恢复角色、战斗与专用渲染")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("请先退出运行模式");
            source=Read(Root+"/Art/CombatSource/manifest.json");
            Directory.CreateDirectory(Generated);Directory.CreateDirectory(Generated+"/Prefabs");Directory.CreateDirectory(Generated+"/Animations");AssetDatabase.Refresh();
            ImportMeshes();ImportMaterials();ImportClips();ImportPrefabs();ImportWeapons();
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path!=ScenePath)scene=EditorSceneManager.OpenScene(ScenePath);
            if(scene.isDirty)EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Temp/DuckovWork/Backups");
            string backup="Temp/DuckovWork/Backups/教学关卡_补充战斗前.unity";if(!File.Exists(backup))File.Copy(ScenePath,backup);
            var old=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="鸭科夫·角色与战斗");if(old)Object.DestroyImmediate(old);
            var root=new GameObject("鸭科夫·角色与战斗");var world=root.AddComponent<DuckovCombatWorld>();
            world.interfaceFont=AssetDatabase.LoadAssetAtPath<Font>(Root+"/Art/CombatSource/ResourceHanRoundedCN-Medium.ttf");
            var map=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<OriginalSceneDescriptor>(true)).First(d=>d.BuildIndex==23);
            var all=map.GetComponentsInChildren<Transform>(true);var start=all.First(t=>t.name=="StartPoint_1");
            world.viewCamera=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).First(c=>c.CompareTag("MainCamera"));
            world.sceneVolume=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Volume>(true)).First(v=>v.isGlobal);
            world.player=CreateActor("Player","玩家·鸭鸭",true,root.transform,start.position,world,null);
            var enemies=new List<DuckovActor>();
            foreach(var s in source["sceneData"].Where(t=>(string)t["type"]=="RandomCharacterSpawner"))
            {
                string name=(string)s["name"];var marker=all.First(t=>t.name==name);
                var points=source["sceneData"].First(t=>(string)t["type"]=="SpawnPoints"&&(string)t["name"]==name)["data"]["points"];
                int count=I(s["data"]["spawnCountRange"]["x"]);int preset=Ref(s["data"]["randomPresetInfos"][0]["randomPreset"]);
                var data=source["tutorialPresets"].First(t=>I(t["id"])==preset)["data"];
                for(int i=0;i<count;i++)
                {
                    Vector3 pos=marker.TransformPoint(V(points[i%points.Count()]));
                    var actor=CreateActor(preset==76520?"PrisonBoss":"Prison",preset==76520?"武装守卫":preset==76521?"近战守卫":"持枪守卫",false,root.transform,pos,world,data);
                    actor.meleeOnly=preset==76521;actor.weapons=new[]{weapons[preset==76520?"Item_252":"Item_254"]};
                    if(actor.meleeOnly)actor.meleeGraphic=prefabs["Item_772"];
                    AddEquipment(actor,preset==76520?"Item_742":"Item_741","helmatSocket");AddEquipment(actor,"Item_740","armorSocket");
                    actor.meleeDamage=21;actor.meleeRange=1.55f;actor.meleeCooldown=.5f;
                    enemies.Add(actor);
                }
            }
            world.enemies=enemies.ToArray();world.doors=BuildDoors(map);
            BuildOriginalLights(map,root);
            var layers=source["layers"];
            world.projectileLayers=I(layers["damageReceiverLayerMask"]["m_Bits"])|I(layers["wallLayerMask"]["m_Bits"])|I(layers["groundLayerMask"]["m_Bits"])|I(layers["blockBulletLayers"]["m_Bits"]);
            world.sightLayers=I(layers["wallLayerMask"]["m_Bits"])|I(layers["groundLayerMask"]["m_Bits"]);
            UpgradeSceneMaterials();
            BakeNavigation(world,map.transform);
            Physics.SyncTransforms();
            foreach(var actor in new[]{world.player}.Concat(world.enemies))
            {
                if(NavMesh.SamplePosition(actor.transform.position,out NavMeshHit hit,3,NavMesh.AllAreas))actor.transform.position=hit.position+Vector3.up*.04f;
            }
            // The original shot follows the player; the source lens and arm are unchanged.
            world.viewCamera.fieldOfView=20;world.viewCamera.allowHDR=true;world.viewCamera.allowMSAA=false;
            world.viewCamera.transform.rotation=Quaternion.Euler(80,-30,0);
            world.viewCamera.transform.position=world.player.transform.position+Vector3.up*.5f-world.viewCamera.transform.forward*53;
            var cameraData=world.viewCamera.GetUniversalAdditionalCameraData();cameraData.renderPostProcessing=true;cameraData.requiresDepthTexture=true;cameraData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if(world.sceneVolume.sharedProfile.TryGet(out DepthOfField depth)){depth.focusDistance.Override(52.8f);EditorUtility.SetDirty(depth);}
            if(world.sceneVolume.sharedProfile.TryGet(out MotionBlur blur)){blur.intensity.Override(0);EditorUtility.SetDirty(blur);}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            File.WriteAllText(Root+"/Documentation/combat_build_report.json",new JObject { ["scene"]=ScenePath,["actors"]=world.enemies.Length+1,["meshes"]=meshes.Count,["clips"]=clips.Count,["materials"]=materials.Count,["doors"]=world.doors.Length,["navigationTriangles"]=NavMesh.CalculateTriangulation().indices.Length/3,["source"]= "Duckov 2.3.30 / resources.assets / level23",["status"]="已导入，等待运行验证" }.ToString());
            Debug.Log("鸭科夫角色、原版动作与教学关卡战斗已保存。");
        }

        private static void ImportPrefabs()
        {
            prefabs.Clear();
            foreach(var rig in source["rigs"].Where(r=>r["face"]==null))
            {
                var go=Construct(rig,out _,out _);string kind=(string)rig["kind"];
                prefabs[kind]=PrefabUtility.SaveAsPrefabAsset(go,Generated+"/Prefabs/"+kind+".prefab");Object.DestroyImmediate(go);
            }
            foreach(var rig in source["rigs"].Where(r=>r["face"]!=null))
            {
                var go=Construct(rig,out var nodes,out var renderers);string kind=(string)rig["kind"];
                AddFace(go,rig,nodes,renderers);
                var animatorNode=rig["nodes"][I(rig["animatorNode"])];var animatorRoot=nodes[I(animatorNode["id"])];
                BuildController(animatorRoot);var animator=animatorRoot.gameObject.AddComponent<Animator>();animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var avatar=AvatarBuilder.BuildGenericAvatar(animatorRoot.gameObject,"");avatar.name=kind+"_原版骨架";animator.avatar=Save(avatar,Generated+"/Animations/"+kind+"_Avatar.asset");
                foreach(var ps in go.GetComponentsInChildren<ParticleSystem>(true)) {ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.playOnAwake=false;}
                clips[4925].SampleAnimation(animatorRoot.gameObject,0);
                prefabs[kind]=PrefabUtility.SaveAsPrefabAsset(go,Generated+"/Prefabs/"+kind+".prefab");Object.DestroyImmediate(go);
            }
        }

        private static void ImportWeapons()
        {
            weapons.Clear();
            foreach(var original in source["weapons"])
                Weapon((string)original["kind"],I(original["id"]),(JArray)original["stats"],(string)original["kind"],(string)original["kind"]=="AK47"?"AK-47":"格里克手枪",original["settings"]);
            foreach(var original in source["equipment"].Where(e=>I(e["typeId"])==252||I(e["typeId"])==254))
            {
                var stats=original["components"].First(c=>(string)c["type"]=="StatCollection")["data"]["list"];
                var settings=original["components"].First(c=>(string)c["type"]=="ItemSetting_Gun")["data"];
                string kind="Item_"+I(original["typeId"]);Weapon(kind,I(original["sourceId"]),(JArray)stats,kind,kind=="Item_252"?"AK-74":"格里克手枪",settings);
            }
        }

        private static void Weapon(string kind,int id,JArray stats,string graphic,string label,JToken settings)
        {
            float Stat(string k,float fallback=0)=>F(stats.FirstOrDefault(v=>(string)v["key"]==k)?["baseValue"],fallback);
            var w=ScriptableObject.CreateInstance<DuckovWeaponDefinition>();w.displayName=label;w.sourcePathId=id;w.graphic=prefabs[graphic];w.projectileGraphic=prefabs["Bullet"];w.muzzleEffect=prefabs[kind=="Pistol"||kind=="Item_254"?"Muzzle_Pistol":"Muzzle_AK47"];
            w.damage=Stat("Damage");w.capacity=(int)Stat("Capacity");w.shotsPerSecond=Stat("ShootSpeed");w.reloadTime=Stat("ReloadTime");w.bulletSpeed=Stat("BulletSpeed");w.range=Stat("BulletDistance");w.moveMultiplier=Stat("MoveSpeedMultiplier",1);w.adsMoveMultiplier=Stat("AdsWalkSpeedMultiplier",.5f);
            w.scatter=Stat("DefaultScatter");w.maxScatter=Stat("MaxScatter");w.scatterGrow=Stat("ScatterGrow");w.scatterRecover=Stat("ScatterRecover");w.scatterFactor=Stat("ScatterFactor");w.adsScatter=Stat("DefaultScatterADS");w.adsMaxScatter=Stat("MaxScatterADS");w.adsScatterFactor=Stat("ScatterFactorADS");w.automatic=kind=="AK47"||kind=="Item_252";weapons[kind]=Save(w,Generated+"/Weapons/"+kind+".asset");
        }

        private static DuckovActor CreateActor(string kind,string name,bool isPlayer,Transform parent,Vector3 position,DuckovCombatWorld world,JToken preset)
        {
            var go=new GameObject(name);go.layer=3;go.transform.SetParent(parent);go.transform.position=position;
            var movement=source["movement"];
            var cc=go.AddComponent<CharacterController>();cc.radius=F(movement["_radius"]);cc.height=F(movement["_height"]);cc.center=new Vector3(0,cc.height*.5f,0);cc.stepOffset=F(movement["_stepOffset"]);cc.skinWidth=.03f;cc.minMoveDistance=0;
            // Preserve ECM2's collision mask locally; other games keep their project physics settings.
            cc.excludeLayers=~I(movement["_collisionLayers"]["m_Bits"]);
            var actor=go.AddComponent<DuckovActor>();actor.player=isPlayer;actor.displayName=name;actor.world=world;
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[kind],go.transform);visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;actor.visual=visual.transform;actor.animator=visual.GetComponentInChildren<Animator>();
            actor.bodyRenderers=visual.GetComponentsInChildren<Renderer>(true);actor.weapons=isPlayer?new[]{weapons["AK47"],weapons["Pistol"]}:new[]{weapons["Pistol"]};
            actor.weaponSocket=visual.GetComponentsInChildren<Transform>(true).First(t=>t.name=="RightHandSocket");actor.hitEffect=prefabs["Hit"];actor.deathEffect=prefabs["Death"];
            actor.dashCurve=ReadCurve(source["dash"]["speedCurve"]);
            if(preset!=null)
            {
                actor.maxHealth=F(preset["health"]);actor.damageMultiplier=F(preset["damageMultiplier"],1);actor.walkSpeed*=F(preset["moveSpeedFactor"],1);actor.runSpeed*=F(preset["moveSpeedFactor"],1);actor.sightDistance=F(preset["sightDistance"]);actor.sightAngle=F(preset["sightAngle"]);actor.reactionTime=F(preset["reactionTime"]);actor.shootDelay=F(preset["shootDelay"]);actor.burstTime=new Vector2(F(preset["shootTimeRange"]["x"]),F(preset["shootTimeRange"]["y"]));actor.burstPause=new Vector2(F(preset["shootTimeSpaceRange"]["x"]),F(preset["shootTimeSpaceRange"]["y"]));actor.forgetTime=F(preset["forgetTime"]);
            }
            return actor;
        }

        private static AnimationCurve ReadCurve(JToken data)
        {
            return new AnimationCurve(data["m_Curve"].Select(k=>new Keyframe(F(k["time"]),F(k["value"]),F(k["inSlope"]),F(k["outSlope"]))).ToArray());
        }

        private static void AddEquipment(DuckovActor actor,string kind,string socket)
        {
            string target=socket=="armorSocket"?"ArmorSocket":"HelmatSocket";var point=actor.visual.GetComponentsInChildren<Transform>(true).First(t=>t.name==target);
            var equipment=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[kind],point);equipment.transform.localPosition=Vector3.zero;equipment.transform.localRotation=Quaternion.identity;
        }

        private static DuckovDoor[] BuildDoors(OriginalSceneDescriptor map)
        {
            var result=new List<DuckovDoor>();var original=Read(Root+"/OriginalScenes/Manifests/level23.json");var records=original["nodes"].ToDictionary(n=>I(n["id"]));var refs=Read(Root+"/Art/CombatSource/scene_refs.json");
            Transform FromId(int id)
            {
                if(!records.ContainsKey(id))return null;var chain=new List<string>();int cursor=id;
                while(records.TryGetValue(cursor,out var n)) {chain.Add((string)n["name"]);cursor=I(n["parent"],-1);}
                chain.Reverse();return map.transform.Find(string.Join("/",chain));
            }
            // CutScene.Awake adds OnTriggerEnterEvent, whose Init sets isTrigger.
            // These four colliders are solid in the serialized scene, but not in play.
            foreach(var record in source["sceneData"])
            {
                string type=(string)record["type"];var d=record["data"];Transform node=null;
                if(type=="CutScene" && I(d["playTiming"])==2)node=FromId(I(refs[Ref(d["trigger"]).ToString()]));
                else if(type=="OnTriggerEnterEvent"||type=="SetAsTriggerOnAwake")node=FromId(Ref(d["m_GameObject"]));
                if(node && node.TryGetComponent<Collider>(out var trigger))trigger.isTrigger=true;
            }
            foreach(var door in source["sceneData"].Where(t=>(string)t["type"]=="Door"))
            {
                var d=door["data"];var root=FromId(Ref(d["m_GameObject"]));if(!root)continue;
                int partId=Ref(d["doorParts"][0]);var leaf=FromId(I(refs[partId.ToString()]));if(!leaf)continue;
                var component=root.GetComponent<DuckovDoor>()??root.gameObject.AddComponent<DuckovDoor>();component.leaf=leaf;
                Quaternion closed=Q(d["closeTransforms"][0]["localRotation"]["value"]),open=Q(d["openTransforms"][0]["localRotation"]["value"]);component.openEuler=(Quaternion.Inverse(closed)*open).eulerAngles;result.Add(component);
            }
            return result.ToArray();
        }

        private static void BuildOriginalLights(OriginalSceneDescriptor map,GameObject combatRoot)
        {
            var original=Read(Root+"/OriginalScenes/Manifests/level23.json");var records=original["nodes"].ToDictionary(n=>I(n["id"]));var refs=Read(Root+"/Art/CombatSource/scene_refs.json");
            var values=new List<DuckovOriginalLights.SourceLight>();
            foreach(var record in source["sceneData"].Where(t=>(string)t["type"]=="SodaPointLight"))
            {
                var d=record["data"];int cursor=I(refs[Ref(d["lightRenderer"]).ToString()]);var chain=new List<string>();
                while(records.TryGetValue(cursor,out var n)){chain.Add((string)n["name"]);cursor=I(n["parent"],-1);}
                chain.Reverse();var node=map.transform.Find(string.Join("/",chain));
                if(!node)throw new InvalidOperationException("原版光体引用缺失："+record["id"]);
                values.Add(new DuckovOriginalLights.SourceLight {sourcePathId=I(record["id"]),volume=node,color=C(d["lightColor"]),hardness=F(d["hardness"]),fallOff=F(d["fallOff"]),environmentTint=I(d["enviromentTint"])!=0});
            }
            var lighting=combatRoot.AddComponent<DuckovOriginalLights>();lighting.lights=values.ToArray();
            if(source["sodaEnvironmentTint"]!=null)lighting.environmentTint=C(source["sodaEnvironmentTint"]);
            lighting.Refresh();
        }

        private static void BakeNavigation(DuckovCombatWorld world,Transform map)
        {
            var sources=new List<NavMeshBuildSource>();NavMeshBuilder.CollectSources(map,I(source["movement"]["_collisionLayers"]["m_Bits"]),NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
            sources.RemoveAll(s=>s.component is Collider c && (c.isTrigger||!c.enabled));
            // Doors move at runtime. Their leaves must not permanently split the baked path.
            sources.RemoveAll(s=>s.component && world.doors.Any(d=>s.component.transform.IsChildOf(d.leaf)));
            var settings=NavMesh.GetSettingsByID(0);settings.agentRadius=.3f;settings.agentHeight=1;settings.agentClimb=.25f;settings.agentSlope=45;settings.overrideVoxelSize=true;settings.voxelSize=.1f;
            var bounds=new Bounds(new Vector3(465,0,125),new Vector3(175,25,130));
            var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);if(!data)throw new InvalidOperationException("鸭科夫导航生成失败");
            world.navigation=Save(data,Generated+"/教学仓库导航.asset");
            NavMesh.RemoveAllNavMeshData();NavMesh.AddNavMeshData(world.navigation);
        }

        private static void UpgradeSceneMaterials()
        {
            var catalog=Read(Root+"/OriginalScenes/Manifests/catalog.json");
            foreach(var record in catalog["materials"])
            {
                if((string)record["shaderName"]!="SodaCraft/SodaLit")continue;
                var material=AssetDatabase.LoadAssetAtPath<Material>((string)record["path"]);if(!material)continue;
                material.shader=Shader.Find("DuckovStudy/SodaSurface");
                foreach(var p in record["floatProperties"])if(material.HasProperty((string)p["property"]))material.SetFloat((string)p["property"],F(p["value"]));
                foreach(var p in record["colorProperties"])if(material.HasProperty((string)p["property"]))material.SetColor((string)p["property"],C(p["value"]));
                if(material.GetTexture("_BumpMap"))material.EnableKeyword("_NORMALMAP");
                foreach(var binding in record["textureBindings"])
                {
                    string property=(string)binding["property"];string dest=property=="_MetallicSmoothness"?"_MetallicGlossMap":property=="_AOMap"?"_OcclusionMap":null;if(dest==null)continue;
                    string path=Root+"/Art/OriginalScenes/Textures/"+(string)binding["source"]+"/"+(string)binding["pathId"]+".png";
                    if(File.Exists(path)) {material.SetTexture(dest,Texture(path,false,true));material.EnableKeyword(dest=="_MetallicGlossMap"?"_METALLICSPECGLOSSMAP":"_OCCLUSIONMAP");}
                }
                EditorUtility.SetDirty(material);
            }
        }
    }
}
