using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
namespace GranblueStudy {
public static class RelinkSceneBuilder {
 public const string Root="Assets/_GranblueFantasyRelinkStudy";
 public const string ScenePath=Root+"/Scenes/碧蓝幻想Relink·初始甲板.unity";
 static JObject source; static readonly Dictionary<string,Material> mats=new Dictionary<string,Material>();
 static readonly Dictionary<string,GameObject> prefabs=new Dictionary<string,GameObject>();
 static Vector3 V(JToken a){return new Vector3((float)a[0],(float)a[1],(float)a[2]);}
 static string Str(JToken a,string key){return (string)a[key]??"";}
 static T Asset<T>(string p) where T:UnityEngine.Object{return AssetDatabase.LoadAssetAtPath<T>(p);}
 static UnityEngine.Object Save(UnityEngine.Object obj,string path){var old=AssetDatabase.LoadMainAssetAtPath(path);if(old){EditorUtility.CopySerialized(obj,old);UnityEngine.Object.DestroyImmediate(obj);return old;}AssetDatabase.CreateAsset(obj,path);return obj;}
 [MenuItem("碧蓝幻想/重建原版初始甲板")]
 public static void Build(){
  source=JObject.Parse(File.ReadAllText(Root+"/Documentation/Source/unity_import.json"));
  foreach(var folder in new[]{"Art/Materials","Art/Animations","Prefabs/Characters","Prefabs/Environment","Rendering","Scenes"})Directory.CreateDirectory(Root+"/"+folder);
  PrepareAssets(source);
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var env=new GameObject("格兰赛法号·原版甲板");
  foreach(var row in source["static_objects"]){string model=Str(row,"model");if(!prefabs.ContainsKey(model))continue;var go=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[model]);go.name=Str(row,"name");go.transform.SetParent(env.transform,false);
   // FBX conversion mirrors source X into Unity's left-handed coordinates.
   var pos=V(row["position"]);go.transform.localPosition=new Vector3(-pos.x,pos.y,pos.z);
   var rot=V(row["rotation"])*Mathf.Rad2Deg;go.transform.localRotation=Quaternion.AngleAxis(-rot.z,Vector3.forward)*Quaternion.AngleAxis(-rot.y,Vector3.up)*Quaternion.AngleAxis(rot.x,Vector3.right);go.transform.localScale=V(row["scale"]);
   go.GetComponent<RelinkSourceObject>().sourceId=Str(row,"entity_id");AddColliders(go);
  }
  var actors=new GameObject("开局同伴·原版站位");
  foreach(var row in source["placements"]){if(Str(row,"behavior")!="pst_main_wait")continue;string model=Str(row,"model");var go=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[model]);go.name=ChineseName(model);go.transform.SetParent(actors.transform,false);ApplyMatrix(go.transform,(JArray)row["matrix"]);var info=go.GetComponent<RelinkSourceObject>();info.sourceId=Str(row,"uuid");info.behavior=Str(row,"behavior");SampleDefault(go,"6000");}
  var player=new GameObject("团长·格兰");player.transform.position=new Vector3(2.91f,.45f,28.1f);player.layer=2;
  var cc=player.AddComponent<CharacterController>();cc.height=1.7f;cc.radius=.3f;cc.center=new Vector3(0,.85f,0);cc.stepOffset=.3f;cc.slopeLimit=50;
  var visual=(GameObject)PrefabUtility.InstantiatePrefab(prefabs["pl0000"]);visual.transform.SetParent(player.transform,false);visual.transform.localRotation=Quaternion.Euler(0,128.69f,0);SampleDefault(visual,"0000");
  var cam=new GameObject("主镜头").AddComponent<Camera>();cam.tag="MainCamera";cam.fieldOfView=0.8726673f*Mathf.Rad2Deg;cam.nearClipPlane=.1f;cam.farClipPlane=20000;cam.allowHDR=true;cam.gameObject.AddComponent<AudioListener>();cam.transform.position=player.transform.position+new Vector3(-4,3,-4);cam.transform.LookAt(player.transform.position+Vector3.up*1.35f);
  var cd=cam.GetUniversalAdditionalCameraData();cd.renderPostProcessing=true;cd.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
  var controller=player.AddComponent<RelinkStudyPlayer>();controller.visual=visual.transform;controller.view=cam;controller.motion=visual.GetComponentInChildren<Animation>();
  SetupRendering();GameRenderConfigurationSwitcher.SwitchRelink();
  EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();Audit();Debug.Log("原版甲板、开局人物及独立渲染已生成；同视角对照尚待完成。");
 }
 public static void PrepareAssets(JObject data){source=data;foreach(var folder in new[]{"Art/Materials","Art/Animations","Prefabs/Characters","Prefabs/Environment","Rendering","Scenes"})Directory.CreateDirectory(Root+"/"+folder);ImportSettings();MakeMaterials();MakePrefabs();RelinkSourceMaterials.Apply();}
 public static bool LoadPrefabCache(JObject data){source=data;prefabs.Clear();foreach(string id in data["models"].Values<string>()){bool character=id.StartsWith("pl")||id.StartsWith("np")||id.StartsWith("em");var prefab=Asset<GameObject>(Root+"/Prefabs/"+(character?"Characters":"Environment")+"/"+id+".prefab");if(!prefab)return false;prefabs[id]=prefab;}return true;}
 public static GameObject ModelPrefab(string id){return prefabs.TryGetValue(id,out var p)?p:null;}
 static void ImportSettings(){
  AssetDatabase.StartAssetEditing();try{
   foreach(string path in Directory.GetFiles(Root+"/Art/Textures","*.png")){
    var ti=AssetImporter.GetAtPath(path) as TextureImporter;if(ti==null)continue;
    bool normal=path.Contains("_nrml")||path.Contains("_nrm");bool data=normal||path.Contains("_msk")||path.Contains("mask")||path.Contains("_mro")||path.Contains("lut");
    if(ti.textureType==(normal?TextureImporterType.NormalMap:TextureImporterType.Default)&&ti.sRGBTexture==!data&&ti.maxTextureSize==4096&&ti.textureCompression==TextureImporterCompression.CompressedHQ&&ti.flipGreenChannel==normal)continue;
    ti.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;ti.sRGBTexture=!data;ti.mipmapEnabled=true;ti.maxTextureSize=4096;ti.textureCompression=TextureImporterCompression.CompressedHQ;ti.alphaSource=TextureImporterAlphaSource.FromInput;ti.flipGreenChannel=normal;ti.SaveAndReimport();
   }
   foreach(string path in Directory.GetFiles(Root+"/Art","*.fbx",SearchOption.AllDirectories)){
    var mi=AssetImporter.GetAtPath(path) as ModelImporter;if(mi==null)continue;if(mi.animationType==ModelImporterAnimationType.Legacy&&mi.preserveHierarchy&&mi.isReadable&&mi.importAnimation==path.Contains("Motions")&&mi.animationCompression==ModelImporterAnimationCompression.Off)continue;mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;mi.animationType=ModelImporterAnimationType.Legacy;mi.importAnimation=path.Contains("Motions");mi.preserveHierarchy=true;mi.isReadable=true;mi.importCameras=false;mi.importLights=false;mi.animationCompression=ModelImporterAnimationCompression.Off;mi.importNormals=ModelImporterNormals.Import;mi.importTangents=ModelImporterTangents.CalculateMikk;mi.SaveAndReimport();
   }
  }finally{AssetDatabase.StopAssetEditing();}
  AssetDatabase.Refresh();
 }
 static void MakeMaterials(){
  mats.Clear();AssetDatabase.StartAssetEditing();try{foreach(var row in source["materials"]){string name=Str(row,"name");int kind=(int)row["shader"];bool character=kind>=2&&kind<=6;bool shadow=kind==27;
   string shader=shadow?"GranblueStudy/SourceShadow":character?"GranblueStudy/Character":"Universal Render Pipeline/Lit";
   var sh=Shader.Find(shader);if(!sh)throw new Exception("缺少 Shader："+shader);var mat=new Material(sh){name=name,enableInstancing=true};
   var baseTex=Asset<Texture2D>(Str(row,"albedo"));if(baseTex)mat.SetTexture("_BaseMap",baseTex);
   if(!shadow&&!baseTex){Debug.LogWarning("尚未映射原版材质："+name+" Shader "+kind);}
   var normal=Asset<Texture2D>(Str(row,"normal"));if(normal){mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");}
   if(mat.HasProperty("_MaskMap"))mat.SetTexture("_MaskMap",Asset<Texture2D>(Str(row,"mask1")));
   var mask=Asset<Texture2D>(Str(row,"metallicGloss"));
   if(!character&&!shadow&&mask){mat.SetTexture("_MetallicGlossMap",mask);mat.SetTexture("_OcclusionMap",mask);mat.SetFloat("_Smoothness",1);mat.SetFloat("_Metallic",1);mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.EnableKeyword("_OCCLUSIONMAP");}
   else if(mat.HasProperty("_Smoothness")){mat.SetFloat("_Smoothness",.15f);mat.SetFloat("_Metallic",0);}
   bool clip=(bool?)row["alphaClip"]??false;bool two=(bool?)row["twoSided"]??false;
   mat.SetFloat("_Cull",two?0:2);mat.SetFloat("_Cutoff",clip?.3f:0);if(mat.HasProperty("_AlphaClip"))mat.SetFloat("_AlphaClip",clip?1:0);
   if(clip){mat.EnableKeyword("_ALPHATEST_ON");mat.renderQueue=2450;}else{mat.DisableKeyword("_ALPHATEST_ON");mat.renderQueue=2000;}
   string path=Root+"/Art/Materials/"+name+".mat";mats[name]=(Material)Save(mat,path);
  }}finally{AssetDatabase.StopAssetEditing();}
 }
 static void RemapMaterials(GameObject go,string model){
  foreach(var renderer in go.GetComponentsInChildren<Renderer>(true)){
   renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>m?(mats.TryGetValue(m.name,out var mapped)?mapped:Asset<Material>(Root+"/Art/Materials/"+m.name+".mat")??throw new Exception("材质映射缺失 "+model+" / "+m.name)):throw new Exception("空材质 "+model)).ToArray();
   if(renderer.sharedMaterials.All(m=>m.shader.name=="GranblueStudy/SourceShadow"))renderer.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
   if(renderer is SkinnedMeshRenderer sk){sk.updateWhenOffscreen=true;sk.quality=SkinQuality.Bone4;}
  }
 }
 static void AttachFace(GameObject body,string model){
  string id=model.StartsWith("pl")?"fp"+model.Substring(2):model.StartsWith("np")?"fn"+model.Substring(2):"";
  var src=Asset<GameObject>(Root+"/Art/Models/"+id+".fbx");if(!src)return;
  var bodyBones=body.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
  var face=UnityEngine.Object.Instantiate(src);face.name=id+"_face";RemapMaterials(face,id);
  var ownHead=face.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="_005");
  if(!ownHead)ownHead=face.GetComponentInChildren<SkinnedMeshRenderer>()?.rootBone;
  if(ownHead&&bodyBones.TryGetValue(ownHead.name,out var head)){
   // Face and body share bone names but have different bind poses. Preserve the face rig.
   var offset=(face.transform.worldToLocalMatrix*ownHead.localToWorldMatrix).inverse;
   face.transform.SetParent(head,false);face.transform.localPosition=offset.GetColumn(3);face.transform.localRotation=offset.rotation;face.transform.localScale=offset.lossyScale;
  }else face.transform.SetParent(body.transform,false);
 }
 public static int RepairCharacterFaces(){
  int count=0;
  foreach(var path in Directory.GetFiles(Root+"/Prefabs/Characters","*.prefab")){
   string model=Path.GetFileNameWithoutExtension(path);string id=model.StartsWith("pl")?"fp"+model.Substring(2):"fn"+model.Substring(2);
   var faceAsset=Asset<GameObject>(Root+"/Art/Models/"+id+".fbx");if(!faceAsset)continue;
   if(faceAsset.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Any(m=>!m||!Asset<Material>(Root+"/Art/Materials/"+m.name+".mat")))continue;
   var go=PrefabUtility.LoadPrefabContents(path);try{
    foreach(var t in go.GetComponentsInChildren<Transform>(true).Where(t=>t.name==id+"_face"||t.name==id+"_face_preserved").ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
    AttachFace(go,model);PrefabUtility.SaveAsPrefabAsset(go,path);count++;
   }finally{PrefabUtility.UnloadPrefabContents(go);}
  }
  AssetDatabase.SaveAssets();return count;
 }
 static void MakePrefabs(){
  prefabs.Clear();foreach(string model in source["models"].Values<string>()){
   var src=Asset<GameObject>(Root+"/Art/Models/"+model+".fbx");if(!src)throw new Exception("模型缺失："+model);
   var go=new GameObject(model);var modelGo=UnityEngine.Object.Instantiate(src);modelGo.transform.SetParent(go.transform,false);modelGo.name=model+"_model";bool character=model.StartsWith("pl")||model.StartsWith("np")||model.StartsWith("em");
   RemapMaterials(go,model);if(character)AttachFace(go,model);
   var info=go.AddComponent<RelinkSourceObject>();info.model=model;info.sourcePath="model/"+model.Substring(0,2)+"/"+model+"/"+model+".minfo";
   if(character){var animator=modelGo.GetComponent<Animator>();if(animator)UnityEngine.Object.DestroyImmediate(animator);var anim=modelGo.GetComponent<Animation>()??modelGo.AddComponent<Animation>();
    var clips=new Dictionary<string,AnimationClip>();string motionDir=Root+"/Art/Motions/"+model;if(Directory.Exists(motionDir))foreach(string path in Directory.GetFiles(motionDir,"*.fbx")){
     var imported=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));if(!imported)continue;
     var clip=UnityEngine.Object.Instantiate(imported);clip.name=Path.GetFileNameWithoutExtension(path);clip.legacy=true;clip.wrapMode=WrapMode.Loop;
     var id=clip.name.Substring(model.Length+1);string output=Root+"/Art/Animations/"+clip.name+".anim";clip.name=id;
     // The FBX root correction belongs to the model bind pose, never to motion tracks.
     foreach(var binding in AnimationUtility.GetCurveBindings(clip))if(binding.path==model||binding.path==model+"/_900")AnimationUtility.SetEditorCurve(clip,binding,null);
     Save(clip,output);var final=Asset<AnimationClip>(output);clips[id]=final;
    }
    string idle=model=="np0000"||new[]{"pl0200","pl0300","pl0400","pl0500","pl0600"}.Contains(model)?"6000":"0000";
    AnimationUtility.SetAnimationClips(anim,clips.Values.ToArray());anim.clip=clips.TryGetValue(idle,out var idleClip)?idleClip:clips.Values.FirstOrDefault();anim.playAutomatically=anim.clip;anim.cullingType=AnimationCullingType.AlwaysAnimate;if(anim.clip)anim.clip.SampleAnimation(modelGo,0);
   }
   if(!character&&!model.StartsWith("fp")&&!model.StartsWith("fn"))AddColliders(go);
   string prefabPath=Root+"/Prefabs/"+(character?"Characters":"Environment")+"/"+model+".prefab";prefabs[model]=PrefabUtility.SaveAsPrefabAsset(go,prefabPath);UnityEngine.Object.DestroyImmediate(go);
  }
 }
 static void AddColliders(GameObject go){foreach(var r in go.GetComponentsInChildren<Renderer>()){
  if(r.shadowCastingMode==ShadowCastingMode.ShadowsOnly||r.GetComponent<Collider>())continue;
  // Collision follows source visible geometry until the proprietary COL is decoded.
  Mesh mesh=null;if(r is SkinnedMeshRenderer sk){mesh=BakeSourceCollision(sk);string path=Root+"/Art/Models/"+go.name+"_"+r.name.Replace('/','_')+"_collision.asset";Save(mesh,path);mesh=Asset<Mesh>(path);}else{var filter=r.GetComponent<MeshFilter>();if(filter)mesh=filter.sharedMesh;}
  if(mesh&&mesh.vertexCount>0){var c=r.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mesh;}
 }}
 public static Mesh BakeSourceCollision(SkinnedMeshRenderer sk){
  var sourceMesh=sk.sharedMesh;var mesh=UnityEngine.Object.Instantiate(sourceMesh);mesh.name=sourceMesh.name+"_collision";
  var vertices=sourceMesh.vertices;var weights=sourceMesh.boneWeights;var bind=sourceMesh.bindposes;var bones=sk.bones;
  if(weights.Length==vertices.Length&&bind.Length>0){
   var matrices=bind.Select((pose,i)=>sk.transform.worldToLocalMatrix*bones[i].localToWorldMatrix*pose).ToArray();
   for(int i=0;i<vertices.Length;i++){var w=weights[i];var v=vertices[i];vertices[i]=matrices[w.boneIndex0].MultiplyPoint3x4(v)*w.weight0+matrices[w.boneIndex1].MultiplyPoint3x4(v)*w.weight1+matrices[w.boneIndex2].MultiplyPoint3x4(v)*w.weight2+matrices[w.boneIndex3].MultiplyPoint3x4(v)*w.weight3;}
   mesh.vertices=vertices;
  }
  mesh.RecalculateBounds();return mesh;
 }
 public static int RepairSceneSkinnedCollisions(){
  var done=new HashSet<string>();int count=0;
  foreach(var sk in UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>()){
   var collider=sk.GetComponent<MeshCollider>();if(!collider||!collider.sharedMesh)continue;
   string path=AssetDatabase.GetAssetPath(collider.sharedMesh);if(string.IsNullOrEmpty(path)||!path.StartsWith(Root+"/Art/Models/"))continue;
   if(done.Add(path)){var mesh=BakeSourceCollision(sk);Save(mesh,path);}
   collider.sharedMesh=null;collider.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);count++;
  }
  Physics.SyncTransforms();AssetDatabase.SaveAssets();return count;
 }
 public static void ApplyMatrix(Transform t,JArray values){var a=values.Values<float>().ToArray();var m=new Matrix4x4(new Vector4(a[0],a[1],a[2],a[3]),new Vector4(a[4],a[5],a[6],a[7]),new Vector4(a[8],a[9],a[10],a[11]),new Vector4(a[12],a[13],a[14],a[15]));var mirror=Matrix4x4.Scale(new Vector3(-1,1,1));m=mirror*m*mirror;t.localPosition=m.GetColumn(3);t.localRotation=m.rotation;t.localScale=m.lossyScale;}
 public static void SampleDefault(GameObject go,string id){var a=go.GetComponentInChildren<Animation>();if(!a)return;var clip=AnimationUtility.GetAnimationClips(a.gameObject).FirstOrDefault(c=>c.name==id);if(clip){a.clip=clip;clip.SampleAnimation(a.gameObject,0);}}
 static string ChineseName(string id){switch(id){case"np0000":return"露莉亚";case"np0100":return"碧";case"pl0200":return"卡塔莉娜";case"pl0300":return"拉卡姆";case"pl0400":return"伊欧";case"pl0500":return"欧根";case"pl0600":return"萝赛塔";default:return id;}}
 public static Cubemap SourceCube(string name){string path=Root+"/Rendering/"+name+".cubemap";var existing=Asset<Cubemap>(path);if(existing)return existing;
  var bytes=File.ReadAllBytes(Root+"/Art/Sky/"+name+".dds.bytes");int size=BitConverter.ToInt32(bytes,16),mips=BitConverter.ToInt32(bytes,28),dxgi=BitConverter.ToInt32(bytes,128);if(dxgi!=95)throw new Exception("未验证天空格式 "+dxgi);
  var cube=new Cubemap(size,TextureFormat.BC6H,mips){name=name};int offset=148;
  for(int face=0;face<6;face++)for(int mip=0;mip<mips;mip++){int w=Mathf.Max(1,size>>mip),len=Mathf.Max(1,(w+3)/4)*Mathf.Max(1,(w+3)/4)*16;var data=new byte[len];Buffer.BlockCopy(bytes,offset,data,0,len);cube.SetPixelData(data,mip,(CubemapFace)face);offset+=len;}
  cube.Apply(false,false);AssetDatabase.CreateAsset(cube,path);return cube;
 }
 static void SetupRendering(){
  var cube=SourceCube("sky_p800_pst_sunny_00env");var sky=new Material(Shader.Find("Skybox/Cubemap")){name="碧蓝·原版晴空"};sky.SetTexture("_Tex",cube);sky.SetFloat("_Exposure",4);sky.SetColor("_Tint",Color.gray);Save(sky,Root+"/Rendering/原版晴空.mat");RenderSettings.skybox=Asset<Material>(Root+"/Rendering/原版晴空.mat");RenderSettings.ambientMode=AmbientMode.Skybox;RenderSettings.ambientIntensity=1;RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflection=SourceCube("sky_p800_pst_sunny_00ggx");RenderSettings.reflectionIntensity=1;
  var sun=new GameObject("原版太阳·45度／53.05度").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(45,-53.05f,0);sun.color=new Color(.8348624f,.7672287f,.7008249f);sun.intensity=1.515f;sun.shadows=LightShadows.Soft;sun.shadowBias=.025f;sun.shadowNormalBias=.1f;RenderSettings.sun=sun;
  RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=0;RenderSettings.fogEndDistance=100000;RenderSettings.fogColor=new Color(.65f,.78f,.91f);
  var profile=ScriptableObject.CreateInstance<VolumeProfile>();var bloom=profile.Add<Bloom>(true);bloom.intensity.value=1;bloom.threshold.value=8;var color=profile.Add<ColorAdjustments>(true);color.postExposure.value=Mathf.Log(.85f,2);color.contrast.value=15;var tone=profile.Add<Tonemapping>(true);tone.mode.value=TonemappingMode.ACES;string vp=Root+"/Rendering/碧蓝·开局后期.asset";var existingProfile=Asset<VolumeProfile>(vp);if(existingProfile){UnityEngine.Object.DestroyImmediate(profile);profile=existingProfile;}else{AssetDatabase.CreateAsset(profile,vp);foreach(var c in profile.components)AssetDatabase.AddObjectToAsset(c,profile);}var volume=new GameObject("碧蓝·独立后期").AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=Asset<VolumeProfile>(Root+"/Rendering/碧蓝·开局后期.asset");DynamicGI.UpdateEnvironment();
 }
 [MenuItem("碧蓝幻想/检查初始场景")]
 public static void Audit(){
  var renders=UnityEngine.Object.FindObjectsOfType<Renderer>(true);var bad=renders.SelectMany(r=>r.sharedMaterials.Select(m=>new{r,m})).Where(x=>!x.m||!x.m.shader||!x.m.shader.isSupported||x.m.shader.name=="Hidden/InternalErrorShader").Select(x=>x.r.name).ToArray();
  var report=new JObject{["scene"]=SceneManager.GetActiveScene().path,["renderers"]=renders.Length,["characters"]=UnityEngine.Object.FindObjectsOfType<RelinkSourceObject>().Count(x=>x.model.StartsWith("np")||x.model.StartsWith("pl")),["missing_or_unsupported_materials"]=new JArray(bad),["colliders"]=UnityEngine.Object.FindObjectsOfType<Collider>().Length,["one_to_one_verified"]=false,["limitations"]="尚待原版同视角核对；原版自定义材质、动态场景、角色表情、物理、战斗及 COL 碰撞未完整移植。"};Directory.CreateDirectory("Logs/Granblue");File.WriteAllText("Logs/Granblue/scene_audit.json",report.ToString());
 }
 [MenuItem("碧蓝幻想/截图验证")]
 public static void Capture(){var cam=Camera.main;var rt=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var old=cam.targetTexture;var active=RenderTexture.active;try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();Directory.CreateDirectory("Logs/Granblue");File.WriteAllBytes("Logs/Granblue/初始甲板.png",tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);}finally{cam.targetTexture=old;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);}}
}
}
