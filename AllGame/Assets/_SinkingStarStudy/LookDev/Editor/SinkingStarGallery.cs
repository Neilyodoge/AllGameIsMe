using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace AllGame.SinkingStar.Editor {
public static partial class SinkingStarGallery {
 public const string Folder="Assets/_SinkingStarStudy/LookDev", PathName="Assets/_SinkingStarStudy/Scenes/沉星之序·材质展厅.unity", Library=Folder+"/展品资源.asset";
 public static readonly string[] RawGroups={"基础色","法线","遮罩与通道","区域染色","水面与特效","其他纹理"}, MatGroups={"地形与岩石","建筑与铺装","植被","道具与其他","水面与特效"};
 [Serializable] public class Raw {public string name,group,family,example;public int width,height,page,slot,refs,fmt;}
 [Serializable] public class Sample {public string name,group,shader;public int a,b,n,nB,tint,tintB,mask,opacity,refs;public float[] color,colorB;public bool cut;public float metal,rough0,rough1;}
 [Serializable] public class Catalog {public Raw[] raw;public Sample[] samples;}
 public static Catalog Read()=>JsonUtility.FromJson<Catalog>(File.ReadAllText(Folder+"/Catalogue.json"));
 public static Vector4 Rect(int i)=>new Vector4(248f/2048,248f/2048,(i%8*256+4)/2048f,1-(i/8*256+252)/2048f);
 [Serializable] public class Family {public string key,label;public int[] variants,maps;}
 [Serializable] public class Look {public float[] ea,eb,uv;public float scale,strength,paint;public int mix,cm,mc,cc;public string reason;}
 [Serializable] public class Plan {public Family[] families;public Look[] looks;}
 public static Plan ReadPlan()=>JsonUtility.FromJson<Plan>(File.ReadAllText(Folder+"/Families.json"));
 public static Vector3 Home(Transform r)=>r.position+new Vector3(5.6f,0,-4.15f);
 public static float SlotX(int i)=>-1.45f+1.86f*i;
 static Dictionary<string,UnityEngine.Object> assets;
 static Material library;
 static Shader rawSh,litSh;
 const int Layer=26;
 static T Asset<T>(string id,Func<T> make) where T:UnityEngine.Object {
  if(assets.TryGetValue(id,out var o))return (T)o;
  T a=make(); a.name=id;AssetDatabase.AddObjectToAsset(a,library);assets[id]=a;return a;
 }
 static Material Page(string key,Texture2D tex,bool sign=false){
  if(!tex)throw new InvalidDataException("缺少贴图 "+key);
  var m=Asset(key,()=>new Material(rawSh));m.shader=rawSh;m.SetTexture("_Page",tex);m.SetFloat("_Sign",sign?1:0);EditorUtility.SetDirty(m);return m;
 }
 static Mesh Quad(string key,Vector4 r)=>Asset(key,()=>{
  var m=new Mesh();m.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};
  m.normals=Enumerable.Repeat(Vector3.up,4).ToArray();m.uv=new[]{new Vector2(r.z,r.w),new Vector2(r.z,r.w+r.y),new Vector2(r.z+r.x,r.w+r.y),new Vector2(r.z+r.x,r.w)};m.triangles=new[]{0,1,2,0,2,3};m.RecalculateBounds();return m;
 });
 static Transform Group(string name,Transform p){
  var go=new GameObject(name);go.layer=Layer;if(p)go.transform.SetParent(p,false);return go.transform;
 }
 static Transform Plane(Transform p,string name,Mesh mesh,Material mat,float x,float z,float sx,float sz,float y=0){
  var t=Group(name,p);t.localPosition=new Vector3(x,y,z);t.localScale=new Vector3(sx,1,sz);
  t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;return t;
 }
 static Vector4 Col(float[] c)=>new Vector4(c[0],c[1],c[2],1);
 public static void Aim(Camera c,Vector3 center,float size){c.orthographic=true;c.orthographicSize=size;c.transform.rotation=Quaternion.Euler(86,0,0);c.transform.position=center-c.transform.forward*25;}
 public static void Frame(Vector3 center,float size){
  var sv=SceneView.lastActiveSceneView;if(!sv)return;
  float aspect=Mathf.Max(.35f,sv.position.width/Mathf.Max(1,sv.position.height-30));sv.LookAt(center,Quaternion.Euler(86,0,0),size*Mathf.Max(1.78f,aspect),true,true);sv.Repaint();
 }
 [MenuItem("工具/沉星之序/重新生成材质展厅")]
 public static void Build(){
  var existing=SceneManager.GetSceneByPath(PathName);if(existing.IsValid() && existing.isLoaded && existing.isDirty)throw new InvalidOperationException("请先保存展厅内的编辑。");
  var c=Read();var plan=ReadPlan();rawSh=Shader.Find("AllGame/SinkingStar/LookDev/Raw");litSh=Shader.Find("AllGame/SinkingStar/LookDev/Surface");
  if(!rawSh||!litSh||ShaderUtil.ShaderHasError(rawSh)||ShaderUtil.ShaderHasError(litSh))throw new InvalidDataException("展厅着色器未编译通过");
  var pages=Enumerable.Range(0,c.raw.Max(r=>r.page)+1).Select(i=>AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Atlases/Page"+i.ToString("D3")+".png")).ToArray();
  library=AssetDatabase.LoadAssetAtPath<Material>(Library);if(!library){library=new Material(rawSh);AssetDatabase.CreateAsset(library,Library);}
  assets=AssetDatabase.LoadAllAssetsAtPath(Library).Where(x=>x&&x!=library).ToDictionary(x=>x.name);
  var pm=pages.Select((t,i)=>Page("图集 "+i.ToString("D3"),t)).ToArray();var meshes=Enumerable.Range(0,64).Select(i=>Quad("贴图平面 "+i,Rect(i))).ToArray();
  var full=Quad("标准平面",new Vector4(1,1,0,0));var surf=new Material[c.samples.Length];
  for(int i=0;i<surf.Length;i++){var s=c.samples[i];var m=Asset("样片 "+s.name,()=>new Material(litSh));m.shader=litSh;
   void Bind(string slot,int idx){m.SetTexture(slot,idx<0?null:pages[c.raw[idx].page]);m.SetVector(slot+"R",idx<0?new Vector4(1,1,0,0):Rect(c.raw[idx].slot));}
   Bind("_A",s.a);Bind("_B",s.b);Bind("_N",s.n);Bind("_NB",s.nB);Bind("_T",s.tint);Bind("_TB",s.tintB);Bind("_O",s.opacity);
   var look=plan.looks[i];Bind("_M",look.mix);Bind("_C",look.cm);
   m.SetFloat("_VertexMix",look.paint);m.SetFloat("_OnlyB",s.a<0&&s.b>=0?1:0);m.SetVector("_EA",Col(look.ea));m.SetVector("_EB",Col(look.eb));m.SetVector("_TintUV",new Vector4(look.uv[0],look.uv[1],look.scale,look.scale));
   m.SetVector("_BlendInfo",new Vector4(look.mc,look.cc,look.strength,look.mix>=0?1:0));m.SetFloat("_HasColorMask",look.cm>=0?1:0);
   m.SetVector("_CA",Col(s.color));m.SetVector("_CB",Col(s.colorB));m.SetVector("_Flags",new Vector4(s.b>=0?1:0,s.n>=0?1:0,s.nB>=0?1:0,s.cut&&s.opacity>=0?1:0));m.SetVector("_Response",new Vector4(s.metal,s.rough0,s.rough1,0));EditorUtility.SetDirty(m);surf[i]=m;
  }
  var namePages=Enumerable.Range(0,(plan.families.Length+63)/64).Select(i=>Page("材质名 "+i,AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/FamilySigns/Names"+i.ToString("D3")+".png"),true)).ToArray();
  var rolePage=Page("通道名",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/FamilySigns/Roles000.png"),true);
  var nameMesh=Enumerable.Range(0,64).Select(i=>Quad("材质铭牌 "+i,new Vector4(.5f,1f/32,(i%2)*.5f,1-(i/2+1)/32f))).ToArray();
  var roleMesh=Enumerable.Range(0,8).Select(i=>Quad("通道铭牌 "+i,new Vector4(256f/2048,1f/32,(i%2)*.5f,1-(i/2+1)/32f))).ToArray();
  AssetDatabase.SaveAssetIfDirty(library);AssetDatabase.ImportAsset(Library);
  var sc=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(sc);
  var root=Group("沉星之序 · 材质展厅",null);root.position=new Vector3(1300,0,1300);var area=Group("连续材质展区",root);
  void rawPlane(Transform p,int i,float x,float z,float side){var v=c.raw[i];float den=Math.Max(v.width,v.height);Plane(p,v.name,meshes[v.slot],pm[v.page],x,z,side*v.width/den,side*v.height/den);}
  for(int i=0;i<plan.families.Length;i++){
   var f=plan.families[i];var card=Group(f.key,area);int block=i/4;
   card.localPosition=new Vector3((2*(block%5)+i%2)*11.2f,0,-(2*(block/5)+i%4/2)*4.1f);
   Plane(card,"材质名",nameMesh[i%64],namePages[i/64],0,1.48f,10,.625f);
   var hero=Group("效果",card);if(f.variants.Length>0){int j=f.variants[0];Plane(hero,c.samples[j].name,full,surf[j],-3.78f,-.15f,2.38f,2.38f);}
   else rawPlane(hero,f.maps[0],-3.78f,-.15f,2.38f);
   Plane(card,"效果说明",roleMesh[f.variants.Length>0?0:1],rolePage,-3.78f,-1.58f,1.8f,.45f);
   var inputs=Group("关联贴图",card);
   for(int k=0;k<f.maps.Length;k++){
    int idx=f.maps[k];var r=c.raw[idx];int role=r.group=="基础色"?2:r.group=="法线"?4:r.group=="遮罩与通道"?3:r.group=="区域染色"?5:r.group=="水面与特效"?6:7;
    var slot=Group(idx.ToString(),inputs);slot.localPosition=new Vector3(SlotX(k%4),0,0);
    if(f.variants.Length>0){var lk=plan.looks[f.variants[0]];if(lk.mix==idx||lk.cm==idx)role=3;}
    rawPlane(slot,idx,0,-.15f,1.63f);Plane(slot,"通道说明",roleMesh[role],rolePage,0,-1.58f,1.8f,.45f);slot.gameObject.SetActive(k<4);
   }
  }
  BuildModels(root,area);
  var cam=Group("展厅镜头",root).gameObject.AddComponent<Camera>();cam.depth=30;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.047f,.064f,.077f);cam.cullingMask=1<<Layer;cam.nearClipPlane=.1f;cam.farClipPlane=85;cam.allowHDR=false;cam.allowMSAA=false;
  var urp=cam.GetUniversalAdditionalCameraData();urp.renderPostProcessing=false;urp.renderShadows=false;urp.volumeLayerMask=0;Aim(cam,Home(root),6.65f);
  if(existing.IsValid() && existing.isLoaded && !existing.isDirty)EditorSceneManager.CloseScene(existing,true);
  if(!EditorSceneManager.SaveScene(sc,PathName))throw new IOException("展厅保存失败");Frame(Home(root),6.65f);Shader.SetGlobalFloat("_SSLookdevCh",0);
  Debug.Log($"展厅已保存：{c.raw.Length} 张原图、{c.samples.Length} 组材质，1 个展区、{plan.families.Length} 个材质组。");
 }
}
}
