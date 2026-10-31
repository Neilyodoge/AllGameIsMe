using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlackveilStudy
{
    [InitializeOnLoad]
    public static class ValidateRaidEnemyMotion
    {
        const string Folder="Logs/BlackveilEnemyMotion";
        const string Stage="Blackveil.EnemyMotionValidation";
        const string Demo="Assets/_BlackveilStudy/Scenes/黑纱掠袭demo.unity";
        [Serializable] class Report { public bool passed; public int assertions, clips, rigs; public string error, screenshot; public List<string> checks=new List<string>(); }
        static ValidateRaidEnemyMotion(){EditorApplication.update+=Update;}
        static void Require(Report r,bool ok,string name)
        { r.assertions++; if(!ok)throw new InvalidOperationException(name);r.checks.Add(name); }
        static RaidEnemy.Kind[] Kinds => new[]{RaidEnemy.Kind.SapMite,RaidEnemy.Kind.Servant,RaidEnemy.Kind.CursedBook};

        [MenuItem("黑纱掠袭/小怪/后台验证骨骼与动作")]
        public static void ValidateAssets()
        {
            var report=new Report(); var preview=EditorSceneManager.NewPreviewScene();
            var temporary=new List<UnityEngine.Object>();
            try
            {
                int column=0;
                foreach(var kind in Kinds)
                {
                    var profile=RaidEnemyMotionProfile.Load(kind);
                    Require(report,profile!=null && profile.visualPrefab!=null,kind+" 原版配置与 prefab");
                    var go=UnityEngine.Object.Instantiate(profile.visualPrefab);SceneManager.MoveGameObjectToScene(go,preview);
                    go.transform.position=new Vector3((column++-1)*7,0,0);
                    var rig=go.GetComponent<RaidEnemyRig>();rig.animator.enabled=false;
                    Require(report,rig.body.sharedMesh.boneWeights.Length==rig.body.sharedMesh.vertexCount,kind+" 全部顶点保留蒙皮权重");
                    Require(report,rig.body.bones.Length==rig.body.sharedMesh.bindposes.Length,kind+" 骨骼与绑定矩阵对应");
                    var clips=rig.animator.runtimeAnimatorController.animationClips.Distinct().ToArray();
                    // Controllers may omit unused source clips; also validate every exported clip.
                    var allClips=AssetDatabase.FindAssets("t:AnimationClip",new[]{"Assets/_BlackveilStudy/Art/EnemyMotion/Generated"})
                        .Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileName(p).StartsWith(kind+"_"))
                        .Select(AssetDatabase.LoadAssetAtPath<AnimationClip>).ToArray();
                    foreach(var clip in allClips)
                    {
                        foreach(var binding in AnimationUtility.GetCurveBindings(clip))
                            if(!string.IsNullOrEmpty(binding.path) && rig.animator.transform.Find(binding.path)==null)
                                throw new InvalidOperationException(clip.name+" 无法绑定骨骼 "+binding.path);
                        clip.SampleAnimation(rig.animator.gameObject,Mathf.Min(clip.length*0.47f,1));
                        var baked=new Mesh();rig.body.BakeMesh(baked);
                        bool finite=baked.vertexCount>0 && baked.vertices.All(v=>!float.IsNaN(v.x)&&!float.IsInfinity(v.x)&&v.sqrMagnitude<10000);
                        UnityEngine.Object.DestroyImmediate(baked);
                        Require(report,finite,kind+" / "+clip.name+" 骨骼采样有效");report.clips++;
                    }
                    var move=allClips.First(c=>c.name.Contains("Move")||c.name.Contains("Run"));
                    move.SampleAnimation(rig.animator.gameObject,0);var before=new Mesh();rig.body.BakeMesh(before);
                    move.SampleAnimation(rig.animator.gameObject,move.length*0.41f);var after=new Mesh();rig.body.BakeMesh(after);
                    float delta=before.vertices.Zip(after.vertices,(a,b)=>Vector3.Distance(a,b)).Max();
                    UnityEngine.Object.DestroyImmediate(before);UnityEngine.Object.DestroyImmediate(after);
                    Require(report,delta>0.03f,kind+" 行走动画实际改变蒙皮顶点");
                    allClips.First(c=>c.name.EndsWith("Idle")).SampleAnimation(rig.animator.gameObject,0.45f);
                    Require(report,rig.body.sharedMaterials.All(m=>m!=null && m.shader!=null && m.shader.isSupported),kind+" 无缺失材质与粉色 Shader");
                    report.rigs++;
                }
                var cameraGo=new GameObject("小怪动作审阅相机");SceneManager.MoveGameObjectToScene(cameraGo,preview);
                var camera=cameraGo.AddComponent<Camera>();camera.scene=preview;camera.backgroundColor=new Color(0.08f,0.1f,0.14f);camera.clearFlags=CameraClearFlags.SolidColor;
                camera.transform.position=new Vector3(0,9,23);camera.transform.LookAt(new Vector3(0,2,0));camera.fieldOfView=38;
                var lightGo=new GameObject("审阅光");SceneManager.MoveGameObjectToScene(lightGo,preview);
                var light=lightGo.AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.transform.rotation=Quaternion.Euler(35,160,0);
                var rt=new RenderTexture(1440,720,24);temporary.Add(rt);camera.targetTexture=rt;
                camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;
                var tex=new Texture2D(1440,720,TextureFormat.RGB24,false);temporary.Add(tex);tex.ReadPixels(new Rect(0,0,1440,720),0,0);tex.Apply();RenderTexture.active=old;
                Directory.CreateDirectory(Folder);report.screenshot=Folder+"/三种原版小怪.png";File.WriteAllBytes(report.screenshot,tex.EncodeToPNG());camera.targetTexture=null;
                var projectile=Resources.Load<GameObject>("BlackveilEnemies/诅咒魔书·旋转弹幕");
                Require(report,projectile!=null && projectile.GetComponentsInChildren<ParticleSystem>(true).Length==10,"魔书保留十组原版粒子");
                foreach(var ps in projectile.GetComponentsInChildren<ParticleSystem>(true))
                    if(ps.subEmitters.enabled)
                        for(int i=0;i<ps.subEmitters.subEmittersCount;i++)Require(report,ps.subEmitters.GetSubEmitterSystem(i)!=null,"魔书子发射器引用完整");
                report.passed=true;
            }
            catch(Exception e){report.error=e.ToString();throw;}
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
                foreach(var o in temporary)UnityEngine.Object.DestroyImmediate(o);
                Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/assets_validation.json",JsonUtility.ToJson(report,true));
            }
        }

        [MenuItem("黑纱掠袭/小怪/后台验证攻击与移动")]
        public static void RunPlayMode()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("请先停止运行并保存场景");
            SessionState.SetString(Stage+".scene",SceneManager.GetActiveScene().path);
            SessionState.SetString(Stage+".save",Environment.GetEnvironmentVariable("BLACKVEIL_STUDY_SAVE_DIR")??"");
            Environment.SetEnvironmentVariable("BLACKVEIL_STUDY_SAVE_DIR",Path.GetFullPath(Folder+"/TestSaves/"+Guid.NewGuid().ToString("N")));
            EditorSceneManager.OpenScene(Demo);SessionState.SetInt(Stage,1);EditorApplication.isPlaying=true;
        }

        static void Update()
        {
            int stage=SessionState.GetInt(Stage,0);
            if(stage==1 && EditorApplication.isPlaying)
            {
                var campaign=UnityEngine.Object.FindObjectOfType<RaidCampaign>();
                if(campaign==null||campaign.Profile==null)return;
                SessionState.SetInt(Stage,2);var report=new Report();
                try{TestCombat(report);report.passed=true;}
                catch(Exception e){report.error=e.ToString();Debug.LogException(e);}
                Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/combat_validation.json",JsonUtility.ToJson(report,true));
                EditorApplication.isPlaying=false;
            }
            else if(stage==2 && !EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetInt(Stage,0);
                string old=SessionState.GetString(Stage+".save","");Environment.SetEnvironmentVariable("BLACKVEIL_STUDY_SAVE_DIR",old==""?null:old);
                string scene=SessionState.GetString(Stage+".scene","");if(!string.IsNullOrEmpty(scene))EditorSceneManager.OpenScene(scene);
            }
        }

        static void TestCombat(Report report)
        {
            var root=new GameObject("后台小怪碰撞测试（结束即清理）");
            var origin=new Vector3(1000,40,1000);
            try
            {
                var floor=new GameObject("仅用于测试的碰撞地面");floor.transform.SetParent(root.transform);floor.transform.position=origin-Vector3.up*0.5f;
                floor.AddComponent<BoxCollider>().size=new Vector3(100,1,100);
                var run=root.AddComponent<RaidRunController>();run.enabled=false;
                var hero=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_BlackveilStudy/Prefabs/Characters/Champions/BlazePrototype.prefab"),root.transform);
                var player=hero.GetComponent<RaidPlayer>();player.enabled=false;player.SetReferences(run,hero.GetComponentInChildren<Renderer>());
                run.SetReferences(player,null,null);player.ResetForRun();run.SetCampaignPhase(RaidRunController.RunPhase.Combat);
                typeof(RaidPlayer).GetField("health",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(player,10000f);
                foreach(var kind in Kinds)
                {
                    player.TeleportToSceneSpawn(origin+Vector3.forward*6);Physics.SyncTransforms();
                    var enemy=RaidEnemy.Spawn(run,kind,origin);enemy.transform.SetParent(root.transform);var motion=enemy.SourceMotion;
                    Require(report,motion!=null,kind+" 战役 Spawn 自动使用原版动作");
                    void Step(int count)
                    {
                        for(int i=0;i<count;i++){Physics.SyncTransforms();motion.Advance(RaidEnemyMotion.Tick);motion.Rig.animator.Update(RaidEnemyMotion.Tick);}
                    }
                    for(int i=0;i<1200 && motion.AttackStarts==0;i++)Step(1);
                    Require(report,motion.AttackStarts==1,kind+" 生成、追击、朝向与施法范围可达");
                    Vector3 locked=enemy.transform.position;
                    run.SetCampaignPhase(RaidRunController.RunPhase.Lobby);Step(90);
                    Require(report,Vector3.Distance(locked,enemy.transform.position)<0.001f && motion.Rig.animator.speed==0,kind+" 非战斗阶段冻结动作与计时");
                    run.SetCampaignPhase(RaidRunController.RunPhase.Combat);
                    if(kind==RaidEnemy.Kind.SapMite)
                    {
                        player.TeleportToSceneSpawn(enemy.GroundPosition-enemy.transform.forward*5);Physics.SyncTransforms();float hp=player.Health;
                        for(int i=0;i<90 && motion.HitChecks==0;i++)Step(1);
                        Require(report,motion.HitChecks==1 && player.Health==hp,"树液螨锁定朝向后不能隔空命中身后的玩家");
                        Require(report,Vector3.Angle(enemy.transform.forward,Vector3.forward)<10,"树液螨 AimSpeed=0 保持原版攻击朝向");
                        player.TeleportToSceneSpawn(enemy.GroundPosition+Vector3.forward*2);
                        for(int i=0;i<900 && motion.AttackStarts<2;i++)Step(1);
                        Transform volume=motion.Rig.nodes[motion.Profile.tuning.hitNode];
                        player.TeleportToSceneSpawn(new Vector3(volume.position.x,origin.y,volume.position.z));
                        typeof(RaidPlayer).GetField("invulnerableUntil",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(player,0f);
                        hp=player.Health;
                        for(int i=0;i<90 && motion.HitChecks<2;i++)Step(1);
                        Require(report,player.Health<hp,"树液螨原版命中体实际扣除玩家生命");
                    }
                    if(kind==RaidEnemy.Kind.Servant)
                    {
                        for(int i=0;i<150 && motion.State!=RaidEnemyMotion.MotionState.Active;i++)Step(1);
                        Vector3 start=enemy.GroundPosition;Step(96);
                        Require(report,Vector3.Distance(start,enemy.GroundPosition)>0.5f,"副厨师旋转期间按原版速度追击");
                        Require(report,motion.HitChecks>=3,"副厨师按 0.5 秒间隔检测命中");
                        Transform volume=motion.Rig.nodes[motion.Profile.tuning.hitNode];
                        player.TeleportToSceneSpawn(new Vector3(volume.position.x,origin.y,volume.position.z));
                        typeof(RaidPlayer).GetField("invulnerableUntil",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(player,0f);
                        float hp=player.Health;Step(33);
                        Require(report,player.Health<hp,"副厨师旋转命中体实际扣除玩家生命");
                    }
                    if(kind==RaidEnemy.Kind.CursedBook)
                    {
                        for(int i=0;i<200 && motion.State!=RaidEnemyMotion.MotionState.Active;i++)Step(1);
                        var shots=UnityEngine.Object.FindObjectsOfType<RaidEnemyOrbit>();
                        Require(report,shots.Length==2,"诅咒魔书在前摇结束时生成两个旋转弹幕");
                        Vector3 center=enemy.GroundPosition+Vector3.up*motion.Profile.tuning.orbitHeight;
                        Require(report,shots.All(s=>Mathf.Abs(Vector3.Distance(center,s.transform.position)-3)<0.01f),"弹幕以施法位置为中心且初始半径为 3");
                        var endpoint=RaidEnemyOrbit.Evaluate(center,0,-75,3,1,6);
                        Require(report,Mathf.Abs(Vector3.Distance(center,endpoint)-9)<0.001f,"原版弹幕 6 秒后扩散至半径 9（远离世界原点仍正确）");
                        foreach(var shot in shots)UnityEngine.Object.DestroyImmediate(shot.gameObject);
                    }
                    int kills=run.Kills;enemy.TakeDamage(100000,Vector3.zero);enemy.TakeDamage(100000,Vector3.zero);
                    Require(report,run.Kills==kills+1 && !enemy.IsAlive && !enemy.GetComponent<CharacterController>().enabled,kind+" 死亡立即关闭碰撞且仅计一次击杀");
                    Require(report,motion.State==RaidEnemyMotion.MotionState.Dead && motion.Rig.animator.GetBool("Dead"),kind+" 死亡保留原版动画状态");
                    UnityEngine.Object.DestroyImmediate(enemy.gameObject);
                }
                var wall=new GameObject("仅用于测试的阻挡墙");wall.transform.SetParent(root.transform);wall.transform.position=origin+new Vector3(0,2,4);
                wall.AddComponent<BoxCollider>().size=new Vector3(30,4,1);
                player.TeleportToSceneSpawn(origin+Vector3.forward*12);
                var blocked=RaidEnemy.Spawn(run,RaidEnemy.Kind.SapMite,origin);blocked.transform.SetParent(root.transform);
                for(int i=0;i<384;i++){Physics.SyncTransforms();blocked.SourceMotion.Advance(RaidEnemyMotion.Tick);}
                Require(report,blocked.GroundPosition.z<origin.z+3.6f && blocked.SourceMotion.AttackStarts==0,"墙体同时阻挡追击与隔墙启动攻击");
                Vector3 rooted=blocked.GroundPosition;blocked.ApplyRoot(30);
                for(int i=0;i<64;i++)blocked.SourceMotion.Advance(RaidEnemyMotion.Tick);
                Vector3 moved=blocked.GroundPosition-rooted;moved.y=0;
                Require(report,moved.magnitude<0.001f,"定身停止主动位移");
            }
            finally
            {
                foreach(var shot in UnityEngine.Object.FindObjectsOfType<RaidEnemyOrbit>())UnityEngine.Object.DestroyImmediate(shot.gameObject);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
