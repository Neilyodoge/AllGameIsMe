using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GranblueStudy {
public static class RelinkFolcaRendering {
 const string ProfilePath="Assets/_GranblueFantasyRelinkStudy/Rendering/弗尔卡·独立后期.asset";
 [MenuItem("碧蓝幻想/对照/应用弗尔卡原版雾与日照")]
 public static void Apply(){
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(scene.path!=RelinkFolcaBuilder.ScenePath)throw new InvalidOperationException("请先打开弗尔卡主城。");
  if(EditorApplication.isPlaying)throw new InvalidOperationException("请在编辑模式应用。");
  var sun=RenderSettings.sun;
  if(!sun)throw new InvalidOperationException("缺少原版主光。");
  Undo.RecordObject(sun.transform,"修正弗尔卡日照方向");
  // Source light vector points towards the sun; Unity forward is ray travel direction.
  // Horizontal conversion verified against Gran's cast shadow in the Steam capture.
  sun.transform.rotation=Quaternion.Euler(30.4f,100,0);
  ConfigureProfile();RenderSettings.fog=false;
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  AssetDatabase.SaveAssets();EditorApplication.QueuePlayerLoopUpdate();SceneView.RepaintAll();
 }
 public static void ConfigureProfile(){
  var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
  if(!profile)throw new InvalidOperationException("缺少弗尔卡后期配置。");
  if(!profile.TryGet<RelinkAtmosphere>(out var atmosphere)){
   atmosphere=profile.Add<RelinkAtmosphere>(true);AssetDatabase.AddObjectToAsset(atmosphere,profile);
  }
  atmosphere.enableSourcePass.Override(true);
  // Fixed calibration at the preserved Game camera after switching from sky SH to local IBL.
  atmosphere.exposureScale.Override(14);
  atmosphere.lightUnitScale.Override(.33f);
  if(profile.TryGet<ColorAdjustments>(out var color)){color.contrast.Override(0);color.saturation.Override(0);color.postExposure.Override(0);EditorUtility.SetDirty(color);}
  if(profile.TryGet<Tonemapping>(out var tone)){tone.mode.Override(TonemappingMode.None);EditorUtility.SetDirty(tone);}
  var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/_RenderingProfiles/Relink/Relink-Renderer.asset");
  var feature=renderer.rendererFeatures.OfType<RelinkAtmosphereFeature>().FirstOrDefault();
  if(!feature){feature=ScriptableObject.CreateInstance<RelinkAtmosphereFeature>();feature.name="原版雾与色调";AssetDatabase.AddObjectToAsset(feature,renderer);renderer.rendererFeatures.Add(feature);}
  feature.sourceShader=Shader.Find("Hidden/GranblueStudy/SourceAtmosphere");feature.SetActive(true);feature.Create();renderer.SetDirty();
  EditorUtility.SetDirty(feature);EditorUtility.SetDirty(renderer);EditorUtility.SetDirty(atmosphere);EditorUtility.SetDirty(profile);
  RelinkPostProcessingSetup.EnsureInScene();
 }
}
}
