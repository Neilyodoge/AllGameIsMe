using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class DiscoRoomImporter
{
 public const string Root="Assets/_DiscoElysiumStudy", ScenePath=Root+"/Scenes/极乐迪斯科·褴褛飞旋客房.unity", ActorPath=Root+"/Prefabs/哈里·杜博阿.prefab";
 private const string Work="Reconstruction/DiscoElysium/Work/";
 [Serializable] private class Node {public int id,parent,category; public string name,bedroomState; public bool active;public float[] p,q,s;}
 [Serializable] private class Draw {public int node,root;public string mesh;public string[] materials;public int[] bones;public bool enabled;}
 [Serializable] private class Geo {public string key,name;}
 [Serializable] private class Mat {public string key,name,texture,light,emission,normal;public float mode;public bool paint; public bool @double;public float[] color,scale,offset;}
 [Serializable] private class Lamp {public int node,type;public bool enabled;public float intensity,range,angle;public float[] color;}
 [Serializable] private class Col {public int node;public string mesh;public bool enabled;}
 [Serializable] private class Human {public string name,bone;}
 [Serializable] private class Rig {public Human[] human;public Node[] skeleton;}
 [Serializable] private class Pose {public float t;public float[] p,q,m;}
 [Serializable] private class Motion {public string name;public Pose[] frames;}
 [Serializable] private class Lens {public int node;public float size;public float[] rotation;}
 [Serializable] private class Fan {public int node; public float speed;}
 [Serializable] private class Data {public Fan fan;public Node[] nodes;public Draw[] draws;public Lamp[] lights;public Col[] colliders;public Geo[] meshes;public Mat[] mats;public Draw actor;public Rig avatar;public Motion clip;public Lens camera;}
 private static Vector3 V(float[] x)=>new Vector3(x[0],x[1],x[2]);
 private static Quaternion Q(float[] x)=>new Quaternion(x[0],x[1],x[2],x[3]).normalized;
 private static Color C(float[] x)=>new Color(x[0],x[1],x[2],1);
 private static T Store<T>(T t,string path) where T:Object
 {
  var old=AssetDatabase.LoadAssetAtPath<T>(path);
  if(old==null){AssetDatabase.CreateAsset(t,path);return t;}
  EditorUtility.CopySerialized(t,old);Object.DestroyImmediate(t);EditorUtility.SetDirty(old);return old;
 }
 private static Mesh MakeMesh(Geo geo)
 {
  using(var r=new BinaryReader(File.OpenRead(Work+geo.key+".mesh"))){
   int nv=r.ReadInt32(),ns=r.ReadInt32(),nb=r.ReadInt32();
   Vector3[] Vec3(){var v=new Vector3[nv];for(int i=0;i<nv;i++)v[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());return v;}
   var m=new Mesh{name=geo.name,indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16};
   m.vertices=Vec3();var normals=Vec3();m.normals=normals;var uv=new Vector2[nv];
   for(int i=0;i<nv;i++)uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());m.uv=uv;
   m.subMeshCount=ns;for(int j=0;j<ns;j++){var ids=new int[r.ReadInt32()];for(int k=0;k<ids.Length;k++)ids[k]=r.ReadInt32();m.SetTriangles(ids,j,false);}
   if(nb>0){var bind=new Matrix4x4[nb];for(int j=0;j<nb;j++)for(int row=0;row<4;row++)for(int col=0;col<4;col++)bind[j][row,col]=r.ReadSingle();
    var bw=new BoneWeight[nv];for(int j=0;j<nv;j++){bw[j].boneIndex0=r.ReadInt32();bw[j].boneIndex1=r.ReadInt32();bw[j].boneIndex2=r.ReadInt32();bw[j].boneIndex3=r.ReadInt32();}
    for(int j=0;j<nv;j++){bw[j].weight0=r.ReadSingle();bw[j].weight1=r.ReadSingle();bw[j].weight2=r.ReadSingle();bw[j].weight3=r.ReadSingle();}m.bindposes=bind;m.boneWeights=bw;}
   if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(geo.key);
   m.RecalculateBounds();if(normals.All(n=>n.sqrMagnitude<.001f))m.RecalculateNormals();m.RecalculateTangents();
   return Store(m,Root+"/Art/Meshes/"+geo.key+".asset");
  }
 }
 private static Texture2D DataTexture(string path,bool height){
  var im=AssetImporter.GetAtPath(path) as TextureImporter;if(!im)throw new FileNotFoundException(path);
  int size=height?4096:2048;
  if(im.sRGBTexture||im.wrapMode!=TextureWrapMode.Clamp||im.mipmapEnabled==height||im.maxTextureSize!=size||im.textureCompression!=TextureImporterCompression.Uncompressed){
   im.sRGBTexture=false;im.wrapMode=TextureWrapMode.Clamp;im.maxTextureSize=size;im.mipmapEnabled=!height;
   im.textureCompression=TextureImporterCompression.Uncompressed;im.filterMode=height?FilterMode.Point:FilterMode.Bilinear;im.SaveAndReimport();}
  return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 }
 private static Material MakeMaterial(Mat x)
 {
  var shader=Shader.Find(x.paint?"DiscoStudy/原画底层":"Universal Render Pipeline/Lit");if(!shader||!shader.isSupported)throw new Exception(x.name+" shader");
  var m=new Material(shader){name=x.name};
  if(!string.IsNullOrEmpty(x.texture)){
   var t=AssetDatabase.LoadAssetAtPath<Texture2D>(x.texture);if(!t)throw new Exception("贴图未导入："+x.texture);m.SetTexture("_BaseMap",t);
   if(!x.paint){m.SetTextureScale("_BaseMap",new Vector2(x.scale[0],x.scale[1]));m.SetTextureOffset("_BaseMap",new Vector2(x.offset[0],x.offset[1]));}}
  if(x.paint){
   m.SetTexture("_PackedHeight",DataTexture(x.texture.Replace("_C.png","_N.png"),true));
   m.SetTexture("_Occlusion",DataTexture(x.texture.Replace("_C.png","_O.png"),false));m.SetTexture("_Field",DataTexture(x.light,false));
   var grad=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Art/Textures/ShadowGradient2Morning.png");if(!grad)throw new FileNotFoundException("原版清晨色带");m.SetTexture("_Gradient",grad);
  }else{
   m.SetColor("_BaseColor",C(x.color));m.SetFloat("_Smoothness",.19f);m.SetFloat("_Cull",x.@double?0:2);
   if(x.mode==1){m.SetFloat("_AlphaClip",1);m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;}
   if(x.mode>=2){m.SetFloat("_Surface",1);m.SetOverrideTag("RenderType","Transparent");m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.SetShaderPassEnabled("ShadowCaster",false);m.renderQueue=3000;
    if(x.name.StartsWith("interiorBlob"))m.SetColor("_BaseColor",new Color(.09f,.08f,.07f,.58f));}
   if(!string.IsNullOrEmpty(x.normal)){
    var ni=(TextureImporter)AssetImporter.GetAtPath(x.normal);if(ni.textureType!=TextureImporterType.NormalMap){ni.textureType=TextureImporterType.NormalMap;ni.sRGBTexture=false;ni.SaveAndReimport();}
    m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(x.normal));m.EnableKeyword("_NORMALMAP");}
   if(!string.IsNullOrEmpty(x.emission)){m.SetTexture("_EmissionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(x.emission));m.SetColor("_EmissionColor",new Color(.6f,.57f,.5f));m.EnableKeyword("_EMISSION");}
  }
  return Store(m,Root+"/Art/Materials/"+x.key+".mat");
 }
 private static Dictionary<int,Transform> Hierarchy(Node[] src)
 {
  var dict=src.ToDictionary(n=>n.id,n=>new GameObject(n.name).transform);
  foreach(var n in src){var t=dict[n.id];if(n.parent>0)t.SetParent(dict[n.parent],false);
   t.localPosition=V(n.p);t.localRotation=Q(n.q);t.localScale=V(n.s);
   // Original scene manager activates top-level content when entering this zone.
   if (!string.IsNullOrEmpty(n.bedroomState)){t.gameObject.SetActive(n.bedroomState=="messy");continue;}
   t.gameObject.SetActive(n.active || (n.category==0 && n.parent==0 && new[]{"_IEG","Doors","Environment","Props whirling f2","Interactable whirl f2","_PORTALS"}.Contains(n.name)));}
  return dict;
 }
 private static Renderer Wire(Draw x,Dictionary<int,Transform> n,Dictionary<string,Mesh> geo,Dictionary<string,Material> mats)
 {
  var go=n[x.node].gameObject;Renderer r;
  if(x.bones!=null && x.bones.Length>0){var skin=go.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=geo[x.mesh];skin.bones=x.bones.Select(id=>n[id]).ToArray();skin.rootBone=x.root!=0?n[x.root]:go.transform;skin.updateWhenOffscreen=true;skin.quality=SkinQuality.Bone4;r=skin;}
  else {go.AddComponent<MeshFilter>().sharedMesh=geo[x.mesh];r=go.AddComponent<MeshRenderer>();}
  r.sharedMaterials=x.materials.Select(id=>mats[id]).ToArray();r.enabled=x.enabled;return r;
 }
 private static GameObject Actor(Data d,Dictionary<string,Mesh> meshes,Dictionary<string,Material> mats)
 {
  var nodes=d.nodes.Where(n=>n.category==1).ToArray();var nmap=Hierarchy(nodes);var root=nmap[nodes.Single(n=>n.parent==0).id].gameObject;
  var ren=(SkinnedMeshRenderer)Wire(d.actor,nmap,meshes,mats);
  var tt=root.GetComponentsInChildren<Transform>(true);var names=tt.Select(t=>t.name).ToHashSet();string refRoot=d.avatar.skeleton[0].name;
  var hd=new HumanDescription{upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f,armStretch=.05f,legStretch=.05f,
    human=d.avatar.human.Select(h=>new HumanBone{boneName=h.bone,humanName=h.name,limit=new HumanLimit{useDefaultValues=true}}).ToArray(),
    skeleton=d.avatar.skeleton.Where(s=>s.name==refRoot||names.Contains(s.name)).Select(s=>new SkeletonBone{name=s.name==refRoot?root.name:s.name,position=V(s.p),rotation=Q(s.q),scale=V(s.s)}).ToArray()};
  var av=AvatarBuilder.BuildHumanAvatar(root,hd);if(!av||!av.isHuman||!av.isValid)throw new Exception("原版 Humanoid 骨架映射失败");
  av.name="哈里·原版骨骼映射";av=Store(av,Root+"/Art/Animation/哈里·骨骼映射.asset");
  var targets=tt.Where(t=>t!=root.transform && t!=ren.transform).ToArray();
  var curves=new AnimationCurve[targets.Length,7];for(int i=0;i<targets.Length;i++)for(int j=0;j<7;j++)curves[i,j]=new AnimationCurve();
  using(var handler=new HumanPoseHandler(av,root.transform)){
   foreach(var fr in d.clip.frames){var pose=new HumanPose{bodyPosition=V(fr.p),bodyRotation=Q(fr.q),muscles=fr.m};handler.SetHumanPose(ref pose);
    for(int i=0;i<targets.Length;i++){var t=targets[i];var p=t.localPosition;var q=t.localRotation;var values=new[]{p.x,p.y,p.z,q.x,q.y,q.z,q.w};for(int j=0;j<7;j++)curves[i,j].AddKey(fr.t,values[j]);}}
  }
  var clip=new AnimationClip{legacy=true,name="哈里·站立待机",frameRate=30,wrapMode=WrapMode.Loop};
  for(int i=0;i<targets.Length;i++){string path=AnimationUtility.CalculateTransformPath(targets[i],root.transform);for(int j=0;j<7;j++)clip.SetCurve(path,typeof(Transform),j<3?"localPosition."+"xyz"[j]:"localRotation."+"xyzw"[j-3],curves[i,j]);}
  clip.EnsureQuaternionContinuity();clip=Store(clip,Root+"/Art/Animation/哈里·站立待机.anim");clip.SampleAnimation(root,0);var anim=root.AddComponent<Animation>();anim.AddClip(clip,clip.name);anim.clip=clip;anim.playAutomatically=true;
  root.name="哈里·杜博阿";var prefab=PrefabUtility.SaveAsPrefabAsset(root,ActorPath);Object.DestroyImmediate(root);return prefab;
 }
 // A painted floor cannot receive URP's normal shadow map. Place the original
 // interiorBlob at the character's foot bones, at the height of the room's own decals.
 private static void FootShadows(SkinnedMeshRenderer skin,float floor,Transform reference){
  var mesh=reference.GetComponent<MeshFilter>().sharedMesh;var mat=reference.GetComponent<MeshRenderer>().sharedMaterial;
  var group=new GameObject("哈里·室内接触阴影").transform;
  void Blob(string name,Vector3 center,float lift,Vector2 size){
   var t=new GameObject(name).transform;t.SetParent(group,false);
   t.position=new Vector3(center.x,floor+lift,center.z);t.rotation=Quaternion.Euler(90,0,0);t.localScale=new Vector3(size.x,size.y,1);
   t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;
  }
  var feet=skin.bones.Where(t=>t.name.Contains("_Leg_Ball")).ToArray();
  if(feet.Length!=2)throw new InvalidDataException("无法确定哈里的两个脚掌");
  Blob("漫影",(feet[0].position+feet[1].position)*.5f,.032f,new Vector2(1,.70f));
  for(int i=0;i<feet.Length;i++)Blob("脚下 "+(i+1),feet[i].position-Vector3.forward*.036f,.037f,new Vector2(.25f,.40f));
 }
 // The original scene has four "unrevealer" polygon meshes. Only the initial
 // room state is reconstructed: a separate group can be toggled to inspect upstairs.
 private static void InitialZones(Data d,Dictionary<int,Transform> nodes,Dictionary<string,Mesh> meshes,Dictionary<string,Material> mats){
  var zone=DataTexture(Root+"/Art/Textures/二楼·原版未探索区域.png",false);
  var shader=Shader.Find("DiscoStudy/开局未探索区域");if(!shader||!shader.isSupported)throw new Exception("未探索区域着色器不可用");
  var group=new GameObject("开局未探索区域").transform;
  foreach(var source in d.mats.Where(m=>m.paint)){
   var paint=mats[source.key];var material=new Material(shader){name="开局遮蔽·"+source.name};
   material.SetTexture("_PackedHeight",paint.GetTexture("_PackedHeight"));material.SetTexture("_Zone",zone);
   material=Store(material,Root+"/Art/Materials/开局遮蔽_"+source.key+".mat");
   foreach(var draw in d.draws.Where(x=>x.materials.Length==1 && x.materials[0]==source.key)){
    var src=nodes[draw.node];var go=new GameObject(source.name);go.transform.SetParent(src,false);
    go.transform.SetParent(group,true);go.AddComponent<MeshFilter>().sharedMesh=meshes[draw.mesh];
    var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
    go.SetActive(src.gameObject.activeInHierarchy && draw.enabled);
   }
  }
 }
 [MenuItem("游戏样例/极乐迪斯科/重建褴褛飞旋客房")]
 public static void Build(){
  var old=SceneManager.GetActiveScene();if(old.isDirty)throw new InvalidOperationException("当前场景尚未保存，保留现场。");
  foreach(var sub in new[]{"Art/Meshes","Art/Materials","Art/Animation","Scenes","Prefabs"})Directory.CreateDirectory(Root+"/"+sub);
  AssetDatabase.Refresh();var d=JsonUtility.FromJson<Data>(File.ReadAllText(Work+"scene.json"));
  foreach(var m in d.mats.Where(x=>x.paint)){var imp=(TextureImporter)AssetImporter.GetAtPath(m.texture);if(imp.maxTextureSize!=4096||imp.wrapMode!=TextureWrapMode.Clamp){imp.maxTextureSize=4096;imp.wrapMode=TextureWrapMode.Clamp;imp.textureCompression=TextureImporterCompression.CompressedHQ;imp.SaveAndReimport();}}
  var meshes=d.meshes.ToDictionary(g=>g.key,MakeMesh);var mats=d.mats.ToDictionary(x=>x.key,MakeMaterial);
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  GameRenderConfigurationSwitcher.SwitchDisco();
  var actor=Actor(d,meshes,mats);var ns=d.nodes.Where(n=>n.category==0).ToArray();var nmap=Hierarchy(ns);
  foreach(var x in d.draws)Wire(x,nmap,meshes,mats);
  InitialZones(d,nmap,meshes,mats);
  nmap[d.fan.node].gameObject.AddComponent<DiscoCeilingFan>().Configure(d.fan.speed);
  foreach(var x in d.colliders){var c=nmap[x.node].gameObject.AddComponent<MeshCollider>();c.sharedMesh=meshes[x.mesh];c.enabled=x.enabled;}
  foreach(var x in d.lights){var l=nmap[x.node].gameObject.AddComponent<Light>();l.type=(LightType)x.type;l.color=C(x.color);l.intensity=x.intensity;l.range=x.range;l.spotAngle=x.angle;l.enabled=x.enabled;}
  RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.6f,.59f,.56f);RenderSettings.fog=false;
  var spawn=nmap[ns.Single(n=>n.name=="Arrival Location start").id];var inst=(GameObject)PrefabUtility.InstantiatePrefab(actor,scene);
  inst.transform.SetPositionAndRotation(spawn.position,spawn.rotation);
  var sk=inst.GetComponentInChildren<SkinnedMeshRenderer>();var tmp=new Mesh();sk.BakeMesh(tmp);float bottom=tmp.vertices.Min(v=>sk.transform.TransformPoint(v).y);Object.DestroyImmediate(tmp);inst.transform.position+=Vector3.up*(spawn.position.y-bottom);PrefabUtility.RecordPrefabInstancePropertyModifications(inst.transform);
  FootShadows(sk,spawn.position.y,nmap[518]);
  var cam=new GameObject("主镜头·开局客房").AddComponent<Camera>();cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=d.camera.size;cam.transform.rotation=Q(d.camera.rotation);cam.transform.position=spawn.position+Vector3.up*.75f-cam.transform.forward*50;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.nearClipPlane=.05f;cam.farClipPlane=200;cam.allowHDR=false;cam.gameObject.AddComponent<AudioListener>();
  EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();Debug.Log("已还原客房及哈里："+ScenePath);
 }
}