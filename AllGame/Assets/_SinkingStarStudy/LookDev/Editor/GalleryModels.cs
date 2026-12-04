using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace AllGame.SinkingStar.Editor {
public static partial class SinkingStarGallery {
 const string ModelFolder=Folder+"/Models/",Shelf="实物模型 · 荷花与岩石";
 [Serializable] class Part{public string name,src,@base,normal,mask,opacity;public float[] a,b;public int mc,oc;}
 [Serializable] class Exhibit{public string label,family,mesh;public Part[] parts;}
 [Serializable] class Props{public Exhibit[] models;}
 static void BuildModels(Transform root,Transform area){
  var sh=Shader.Find("AllGame/SinkingStar/LookDev/Model");if(!sh||ShaderUtil.ShaderHasError(sh))throw new InvalidDataException("模型着色器未通过编译");
  var items=JsonUtility.FromJson<Props>(File.ReadAllText(ModelFolder+"Models.json")).models;
  var signs=Page("实物中文名",AssetDatabase.LoadAssetAtPath<Texture2D>(ModelFolder+"模型铭牌.png"),true);
  var neutral=Asset("模型底座",()=>new Material(sh));neutral.SetVector("_CA",new Vector4(.055f,.09f,.10f,1));EditorUtility.SetDirty(neutral);
  var shelf=Group(Shelf,root);shelf.localPosition=new Vector3(5.6f,0,32);
  for(int i=0;i<items.Length;i++){
   var it=items[i];var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(ModelFolder+it.mesh+".ssmesh");if(!mesh||mesh.subMeshCount!=it.parts.Length)throw new InvalidDataException(it.mesh);
   var mats=it.parts.Select(p=>{var m=Asset("实物 "+it.mesh+" "+p.name,()=>new Material(sh));m.shader=sh;
    void Bind(string slot,string path){var tx=string.IsNullOrEmpty(path)?null:AssetDatabase.LoadAssetAtPath<Texture2D>(ModelFolder+path);if(!string.IsNullOrEmpty(path)&&!tx)throw new IOException(path);m.SetTexture(slot,tx);}
    Bind("_Base",p.@base);Bind("_N",p.normal);Bind("_Mask",p.mask);Bind("_O",p.opacity);
    m.SetVector("_CA",Col(p.a));m.SetVector("_CB",Col(p.b));m.SetVector("_Info",new Vector4(string.IsNullOrEmpty(p.normal)?0:1,string.IsNullOrEmpty(p.mask)?0:1,string.IsNullOrEmpty(p.opacity)?0:1,p.oc));m.SetFloat("_MC",p.mc);EditorUtility.SetDirty(m);return m;
   }).ToArray();
   void Place(Transform parent,string name,Vector3 at,float extent){
    var t=Group(name,parent);var b=mesh.bounds;float scale=extent/Mathf.Max(b.size.x,b.size.y,b.size.z);
    t.localScale=Vector3.one*scale;t.localPosition=at-new Vector3(b.center.x,b.min.y,b.center.z)*scale;
    t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=mats;
   }
   var item=Group(it.label,shelf);item.localPosition=new Vector3((i%4-1.5f)*4.4f,0,(1-i/4)*4.8f);
   var stand=GameObject.CreatePrimitive(PrimitiveType.Cylinder);stand.name="展座";stand.layer=Layer;UnityEngine.Object.DestroyImmediate(stand.GetComponent<Collider>());stand.transform.SetParent(item,false);stand.transform.localPosition=Vector3.up*.09f;stand.transform.localScale=new Vector3(3f,.09f,3f);stand.GetComponent<MeshRenderer>().sharedMaterial=neutral;
   Place(item,it.mesh,Vector3.up*.18f,2.48f);
   var sign=Quad("模型铭牌 "+i,new Vector4(.5f,.125f,(i%2)*.5f,1-(i/2+1)*.125f));
   Plane(item,"名称",sign,signs,0,-1.86f,3.0f,.75f);
   var card=area.Find(it.family);if(!card)throw new InvalidDataException(it.family);var models=card.Find("原版模型");if(!models)models=Group("原版模型",card);
   Place(models,it.mesh,new Vector3(-3.78f,.01f,-.15f),2.1f);card.Find("效果").gameObject.SetActive(false);
  }
  AssetDatabase.SaveAssetIfDirty(library);
 }
 [MenuItem("工具/沉星之序/查看荷花与石头模型")]
 public static void ShowModels(){
  var sc=SceneManager.GetSceneByPath(PathName);if(!sc.isLoaded)sc=EditorSceneManager.OpenScene(PathName,OpenSceneMode.Additive);
  var root=sc.GetRootGameObjects().First(g=>g.transform.Find(Shelf)).transform;var shelf=root.Find(Shelf);
  var pivot=shelf.position+new Vector3(0,.55f,-.15f);var rot=Quaternion.Euler(56,0,0);
  var cam=root.GetComponentInChildren<Camera>();cam.transform.rotation=rot;cam.transform.position=pivot-rot*Vector3.forward*28;cam.orthographicSize=6.75f;
  var sv=SceneView.lastActiveSceneView;if(sv){sv.LookAt(pivot,rot,11.3f,true,true);sv.Repaint();}
 }
}
}

