using System;
using System.IO;
using System.Linq;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlackveilStudy
{
    [InitializeOnLoad]
    public static class BuildRaidEnemyShowcase
    {
        public const string ScenePath="Assets/_BlackveilStudy/Scenes/黑纱掠袭·小怪展示.unity";
        const string Generated="Assets/_BlackveilStudy/Art/EnemyMotion/Generated/";
        static BuildRaidEnemyShowcase()
        {
            EditorSceneManager.sceneOpened+=(scene,mode)=>ApplyLighting(scene);
            EditorApplication.delayCall+=()=>ApplyLighting(SceneManager.GetActiveScene());
        }

        static void ApplyLighting(Scene scene)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!=ScenePath)return;
            var lighting=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<OriginalSceneLighting>()).FirstOrDefault();
            if(lighting!=null)lighting.Apply();
        }

        [MenuItem("黑纱掠袭/小怪/打开小怪展示关卡")]
        public static void Open()
        {
            if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("请先保存当前场景");
            if(!File.Exists(ScenePath)){Build();return;}
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("黑纱掠袭/小怪/重建小怪展示关卡")]
        public static void Build()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("请先停止运行并保存场景");
            var source=Resources.Load<GameObject>("OriginalScenes/level6");
            if(source==null)throw new FileNotFoundException("原版小型工厂场景未恢复");
            var kinds=new[]{RaidEnemy.Kind.SapMite,RaidEnemy.Kind.Servant,RaidEnemy.Kind.CursedBook};
            foreach(var kind in kinds)if(RaidEnemyMotionProfile.Load(kind)==null)throw new FileNotFoundException("缺少小怪配置："+kind);
            Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var environment=(GameObject)PrefabUtility.InstantiatePrefab(source,scene);
            environment.name="原版小型工厂 · level6";
            // This standalone room does not run the original campaign flow. Its large
            // recovered flow volume is solid and would trap all four combatants.
            foreach(var collider in environment.GetComponentsInChildren<Collider>(true))
                if(collider.name=="TriggerGameFlow")collider.enabled=false;
            var controls=new GameObject("小怪展示控制");
            var showcase=controls.AddComponent<RaidEnemyShowcase>();
            var run=controls.AddComponent<RaidRunController>();run.enabled=false;
            showcase.run=run;showcase.lighting=environment.GetComponent<OriginalSceneLighting>();
            var center=new Vector3(-15,0,-2);
            showcase.overview=Marker("总览镜头中心",controls.transform,center);
            showcase.playerStart=Marker("试玩起点",controls.transform,center+new Vector3(-4,0,-4));
            var hero=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_BlackveilStudy/Prefabs/Characters/Champions/BlazePrototype.prefab"),scene);
            hero.name="布莱兹 · 试玩角色";hero.transform.position=showcase.playerStart.position+Vector3.up;
            showcase.player=hero.GetComponent<RaidPlayer>();showcase.player.SetReferences(run,hero.GetComponentInChildren<Renderer>());
            run.SetReferences(showcase.player,null,null);
            hero.SetActive(false);
            var cameraObject=new GameObject("展示与试玩镜头");cameraObject.tag="MainCamera";
            showcase.view=cameraObject.AddComponent<Camera>();cameraObject.AddComponent<AudioListener>();
            showcase.view.backgroundColor=new Color(0.08f,0.09f,0.11f);showcase.view.clearFlags=CameraClearFlags.SolidColor;
            showcase.follow=cameraObject.AddComponent<RaidCamera>();showcase.follow.SetSourceScene(6);showcase.follow.SetTarget(showcase.overview);
            showcase.view.fieldOfView=24f;
            showcase.exhibits=new RaidEnemyShowcase.Exhibit[3];
            Physics.SyncTransforms();
            for(int i=0;i<kinds.Length;i++)
            {
                var profile=RaidEnemyMotionProfile.Load(kinds[i]);
                Vector3 pos=center+new Vector3(0.7071068f,0,-0.7071068f)*(i-1)*6.5f;
                var stand=Marker(profile.displayName+" · 展示位",controls.transform,pos);
                stand.rotation=Quaternion.Euler(0,225,0);
                var model=(GameObject)PrefabUtility.InstantiatePrefab(profile.visualPrefab,stand);
                var rig=model.GetComponent<RaidEnemyRig>();rig.animator.enabled=false;
                var clips=AssetDatabase.FindAssets("t:AnimationClip",new[]{Generated.TrimEnd('/')})
                    .Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileName(p).StartsWith(kinds[i]+"_"))
                    .Select(AssetDatabase.LoadAssetAtPath<AnimationClip>).ToArray();
                AnimationClip Find(string suffix)=>clips.FirstOrDefault(c=>c.name.EndsWith(suffix,StringComparison.Ordinal));
                showcase.exhibits[i]=new RaidEnemyShowcase.Exhibit {
                    profile=profile,stand=stand,rig=rig,idle=Find("_Idle"),move=Find("_Move")??Find("_Run"),
                    attack=kinds[i]==RaidEnemy.Kind.Servant ? Find("_Spin_Enter") : kinds[i]==RaidEnemy.Kind.CursedBook ? Find("_Orbit") : Find("_Attack"),
                    stunned=Find("_Stunned"),death=Find("_Death")??Find("_Buildup"),spinLoop=Find("_Spinning"),spinExit=Find("_Spin_Exit") };
            }
            showcase.SampleDisplay(0);
            EditorSceneManager.SaveScene(scene,ScenePath);
            GameRenderConfigurationSwitcher.SwitchBlackveil();
            showcase.lighting.Apply();
            Debug.Log("小怪展示关卡已生成："+ScenePath);
        }

        static Transform Marker(string name,Transform parent,Vector3 position)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=position;return go.transform;
        }
    }
}
