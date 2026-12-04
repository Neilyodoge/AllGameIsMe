using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace RiskOfRainStudy
{
    public static partial class BuildRorCommando
    {
        public const string ScenePath=Root+"/Scenes/雨中冒险2·突击队员射击训练.unity";
        [MenuItem("雨中冒险2/打开突击队员射击训练")]
        private static void Open()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("雨中冒险2/生成突击队员射击训练")]
        private static void BuildMenu()=>Debug.Log(Build());

        public static string Build()
        {
            if(EditorApplication.isPlaying||EditorApplication.isCompiling)throw new InvalidOperationException("请在编译完成的编辑模式生成");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
                if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("当前场景有未保存编辑");
            foreach(string folder in new[]{"Meshes","Materials","Animations","Prefabs"})Directory.CreateDirectory(Generated+"/"+folder);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            source=Read(Root+"/Source/Commando/manifest.json");ImportMeshes();ImportMaterials();ImportClips();prefabs.Clear();
            foreach(var r in source["rigs"])
            {
                string kind=(string)r["kind"];if(kind=="Commando")continue;
                var fx=Construct(r);
                try {prefabs[kind]=PrefabUtility.SaveAsPrefabAsset(fx,Generated+"/Prefabs/"+kind+".prefab");}
                finally {Object.DestroyImmediate(fx);}
            }
            GameObject actor=new GameObject("突击队员 · 原版双枪");GameObject actorPrefab;
            try
            {
                var model=Construct(source["rigs"].First(r=>(string)r["kind"]=="Commando"));model.transform.SetParent(actor.transform,false);
                var animator=model.AddComponent<Animator>();animator.runtimeAnimatorController=BuildController(model);animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                // Original rig contains pistol-spin skill particles; this training has only primary fire.
                foreach(var ps in model.GetComponentsInChildren<ParticleSystem>(true))ps.gameObject.SetActive(false);
                clips["Idle, Single"].SampleAnimation(model,0);
                var cc=actor.AddComponent<CharacterController>();cc.radius=.4f;cc.height=1.9f;cc.center=new Vector3(0,.95f,0);cc.stepOffset=.35f;cc.slopeLimit=55;cc.skinWidth=.045f;
                var player=actor.AddComponent<RorCommandoController>();player.model=model.transform;player.animator=animator;
                Transform[] bones=model.GetComponentsInChildren<Transform>(true);
                player.muzzleLeft=bones.Single(t=>t.name=="MuzzleLeft");player.muzzleRight=bones.Single(t=>t.name=="MuzzleRight");player.chest=bones.Single(t=>t.name=="chest");
                player.chineseFont=AssetDatabase.LoadAssetAtPath<Font>(Root+"/Art/Fonts/原版中文.otf");
                foreach(var t in actor.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
                actorPrefab=PrefabUtility.SaveAsPrefabAsset(actor,Root+"/Prefabs/突击队员·双枪控制.prefab");
            }
            finally {Object.DestroyImmediate(actor);}
            var scene=EditorSceneManager.OpenScene(BuildRorStudy.ScenePath);
            foreach(var demo in Object.FindObjectsOfType<RorEnemyDemo>(true))Object.DestroyImmediate(demo.gameObject);
            foreach(var panel in Object.FindObjectsOfType<RorStudyShowcase>(true))Object.DestroyImmediate(panel.gameObject);
            var layout=Object.FindObjectOfType<RorLayoutRandomizer>();layout.Apply();Physics.SyncTransforms();
            Vector3 origin=layout.groundNodes[180];
            var camera=Camera.main;camera.name="突击队员第三人称镜头";camera.nearClipPlane=.08f;camera.fieldOfView=60;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            var dummy=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/甲虫·原版动画.prefab"));
            PrefabUtility.UnpackPrefabInstance(dummy,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);dummy.name="甲虫木桩 · 命中反馈";
            Object.DestroyImmediate(dummy.GetComponent<RorEnemyDemo>());
            dummy.transform.SetPositionAndRotation(Ground(origin+Vector3.forward*3),Quaternion.Euler(0,180,0));
            var target=dummy.AddComponent<RorTrainingTarget>();target.animator=dummy.GetComponent<Animator>();target.bodies=dummy.GetComponentsInChildren<Renderer>(true);
            target.animator.Play("Idle",0,0);target.animator.Update(0);
            Bounds bounds=target.bodies[0].bounds;foreach(var r in target.bodies)bounds.Encapsulate(r.bounds);
            var hitbox=dummy.AddComponent<BoxCollider>();hitbox.center=dummy.transform.InverseTransformPoint(bounds.center);hitbox.size=new Vector3(bounds.size.x,bounds.size.y,bounds.size.z);
            target.aimOffset=hitbox.center;
            var go=(GameObject)PrefabUtility.InstantiatePrefab(actorPrefab);var control=go.GetComponent<RorCommandoController>();
            Vector3 spawn=Ground(origin-Vector3.forward*7)+Vector3.up*.06f;go.transform.position=spawn;
            var pool=new GameObject("原版双枪特效池").AddComponent<RorTrainingEffects>();pool.muzzlePrefab=prefabs["muzzleEffectPrefab"];pool.hitPrefab=prefabs["hitEffectPrefab"];pool.tracerPrefab=prefabs["tracerEffectPrefab"];
            control.view=camera;control.target=target;control.effects=pool;control.spawnPosition=spawn;
            Vector3 aim=target.AimPoint-(spawn+Vector3.up*control.pivotHeight);control.initialYaw=Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg;control.initialPitch=-Mathf.Atan2(aim.y,new Vector2(aim.x,aim.z).magnitude)*Mathf.Rad2Deg;
            Quaternion rotation=Quaternion.Euler(control.initialPitch,control.initialYaw,0);camera.transform.SetPositionAndRotation(spawn+Vector3.up*control.pivotHeight+rotation*Vector3.back*control.cameraDistance,rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(control);PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            GameRenderConfigurationSwitcher.SwitchRiskOfRain2();
            EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
            return $"已生成 {ScenePath}，{clips.Count} 原版动作；玩家 {spawn}；木桩 {target.AimPoint}；网格 {meshes.Count}";
        }
        private static Vector3 Ground(Vector3 point)
        {
            if(Physics.Raycast(point+Vector3.up*8,Vector3.down,out var hit,25,~0,QueryTriggerInteraction.Ignore))return hit.point;
            throw new InvalidOperationException("训练站位未找到地面："+point);
        }
    }
}
