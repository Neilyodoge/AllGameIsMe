using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GranblueStudy {
public static class RelinkPostProcessingSetup {
 public const string ProfilePath="Assets/_GranblueFantasyRelinkStudy/Rendering/弗尔卡·调色与后处理.asset";
 const string Root="Assets/_GranblueFantasyRelinkStudy";
 static JArray Source()=> (JArray)JObject.Parse(File.ReadAllText(Root+"/Documentation/Folca/unity_import.json"))["filters"]["redtown_00.ccomp.json"];
 static JToken Row(JArray rows,string property)=>rows.First(x=>(string)x["type"]=="ColorCorrectionParameter"&&(string)x["property"]==property);
 static float Value(JArray rows,string property)=>(float)Row(rows,property)["value"];
 static T Component<T>(VolumeProfile profile)where T:VolumeComponent{
  if(profile.TryGet<T>(out var c))return c;c=profile.Add<T>(true);AssetDatabase.AddObjectToAsset(c,profile);return c;
 }
 public static VolumeProfile EnsureInScene(){
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(scene.path!=RelinkFolcaBuilder.ScenePath||EditorApplication.isPlaying)throw new InvalidOperationException("请在编辑模式打开弗尔卡主城。");
  var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
  if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="弗尔卡·调色与后处理";AssetDatabase.CreateAsset(profile,ProfilePath);Defaults(profile);}
  var old=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+"/Rendering/弗尔卡·独立后期.asset");
  if(old){
   foreach(var c in old.components)if(c is ColorAdjustments||c is Tonemapping||c is Bloom){c.active=false;EditorUtility.SetDirty(c);}
   if(old.TryGet<RelinkAtmosphere>(out var fog)){fog.sourceTonemap.Override(false);EditorUtility.SetDirty(fog);}
   EditorUtility.SetDirty(old);
  }
  var volume=UnityEngine.Object.FindObjectsOfType<Volume>().FirstOrDefault(v=>v.gameObject.scene==scene&&v.sharedProfile==profile);
  if(!volume){volume=new GameObject("弗尔卡·调色与后处理").AddComponent<Volume>();volume.isGlobal=true;volume.priority=10;volume.sharedProfile=profile;}
  var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/_RenderingProfiles/Relink/Relink-Renderer.asset");
  var feature=renderer.rendererFeatures.OfType<RelinkPostProcessingFeature>().FirstOrDefault();
  if(!feature){feature=ScriptableObject.CreateInstance<RelinkPostProcessingFeature>();feature.name="弗尔卡·独立调色与后处理";AssetDatabase.AddObjectToAsset(feature,renderer);renderer.rendererFeatures.Add(feature);}
  feature.sourceShader=Shader.Find("Hidden/GranblueStudy/PostProcessing");feature.SetActive(true);feature.Create();renderer.SetDirty();
  EditorUtility.SetDirty(feature);EditorUtility.SetDirty(renderer);EditorUtility.SetDirty(volume);EditorSceneManager.MarkSceneDirty(scene);
  AssetDatabase.SaveAssets();return profile;
 }
 public static void Defaults(VolumeProfile profile){
  var rows=Source();var post=Component<RelinkPostProcessing>(profile);
  post.enabledEffect.Override(true);post.tonemap.Override(true);post.grading.Override(1);post.exposure.Override(14);post.sourceUnit.Override(.04f);
  post.nearSettings.Override(new Vector4(Value(rows,"contrast_near_"),Value(rows,"hue_near_"),Value(rows,"saturation_near_"),Value(rows,"brightness_near_")));
  post.farSettings.Override(new Vector4(Value(rows,"contrast_far_"),Value(rows,"hue_far_"),Value(rows,"saturation_far_"),Value(rows,"brightness_far_")));
  post.distances.Override(new Vector4(Value(rows,"nearFadeStart_"),Value(rows,"nearFadeEnd_"),Value(rows,"farFadeStart_"),Value(rows,"farFadeEnd_")));
  post.affectSky.Override((bool)Row(rows,"isSkyCubeTarget_")["value"]);
  post.nearCurves.Override(Curves(rows,"near","近景"));post.farCurves.Override(Curves(rows,"far","远景"));
  var bloom=Component<Bloom>(profile);
  float intensity=(float)rows.First(x=>(string)x["type"]=="BloomParameter"&&(string)x["property"]=="intensity_")["value"];
  float threshold=(float)rows.First(x=>(string)x["type"]=="BloomParameter"&&(string)x["property"]=="threshold_")["value"];
  bloom.active=true;bloom.intensity.Override(intensity);bloom.threshold.Override(Mathf.LinearToGammaSpace(threshold*post.sourceUnit.value));bloom.highQualityFiltering.Override(true);bloom.scatter.Override(.7f);
  var vignette=Component<Vignette>(profile);vignette.intensity.Override(0);vignette.smoothness.Override(.5f);
  foreach(var c in profile.components)EditorUtility.SetDirty(c);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
 }
 static Texture2D Curves(JArray rows,string suffix,string label){
  var keys=new Vector4[3,4];string[] names={"Low","Middle","High"};
  for(int k=0;k<3;k++){string property="tonecurve"+names[k]+"_"+suffix+"_";var a=Row(rows,property)["source"][property];for(int ch=0;ch<4;ch++){var v=a[ch]["Element"].Values<float>().ToArray();keys[k,ch]=new Vector4(v[0],v[1],v[2],v[3]);}}
  var colors=new Color[1024];for(int i=0;i<colors.Length;i++){float x=i/1023f;for(int ch=0;ch<4;ch++){var a=keys[x<keys[1,ch].x?0:1,ch];var b=keys[x<keys[1,ch].x?1:2,ch];float t=Mathf.Clamp01((x-a.x)/(b.x-a.x)),u=1-t;colors[i][ch]=u*u*u*a.y+3*u*u*t*(a.y+a.w)+3*u*t*t*(b.y+b.z)+t*t*t*b.y;}}
  string path=Root+"/Rendering/弗尔卡·"+label+"调色曲线.asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
  if(!tex){tex=new Texture2D(1024,1,TextureFormat.RGBAFloat,false,true);AssetDatabase.CreateAsset(tex,path);}
  tex.name="弗尔卡·"+label+"原版调色曲线";tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;tex.SetPixels(colors);tex.Apply(false,false);EditorUtility.SetDirty(tex);return tex;
 }
 [MenuItem("碧蓝幻想/调色与后处理/建立或连接独立配置")]
 public static void Install(){EnsureInScene();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());}
}
}
