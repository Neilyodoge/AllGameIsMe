using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GranblueStudy {
public static class RelinkGrassBuilder {
 const string Root="Assets/_GranblueFantasyRelinkStudy";
 public const string DataPath=Root+"/Rendering/弗尔卡·原版草地实例.asset";
 static Vector3 V3(JToken a)=>new Vector3((float)a[0],(float)a[1],(float)a[2]);
 static Vector4 V4(JToken a)=>new Vector4((float)a[0],(float)a[1],(float)a[2],(float)a[3]);
 static void Save(UnityEngine.Object obj,string path){var old=AssetDatabase.LoadMainAssetAtPath(path);if(old){EditorUtility.CopySerialized(obj,old);UnityEngine.Object.DestroyImmediate(obj);}else AssetDatabase.CreateAsset(obj,path);}
 [MenuItem("碧蓝幻想/植被/恢复原版弗尔卡草地")]
 public static void Apply(){
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(scene.path!=RelinkFolcaBuilder.ScenePath||EditorApplication.isPlaying)throw new InvalidOperationException("请在编辑模式打开弗尔卡主城。");
  var source=JObject.Parse(File.ReadAllText(Root+"/Documentation/Folca/grass_instances.json"));
  string folder=Root+"/Art/Grass";Directory.CreateDirectory(folder);
  var meshes=new Dictionary<string,Mesh>();
  foreach(var pair in (JObject)source["meshStreams"]){
   var d=pair.Value;var mesh=new Mesh{name=pair.Key+"·原版草叶"};
   mesh.vertices=d["positions"].Select(x=>{var p=V3(x);p.x=-p.x;return p;}).ToArray();
   mesh.normals=d["normals"].Select(x=>{var n=V3(x);n.x=-n.x;return n;}).ToArray();
   mesh.tangents=d["tangents"].Select(x=>{var t=V4(x);t.x=-t.x;t.w=-t.w;return t;}).ToArray();
   mesh.uv=d["uv0"].Select(x=>new Vector2((float)x[0],(float)x[1])).ToArray();
   mesh.uv2=d["uv1"].Select(x=>new Vector2((float)x[0],(float)x[1])).ToArray();
   mesh.colors32=d["colors"].Select(x=>new Color32((byte)x[0],(byte)x[1],(byte)x[2],(byte)x[3])).ToArray();
   mesh.triangles=d["indices"].Values<int>().ToArray();mesh.RecalculateBounds();mesh.bounds=new Bounds(mesh.bounds.center,mesh.bounds.size+Vector3.one*.2f);
   string path=folder+"/"+pair.Key+".asset";Save(mesh,path);meshes[pair.Key]=AssetDatabase.LoadAssetAtPath<Mesh>(path);
  }
  string windPath=folder+"/wind_foliage_velocity1_00_mmmx_r.png";
  var windImporter=(TextureImporter)AssetImporter.GetAtPath(windPath);windImporter.sRGBTexture=false;windImporter.wrapMode=TextureWrapMode.Repeat;windImporter.mipmapEnabled=true;windImporter.SaveAndReimport();
  var wind=AssetDatabase.LoadAssetAtPath<Texture2D>(windPath);var data=ScriptableObject.CreateInstance<RelinkGrassData>();data.name="弗尔卡·原版草地实例";data.sourceFile=(string)source["source"];data.sourceSha256=(string)source["sha256"];
  var batches=new List<RelinkGrassData.Batch>();var mirror=Matrix4x4.Scale(new Vector3(-1,1,1));int count=0,groupIndex=0;
  foreach(var g in source["groups"]){
   if(!(bool)g["active"]){data.disabledSourceInstances+=g["instances"].Count();continue;}
   var p=g["parameters"];var material=new Material(Shader.Find("GranblueStudy/SourceGrass")){name="原版草地·"+(string)g["name"],enableInstancing=true};
   material.SetVector("_RootColor",V4(p["RootColor"]));material.SetVector("_FarColor",V4(p["FarBrightness"]));material.SetVector("_WaveColor",V4(p["WaveColor"]));material.SetVector("_WindParams",new Vector4((float)p["IdlingSpeed"],(float)p["IdlingStrength"],(float)p["WaveStrength"],(float)p["WaveSpeed"]));material.SetTexture("_WindTexture",wind);
   string matPath=folder+"/弗尔卡·原版草地"+groupIndex+++".mat";Save(material,matPath);material=AssetDatabase.LoadAssetAtPath<Material>(matPath);
   var world=new Matrix4x4();for(int c=0;c<4;c++)for(int r=0;r<4;r++)world[r,c]=(float)g["worldMatrix"][c*4+r];world=mirror*world*mirror;
   // Spatial cells keep culling local. Every authored instance remains in the data.
   var cells=g["instances"].GroupBy(x=>(string)x["model"]+"/"+Mathf.FloorToInt((float)x["position"][0]/12)+"/"+Mathf.FloorToInt((float)x["position"][2]/12));
   foreach(var cell in cells){var rows=cell.ToArray();for(int offset=0;offset<rows.Length;offset+=256){
    var block=rows.Skip(offset).Take(256).ToArray();string model=(string)block[0]["model"];var mesh=meshes[model];var b=new RelinkGrassData.Batch{sourceGroup=(string)g["uuid"],model=model,mesh=mesh,material=material,matrices=new Matrix4x4[block.Length],colors=new Vector4[block.Length],paintColors=new Vector4[block.Length],sourceIndices=new int[block.Length]};
    for(int i=0;i<block.Length;i++){
     var row=block[i];var pos=V3(row["position"]);pos.x=-pos.x;var rot=V3(row["rotation"])*Mathf.Rad2Deg;
     var q=Quaternion.AngleAxis(-rot.z,Vector3.forward)*Quaternion.AngleAxis(-rot.y,Vector3.up)*Quaternion.AngleAxis(rot.x,Vector3.right);
     b.matrices[i]=world*Matrix4x4.TRS(pos,q,V3(row["scale"]));b.colors[i]=V4(row["color"]);b.paintColors[i]=V4(row["paintColor"]);b.sourceIndices[i]=(int)row["index"];
     var m=b.matrices[i];var center=m.MultiplyPoint3x4(mesh.bounds.center);var e=mesh.bounds.extents;
     var ext=m.MultiplyVector(new Vector3(e.x,0,0));var ey=m.MultiplyVector(new Vector3(0,e.y,0));var ez=m.MultiplyVector(new Vector3(0,0,e.z));ext=new Vector3(Mathf.Abs(ext.x)+Mathf.Abs(ey.x)+Mathf.Abs(ez.x),Mathf.Abs(ext.y)+Mathf.Abs(ey.y)+Mathf.Abs(ez.y),Mathf.Abs(ext.z)+Mathf.Abs(ey.z)+Mathf.Abs(ez.z));var bounds=new Bounds(center,ext*2);
     if(i==0)b.bounds=bounds;else b.bounds.Encapsulate(bounds);count++;
    }batches.Add(b);
   }}
  }
  data.batches=batches.ToArray();Save(data,DataPath);data=AssetDatabase.LoadAssetAtPath<RelinkGrassData>(DataPath);
  var grass=UnityEngine.Object.FindObjectsOfType<RelinkGrassRenderer>().FirstOrDefault(x=>x.gameObject.scene==scene);
  if(!grass)grass=new GameObject("弗尔卡·原版草地（8509 个源实例）").AddComponent<RelinkGrassRenderer>();grass.data=data;grass.Rebuild();EditorUtility.SetDirty(grass);
  var prefabRoot=Root+"/Prefabs/Grass";Directory.CreateDirectory(prefabRoot);
  foreach(var pair in meshes){
   var sample=batches.First(b=>b.model==pair.Key);var material=new Material(sample.material){name=pair.Key+"·原版样本草色"};material.SetVector("_GrassColor",sample.colors[0]);material.SetVector("_PaintColor",sample.paintColors[0]);
   string matPath=folder+"/"+pair.Key+"·样本.mat";Save(material,matPath);
   var go=new GameObject(pair.Key+"·原版草丛");go.AddComponent<MeshFilter>().sharedMesh=pair.Value;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(matPath);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;PrefabUtility.SaveAsPrefabAsset(go,prefabRoot+"/"+pair.Key+".prefab");UnityEngine.Object.DestroyImmediate(go);
  }
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);EditorApplication.QueuePlayerLoopUpdate();SceneView.RepaintAll();
  Directory.CreateDirectory("Logs/Granblue");File.WriteAllText("Logs/Granblue/folca_grass_build.json",new JObject{{"instances",count},{"disabledSourceInstances",data.disabledSourceInstances},{"species",meshes.Count},{"batches",batches.Count},{"source",data.sourceFile},{"sha256",data.sourceSha256},{"sourceGeometry",true},{"sourceColorsAndWindRuntimeMapping","partial; source CPU GPU packing not captured"}}.ToString());
 }
}
}
