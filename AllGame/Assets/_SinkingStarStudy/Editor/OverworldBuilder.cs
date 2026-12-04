using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
namespace AllGame.SinkingStar.Editor {
 public static class OverworldBuilder {
  private const string Root="Assets/_SinkingStarStudy";
  public const string ScenePath=Root+"/Scenes/沉星之序·世界地图城门.unity";
  [Serializable] private class Map {public Item[] items;public Def[] materials;public Water water;}
  [Serializable] private class Item {public string mesh;public float[] p,q,s,tint,tintB,light;public int paint;public string[] mat;public int entityOffset;public bool actor;}
  [Serializable] private class Def {public string name,tex,layer,normal,normalB,mask,coverage,tintA,tintB,colMask,grid,sourceShader;public float[] colorA,colorB,world,mapping,blendParams,settings,gridParams,rough;public float metal;public int fx;public bool cutout;}
  [Serializable] private class Water{public string wave,caustic;public float[] @base,deep;public float fresnel;}
  private static Vector4 V4(float[] v){return new Vector4(v[0],v[1],v[2],v.Length>3?v[3]:1f);}
  private static Color Colour(float[] v)=>new Color(v[0],v[1],v[2],1f);
  private static void Bind(Material m,string slot,string source){if(!string.IsNullOrEmpty(source))m.SetTexture(slot,Texture(source+".png"));}
  private static Transform Group(string title,Transform parent){var t=new GameObject(title).transform;if(parent)t.SetParent(parent,false);return t;}
  private static Vector3 V(float[] a){return new Vector3(a[0],a[1],a[2]);}
  private static string Classify(Item t){
   string n=t.mesh.ToUpperInvariant();
   if(t.actor)return "人物";
   if(n.StartsWith("GAME_")||n.Contains("GAME_FENCE"))return "机关与道具";
   if(n.Contains("DOCK")||n.Contains("BRIDGE"))return "木桥与栈道";
   if(n.StartsWith("FOL")||n.Contains("TREE")||n.Contains("FLOWER"))return "植被";
   if(n.StartsWith("ARCH")||n.StartsWith("PROP")||n.StartsWith("STAT"))return "建筑与陈设";
   return "地形与装饰";
  }
  private static Texture2D Texture(string name){return string.IsNullOrEmpty(name)?null:AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+name);}
  private static Material Make(string file,Shader sh){string path=Root+"/Materials/"+file+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(sh);AssetDatabase.CreateAsset(mat,path);}mat.shader=sh;var so=new SerializedObject(mat);foreach(string k in new[]{"m_TexEnvs","m_Floats","m_Colors","m_Ints"}){var a=so.FindProperty("m_SavedProperties."+k);if(a!=null)a.ClearArray();}so.ApplyModifiedPropertiesWithoutUndo();mat.renderQueue=-1;return mat;}
  private static string Safe(string s){foreach(var c in Path.GetInvalidFileNameChars())s=s.Replace(c,'_');return s;}
  [MenuItem("工具/沉星之序/重新生成城门场景")]
  public static void Build(){
   var prev=SceneManager.GetActiveScene();
   if(prev.isDirty && prev.path==ScenePath)throw new InvalidOperationException("请先保存城门场景的编辑");
   bool single=prev.path==ScenePath || (string.IsNullOrEmpty(prev.path) && !prev.isDirty); if(single && SceneManager.sceneCount>1)throw new InvalidOperationException("请独立打开城门场景后再重新生成");
   var sc=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,single?NewSceneMode.Single:NewSceneMode.Additive);SceneManager.SetActiveScene(sc);
   var data=JsonUtility.FromJson<Map>(File.ReadAllText(Root+"/Data/Overworld.json"));var shader=Shader.Find("AllGame/SinkingStar/Overworld");
   if(!shader)throw new Exception("无法加载城门着色器");
   var paint=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Data/WorldPaint.sstable");var irradiance=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Data/WorldIrradiance.sstable");if(!paint||!irradiance)throw new Exception("未导入原版绘制或光照数据");
   var materials=new Dictionary<string,Def>();foreach(var def in data.materials)materials[def.name]=def;
   var built=new Dictionary<string,Material>();var meshes=new Dictionary<string,Mesh>();var groups=new Dictionary<string,Transform>();
   var root=Group("沉星之序 · 世界地图城门",null);var region=Group("原版地图 · overworld",root);
   foreach(var it in data.items){
    if(!meshes.TryGetValue(it.mesh,out var mesh)){mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/Meshes/"+it.mesh+".ssmesh");if(!mesh)throw new Exception("未导入网格："+it.mesh);meshes[it.mesh]=mesh;}
    string cat=Classify(it);if(!groups.TryGetValue(cat,out var gp)){gp=Group(cat,region);groups[cat]=gp;}
    var tf=Group(it.actor?"女王 · 当前站位":it.mesh,gp);tf.localPosition=V(it.p);tf.localRotation=new Quaternion(it.q[0],it.q[1],it.q[2],it.q[3]);tf.localScale=V(it.s);
    tf.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=tf.gameObject.AddComponent<MeshRenderer>();if(it.mesh=="Shape_QuadSphere_1_Med" && Vector3.Distance(tf.localPosition,new Vector3(2,0,-3))<.02f){renderer.enabled=false;tf.name="原版辅助球 · 不参与渲染";}var ms=new Material[it.mat.Length];
    for(int i=0;i<ms.Length;i++){var key=it.mat[i]+(it.actor?"_QueenPose":"");
     if(!built.TryGetValue(key,out var mat)){var d=materials[it.mat[i]];mat=Make(Safe(key),shader);
      Bind(mat,"_MainTex",d.tex);Bind(mat,"_Layer",d.layer);Bind(mat,"_NormalA",d.normal);Bind(mat,"_NormalB",d.normalB);
      Bind(mat,"_TintA",d.tintA);Bind(mat,"_TintB",d.tintB);Bind(mat,"_Coverage",d.coverage);Bind(mat,"_Mask",d.mask);Bind(mat,"_ColMask",d.colMask);Bind(mat,"_Grid",d.grid);
      mat.SetTexture("_Paint",paint);mat.SetTexture("_Irr",irradiance);mat.SetVector("_MatA",V4(d.colorA));mat.SetVector("_MatB",V4(d.colorB));mat.SetVector("_World",V4(d.world));mat.SetVector("_Params",V4(d.blendParams));mat.SetVector("_Mode",V4(d.settings));mat.SetVector("_Map",V4(d.mapping));mat.SetVector("_GridInfo",V4(d.gridParams));
      mat.SetVector("_Opt",new Vector4(d.cutout&&!string.IsNullOrEmpty(d.coverage)?1:0,string.IsNullOrEmpty(d.tintA)?0:1,string.IsNullOrEmpty(d.tintB)?0:1,string.IsNullOrEmpty(d.colMask)?0:1));mat.SetVector("_Surf",new Vector4(d.metal,d.rough[0],d.rough[1],d.fx));
      if(d.fx!=0){mat.renderQueue=3000;mat.SetFloat("_Src",5);mat.SetFloat("_Dst",1);mat.SetFloat("_Write",0);}else if(d.cutout)mat.renderQueue=2450;
      EditorUtility.SetDirty(mat);built[key]=mat;}ms[i]=mat;
    }renderer.sharedMaterials=ms;tf.gameObject.AddComponent<OverworldInstance>().SetSource(it.entityOffset,Colour(it.tint),Colour(it.tintB),it.paint,V4(it.light));
   }
   var sea=GameObject.CreatePrimitive(PrimitiveType.Plane);sea.name="水面 · 当前岸线";UnityEngine.Object.DestroyImmediate(sea.GetComponent<Collider>());sea.transform.SetParent(root,false);sea.transform.localPosition=new Vector3(0,-.12f,0);sea.transform.localScale=new Vector3(3.9f,1,2.9f);
   var wm=Make("水面",Shader.Find("AllGame/SinkingStar/Ocean"));Bind(wm,"_Wave",data.water.wave);Bind(wm,"_Caustic",data.water.caustic);wm.SetVector("_WaterBase",V4(data.water.@base));wm.SetVector("_WaterDeep",V4(data.water.deep));wm.SetFloat("_Fresnel",data.water.fresnel);EditorUtility.SetDirty(wm);sea.GetComponent<Renderer>().sharedMaterial=wm;sea.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   var lamp=Group("日光 · 城门庭院",root).gameObject.AddComponent<Light>();lamp.type=LightType.Directional;lamp.color=new Color(1,.93f,.84f);lamp.intensity=1.65f;lamp.shadows=LightShadows.Soft;lamp.shadowStrength=.80f;lamp.shadowBias=.035f;lamp.shadowNormalBias=.15f;lamp.transform.rotation=Quaternion.LookRotation(new Vector3(.62f,-1,.42f));RenderSettings.sun=lamp;RenderSettings.skybox=null;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.50f,.58f,.74f);RenderSettings.ambientEquatorColor=new Color(.43f,.46f,.52f);RenderSettings.ambientGroundColor=new Color(.31f,.29f,.32f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.55f,.64f,.73f);RenderSettings.fogStartDistance=35;RenderSettings.fogEndDistance=73;
   var vp=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(Root+"/Data/城门环境.asset");if(!vp){vp=ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();AssetDatabase.CreateAsset(vp,Root+"/Data/城门环境.asset");var bloom=vp.Add<Bloom>(true);bloom.threshold.Override(1.15f);bloom.intensity.Override(.21f);AssetDatabase.AddObjectToAsset(bloom,vp);EditorUtility.SetDirty(vp);}
   var volume=Group("城门环境 · 泛光",root).gameObject.AddComponent<UnityEngine.Rendering.Volume>();volume.isGlobal=true;volume.sharedProfile=vp;
   var go=new GameObject("城门镜头");go.transform.SetParent(root,false);var cam=go.AddComponent<Camera>();cam.tag="MainCamera";cam.fieldOfView=28.427774f;cam.nearClipPlane=.1f;cam.farClipPlane=110;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;cam.allowHDR=true;cam.allowMSAA=false;
   go.transform.rotation=Quaternion.Euler(67.26159f,0,0);var focus=new Vector3(-.0304064f,0,-.4701428f);go.transform.position=focus-go.transform.forward*27.95894f;
   var urp=cam.GetUniversalAdditionalCameraData();urp.renderPostProcessing=true;urp.renderShadows=true;urp.requiresDepthTexture=true;go.AddComponent<OverworldView>();
   if(!EditorSceneManager.SaveScene(sc,ScenePath))throw new IOException("保存城门场景失败");
   AssetDatabase.SaveAssets();if(prev.IsValid() && prev.isLoaded && !prev.isDirty && prev!=sc)EditorSceneManager.CloseScene(prev,true);
   if(SceneView.lastActiveSceneView){SceneView.lastActiveSceneView.LookAt(focus,go.transform.rotation,11f,false,true);}
   Debug.Log($"沉星之序：保存 {data.items.Length} 个实例，{meshes.Count} 种原版网格。");
  }
 }
}
