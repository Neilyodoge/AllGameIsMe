using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace GranblueStudy {
public static class RelinkFolcaBuilder {
 public const string ScenePath=RelinkSceneBuilder.Root+"/Scenes/碧蓝幻想Relink·弗尔卡主城.unity";
 const string Root=RelinkSceneBuilder.Root;
 static IEnumerator work;static JObject source;static bool resumeExisting;static readonly Dictionary<string,Transform> rooms=new Dictionary<string,Transform>();
 static void Status(string s){Directory.CreateDirectory("Logs/Granblue");File.WriteAllText("Logs/Granblue/folca_build_status.txt",s);}
 [MenuItem("碧蓝幻想/重建原版弗尔卡主城")]
 public static void Build(){if(work!=null)throw new InvalidOperationException("主城正在生成");resumeExisting=!File.Exists("Logs/Granblue/folca_build_status.txt")||File.ReadAllText("Logs/Granblue/folca_build_status.txt")!="complete";Status("preparing");EditorApplication.CallbackFunction once=null;once=()=>{EditorApplication.update-=once;Begin();};EditorApplication.update+=once;EditorApplication.QueuePlayerLoopUpdate();}
 static void Begin(){try{source=JObject.Parse(File.ReadAllText(Root+"/Documentation/Folca/unity_import.json"));GameRenderConfigurationSwitcher.SwitchRelink();if(!RelinkSceneBuilder.LoadPrefabCache(source))RelinkSceneBuilder.PrepareAssets(source);work=BuildSteps();EditorApplication.update+=Tick;}catch(Exception ex){Status(ex.ToString());Debug.LogException(ex);}}
 static void Tick(){try{if(work.MoveNext())return;work=null;EditorApplication.update-=Tick;}catch(Exception ex){work=null;EditorApplication.update-=Tick;Status(ex.ToString());Debug.LogException(ex);}}
 static IEnumerator BuildSteps(){
  var city=GameObject.Find("弗尔卡·原版分区布局");var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(!city||!resumeExisting){scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);city=new GameObject("弗尔卡·原版分区布局");}
  rooms.Clear();foreach(Transform child in city.transform)rooms[child.name]=child;
  var existing=new HashSet<string>(city.GetComponentsInChildren<RelinkSourceObject>(true).Select(x=>x.transform.parent.name+"/"+x.sourceId));int count=0;Status("assembling");
  foreach(var row in source["static_objects"]){string room=(string)row["room"],id=(string)row["model"];if(existing.Contains(room+"/"+(string)row["entity_id"])){count++;continue;}var prefab=RelinkSceneBuilder.ModelPrefab(id);if(!prefab)throw new Exception("缺少主城模型 "+id);
   if(!rooms.ContainsKey(room)){var group=new GameObject(room);group.transform.SetParent(city.transform,false);rooms[room]=group.transform;}
   var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.name=(string)row["name"];go.transform.SetParent(rooms[room],false);
   var p=Vec(row["position"]);var rot=Vec(row["rotation"])*Mathf.Rad2Deg;go.transform.localPosition=new Vector3(-p.x,p.y,p.z);go.transform.localRotation=Quaternion.AngleAxis(-rot.z,Vector3.forward)*Quaternion.AngleAxis(-rot.y,Vector3.up)*Quaternion.AngleAxis(rot.x,Vector3.right);go.transform.localScale=Vec(row["scale"]);
   go.GetComponent<RelinkSourceObject>().sourceId=(string)row["entity_id"];
   if(++count%40==0){Status("layout "+count+" / "+source["static_objects"].Count());if(count%800==0)EditorSceneManager.SaveScene(scene,ScenePath);EditorApplication.QueuePlayerLoopUpdate();yield return null;}
  }
  var residents=new GameObject("城镇居民·原版默认启用组");
  foreach(var row in source["active_placements"]??new JArray()){
   string id=(string)row["model"];var prefab=RelinkSceneBuilder.ModelPrefab(id);if(!prefab)continue;var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.name="居民·"+id;go.transform.SetParent(residents.transform,false);RelinkSceneBuilder.ApplyMatrix(go.transform,(JArray)row["world_matrix"]);go.GetComponent<RelinkSourceObject>().sourceId=(string)row["uuid"];RelinkSceneBuilder.SampleDefault(go,(string)row["motion"]??"0000");
  }
  var player=new GameObject("团长·格兰");var start=((string)source["settings"]["PlayerPos"]).Split(' ').Select(x=>float.Parse(x,System.Globalization.CultureInfo.InvariantCulture)).ToArray();player.transform.position=new Vector3(-start[0],start[1]+.05f,start[2]);
  var cc=player.AddComponent<CharacterController>();cc.height=1.7f;cc.radius=.28f;cc.center=new Vector3(0,.85f,0);cc.stepOffset=.3f;cc.slopeLimit=50;
  var visual=(GameObject)PrefabUtility.InstantiatePrefab(RelinkSceneBuilder.ModelPrefab("pl0000"));visual.transform.SetParent(player.transform,false);visual.transform.localRotation=Quaternion.Euler(0,-start[3],0);RelinkSceneBuilder.SampleDefault(visual,"0001");SetLayer(player,2);
  var cam=new GameObject("主镜头·原版城镇参数").AddComponent<Camera>();cam.tag="MainCamera";cam.fieldOfView=float.Parse((string)source["camera"]["fovy_"],System.Globalization.CultureInfo.InvariantCulture)*Mathf.Rad2Deg;cam.nearClipPlane=.1f;cam.farClipPlane=5000;cam.allowHDR=true;cam.gameObject.AddComponent<AudioListener>();cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;cam.GetUniversalAdditionalCameraData().antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
  var controls=player.AddComponent<RelinkStudyPlayer>();controls.visual=visual.transform;controls.view=cam;controls.motion=visual.GetComponentInChildren<Animation>();controls.idle="0001";controls.walk="0011";controls.run="0021";controls.cameraDistance=3.4f;controls.targetHeight=1.15f;controls.initialYaw=-start[3];controls.initialPitch=10;var q=Quaternion.Euler(controls.initialPitch,controls.initialYaw,0);cam.transform.SetPositionAndRotation(player.transform.position+Vector3.up*controls.targetHeight+q*Vector3.back*controls.cameraDistance,q);
  SetupRendering();RelinkFolcaRendering.Apply();RelinkLocalIblBuilder.Apply();
  if(File.Exists(Root+"/Documentation/Folca/grass_instances.json"))RelinkGrassBuilder.Apply();
  Physics.SyncTransforms();Status("saving");yield return null;
  EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();RelinkSceneBuilder.Audit();Status("complete");Debug.Log("弗尔卡主城已生成。原版逐镜头对照仍待完成。");
 }
 static Vector3 Vec(JToken v){return new Vector3((float)v[0],(float)v[1],(float)v[2]);}
 static void SetLayer(GameObject go,int layer){foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=layer;}
 static void SetupRendering(){
  var cube=RelinkSceneBuilder.SourceCube("sky_pc00_aka_sunny_00env");var mat=new Material(Shader.Find("GranblueStudy/SourceSky")){name="弗尔卡·原版天空"};mat.SetTexture("_Tex",cube);mat.SetFloat("_Exposure",.16f);mat.SetVector("_SourceEuler",new Vector4(180,42.535f,180,0));string path=Root+"/Rendering/弗尔卡·原版天空.mat";Save(mat,path);RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>(path);
  RenderSettings.ambientMode=AmbientMode.Skybox;RenderSettings.ambientIntensity=1;RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflection=RelinkSceneBuilder.SourceCube("sky_pc00_aka_sunny_00ggx");RenderSettings.reflectionIntensity=.16f;
  var sun=new GameObject("原版主光·30.4度／80度").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(30.4f,-80,0);sun.color=new Color(1,.8567473f,.5490196f);sun.intensity=2.5f;sun.shadows=LightShadows.Soft;sun.shadowBias=.03f;sun.shadowNormalBias=.15f;RenderSettings.sun=sun;
  RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=180;RenderSettings.fogEndDistance=1600;RenderSettings.fogColor=new Color(.67f,.75f,.81f);
  string vp=Root+"/Rendering/弗尔卡·独立后期.asset";var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(vp);if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,vp);}
  var color=profile.components.OfType<ColorAdjustments>().FirstOrDefault();if(!color){color=profile.Add<ColorAdjustments>(true);AssetDatabase.AddObjectToAsset(color,profile);}color.contrast.Override(13);color.saturation.Override(2);color.postExposure.Override(0);
  var tone=profile.components.OfType<Tonemapping>().FirstOrDefault();if(!tone){tone=profile.Add<Tonemapping>(true);AssetDatabase.AddObjectToAsset(tone,profile);}tone.mode.Override(TonemappingMode.ACES);
  var bloom=profile.components.OfType<Bloom>().FirstOrDefault();if(!bloom){bloom=profile.Add<Bloom>(true);AssetDatabase.AddObjectToAsset(bloom,profile);}bloom.intensity.Override(.3f);bloom.threshold.Override(8);var vol=new GameObject("弗尔卡·独立后期").AddComponent<Volume>();vol.isGlobal=true;vol.sharedProfile=profile;EditorUtility.SetDirty(profile);ApplySourceAmbient();
 }
 public static void ApplySourceAmbient(){
  string file=Root+"/Documentation/Folca/irradiance_sh.json";if(!File.Exists(file))throw new FileNotFoundException("缺少原版主城环境光系数",file);
  var data=JObject.Parse(File.ReadAllText(file));var env=UnityEngine.Object.FindObjectOfType<RelinkSourceEnvironment>();
  if(!env)env=new GameObject("弗尔卡·原版漫反射环境光").AddComponent<RelinkSourceEnvironment>();
  env.coefficients=data["coefficients"].SelectMany(v=>v.Values<float>()).ToArray();env.environmentEv=2;env.Apply();EditorUtility.SetDirty(env);
 }
 static void Save(UnityEngine.Object obj,string path){var old=AssetDatabase.LoadMainAssetAtPath(path);if(old){EditorUtility.CopySerialized(obj,old);UnityEngine.Object.DestroyImmediate(obj);}else AssetDatabase.CreateAsset(obj,path);}
 [MenuItem("碧蓝幻想/打开弗尔卡主城")]
 public static void Open(){GameRenderConfigurationSwitcher.SwitchRelink();EditorSceneManager.OpenScene(ScenePath);}
 [MenuItem("碧蓝幻想/截图弗尔卡主城")]
 public static void Capture(){var cam=Camera.main;var rt=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var old=cam.targetTexture;var active=RenderTexture.active;try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();Directory.CreateDirectory("Logs/Granblue");File.WriteAllBytes("Logs/Granblue/弗尔卡主城.png",tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);}finally{cam.targetTexture=old;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);}}
}
}
