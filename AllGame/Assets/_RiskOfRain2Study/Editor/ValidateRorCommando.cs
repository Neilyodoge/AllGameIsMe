using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RiskOfRainStudy
{
    public static class ValidateRorCommando
    {
        private const string Folder="Logs/RiskOfRain2";
        public static string ValidateOriginalClips()
        {
            var player=Object.FindObjectOfType<RorCommandoController>();
            var source=JObject.Parse(File.ReadAllText("Assets/_RiskOfRain2Study/Source/Commando/manifest.json"));
            string path=@"D:\game\steam\steamapps\common\Risk of Rain 2\Risk of Rain 2_Data\StreamingAssets\aa\StandaloneWindows64\ror2-base-commando_static_assets_all_0b49e9a9a16c506416cbfca9df94def5.bundle";
            var bundle=AssetBundle.LoadFromFile(path);if(!bundle)throw new InvalidOperationException("原版动作包无法加载");
            var original=Object.Instantiate(player.model.gameObject);var recovered=Object.Instantiate(player.model.gameObject);
            try
            {
                original.GetComponent<Animator>().enabled=false;recovered.GetComponent<Animator>().enabled=false;
                foreach(var r in original.GetComponentsInChildren<Renderer>(true))r.enabled=false;
                foreach(var r in recovered.GetComponentsInChildren<Renderer>(true))r.enabled=false;
                var nativeClips=bundle.LoadAllAssets<AnimationClip>().GroupBy(c=>c.name).ToDictionary(g=>g.Key,g=>g.First());
                var a=original.GetComponentsInChildren<Transform>(true);var b=recovered.GetComponentsInChildren<Transform>(true);
                float maxPosition=0,maxAngle=0,maxScale=0;int samples=0;
                var results=new List<object>();
                foreach(var item in source["clips"])
                {
                    var native=nativeClips[(string)item["name"]];var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_RiskOfRain2Study/Commando/Animations/"+(string)item["id"]+".anim");
                    float angle=0,position=0;
                    foreach(float fraction in new[]{0f,.23f,.51f,.79f,.98f})
                    {
                        native.SampleAnimation(original,native.length*fraction);clip.SampleAnimation(recovered,native.length*fraction);
                        for(int i=1;i<a.Length;i++)
                        {
                            position=Mathf.Max(position,Vector3.Distance(a[i].localPosition,b[i].localPosition));angle=Mathf.Max(angle,Quaternion.Angle(a[i].localRotation,b[i].localRotation));
                            maxScale=Mathf.Max(maxScale,Vector3.Distance(a[i].localScale,b[i].localScale));
                        }
                        samples++;
                    }
                    maxAngle=Mathf.Max(maxAngle,angle);maxPosition=Mathf.Max(maxPosition,position);results.Add(new {name=native.name,position,angle});
                }
                var report=new {passed=maxAngle<.1f&&maxPosition<.001f&&maxScale<.001f,clips=results.Count,samples,maxPosition,maxAngle,maxScale,results,method="Native source AssetBundle clips vs recovered editable clips, five times per clip on identical original rigs; Euler XYZ order"};
                string json=Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented);Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/commando-animation-validation.json",json);return json;
            }
            finally {Object.DestroyImmediate(original);Object.DestroyImmediate(recovered);bundle.Unload(true);}
        }

        private static RorCommandoController p;
        private static readonly List<object> checks=new List<object>();
        private static int phase,startShots,startHits;
        private static float since,maxJump;
        private static Vector3 start;
        private static bool oldBackground;
        private static void Record(string name,bool passed,object value)=>checks.Add(new {name,passed,value});
        public static string Begin()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("需要 Play 模式");
            EditorApplication.update-=Tick;p=Object.FindObjectOfType<RorCommandoController>();checks.Clear();phase=0;since=Time.time;
            oldBackground=Application.runInBackground;Application.runInBackground=true;p.externalControl=true;p.ResetTraining();p.AimAt(p.target.AimPoint);p.testFire=true;startShots=p.ShotsFired;startHits=p.Hits;
            EditorApplication.update+=Tick;return "后台 3C 验证开始";
        }
        private static void Next() {phase++;since=Time.time;}
        private static void Tick()
        {
            if(!EditorApplication.isPlaying||!p){EditorApplication.update-=Tick;return;}
            try
            {
                float elapsed=Time.time-since;
                switch(phase)
                {
                    case 0:
                        if(elapsed<3.4f)return;
                        p.testFire=false;Record("交替连射及命中",p.ShotsFired-startShots>=19&&p.Hits-startHits>=19,new {shots=p.ShotsFired-startShots,hits=p.Hits-startHits,elapsed});
                        Record("木桩死亡",p.target.Defeats>=1,new {p.target.Defeats,p.target.TotalDamage});Next();break;
                    case 1:
                        if(elapsed<2.2f)return;
                        Record("死亡后重置",p.target.Health==p.target.maxHealth,p.target.Health);
                        p.ResetTraining();p.AimAt(p.target.AimPoint);bool first=p.Shoot(),second=p.Shoot();Record("射击间隔限制",first&&!second,new {first,second});
                        p.testMove=Vector2.right;start=p.transform.position;Next();break;
                    case 2:
                        if(elapsed<.4f)return;
                        float move=Vector3.Distance(start,p.transform.position);Record("地面移动",move>2&&move<3.5f,new {distance=move,elapsed,p.Grounded});
                        p.testMove=Vector2.zero;p.Respawn();Next();break;
                    case 3:
                        if(elapsed<.2f)return;
                        p.RequestJump();start=p.transform.position;maxJump=0;Next();break;
                    case 4:
                        maxJump=Mathf.Max(maxJump,p.transform.position.y-start.y);if(elapsed<1.35f)return;
                        Record("跳跃与落地",maxJump>3&&maxJump<4.2f&&p.Grounded,new {height=maxJump,p.Grounded});
                        p.Respawn();p.testMove=Vector2.up;p.testSprint=true;start=p.transform.position;Next();break;
                    case 5:
                        if(elapsed<.4f)return;
                        float sprint=Vector3.Distance(start,p.transform.position);Record("奔跑",sprint>3.2f&&sprint<4.8f,new {distance=sprint,elapsed});
                        p.testMove=Vector2.zero;p.testSprint=false;p.Respawn();p.RequestRoll();start=p.transform.position;Next();break;
                    case 6:
                        if(elapsed<.5f)return;
                        float roll=Vector3.Distance(start,p.transform.position);Record("翻滚位移与结束",roll>6&&!p.Rolling,new {distance=roll,p.Rolling});
                        p.RequestRoll();Next();break;
                    case 7:
                        if(elapsed<.1f)return;
                        Record("翻滚冷却",!p.Rolling&&p.RollReadyIn>2,p.RollReadyIn);
                        p.ResetTraining();p.AimAt(p.target.AimPoint);
                        var wall=new GameObject("验证_射击遮挡");wall.transform.position=Vector3.Lerp(p.transform.position+Vector3.up*1.2f,p.target.AimPoint,.5f);wall.AddComponent<BoxCollider>().size=new Vector3(5,5,.3f);Physics.SyncTransforms();
                        int before=p.Hits;p.Shoot();Record("墙体阻止子弹",p.Hits==before&&p.LastHitObject==wall.name,p.LastHitObject);Object.DestroyImmediate(wall);
                        var cover=new GameObject("验证_镜头遮挡");cover.transform.position=p.transform.position+Vector3.up*p.pivotHeight-p.model.forward*3;cover.AddComponent<BoxCollider>().size=new Vector3(4,4,.3f);Physics.SyncTransforms();p.UpdateCamera(1);
                        Record("镜头避墙",p.CameraDistance<3&&p.CameraDistance>.1f,p.CameraDistance);Object.DestroyImmediate(cover);Physics.SyncTransforms();p.UpdateCamera(1);
                        Record("镜头离墙恢复",Mathf.Abs(p.CameraDistance-p.cameraDistance)<.01f,p.CameraDistance);
                        p.Teleport(p.spawnPosition-Vector3.up*60);Next();break;
                    case 8:
                        if(elapsed<.15f)return;
                        Record("跌落后回到训练区",Vector3.Distance(p.transform.position,p.spawnPosition)<1,p.transform.position.ToString());
                        Record("原版枪口和命中特效",p.effects.Emitted>10,p.effects.Emitted);
                        Finish();break;
                }
            }
            catch(Exception e) {Record("验证异常",false,e.ToString());Finish();}
        }
        private static void Finish()
        {
            EditorApplication.update-=Tick;p.testMove=Vector2.zero;p.testFire=p.testSprint=false;p.ResetTraining();p.AimAt(p.target.AimPoint);
            Application.runInBackground=oldBackground;
            Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/commando-play-validation.json",Newtonsoft.Json.JsonConvert.SerializeObject(checks,Newtonsoft.Json.Formatting.Indented));
            Debug.Log("突击队员后台验证结束："+Folder+"/commando-play-validation.json");
        }
    }
}
