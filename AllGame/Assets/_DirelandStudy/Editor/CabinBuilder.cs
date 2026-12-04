using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace DirelandStudy.Editor {
public static class CabinBuilder {
 const string Root="Assets/_DirelandStudy",Work="Reconstruction/Direland/Work",Art=Root+"/Art",Mdir=Art+"/Meshes",Pf=Root+"/Prefabs",Rd=Root+"/Rendering";
 public const string ScenePath=Root+"/Scenes/荒境·林间木屋.unity";
 static Font font;
 static T Asset<T>(string path) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(path);
 static Transform Node(string n,Transform parent=null){var t=new GameObject(n).transform;t.SetParent(parent,false);return t;}
 static Vector3 Vec(JToken p)=>new Vector3((float)p[0],(float)p[1],(float)p[2]);
 static void Folder(string p){if(AssetDatabase.IsValidFolder(p))return;string parent=Path.GetDirectoryName(p).Replace('\\','/');Folder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(p));}
 static Mesh ReadMesh(string n){
 var path=Mdir+"/"+n+".asset";var mesh=Asset<Mesh>(path);if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}mesh.Clear();mesh.name=n;
 using(var r=new BinaryReader(File.OpenRead(Work+"/"+n+".bin"))){int nv=r.ReadInt32(),ni=r.ReadInt32();var p=new Vector3[nv];var no=new Vector3[nv];var uv=new Vector2[nv];for(int i=0;i<nv;i++){p[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());no[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());}var ind=new int[ni];for(int i=0;i<ni;i++)ind[i]=r.ReadInt32();mesh.indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16;mesh.vertices=p;mesh.normals=no;mesh.uv=uv;mesh.triangles=ind;mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);return mesh;}
 }
 static void TextureSettings(string path,bool ui=false){var t=(TextureImporter)AssetImporter.GetAtPath(path);if(!t)throw new IOException(path);t.filterMode=ui?FilterMode.Point:FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;t.textureCompression=TextureImporterCompression.Uncompressed;t.npotScale=TextureImporterNPOTScale.None;t.mipmapEnabled=!ui;t.alphaIsTransparency=ui;t.SaveAndReimport();}
 static void Visual(Transform t,Mesh m,Material mat){t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;var mr=t.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;}
 static T Part<T>(VolumeProfile vp,string path) where T:VolumeComponent {if(vp.TryGet<T>(out var c))return c;c=vp.Add<T>();AssetDatabase.AddObjectToAsset(c,path);return c;}
 static void LightRoom(){
 var light=Node("天窗柔光").gameObject.AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(54,34,0);light.color=new Color(1f,.945f,.94f);light.intensity=.83f;light.shadows=LightShadows.Soft;light.shadowStrength=.58f;light.shadowBias=.04f;light.shadowNormalBias=.11f;RenderSettings.sun=light;
 RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.65f,.62f,.67f);RenderSettings.ambientEquatorColor=new Color(.51f,.46f,.48f);RenderSettings.ambientGroundColor=new Color(.32f,.27f,.30f);RenderSettings.fog=false;RenderSettings.skybox=null;RenderSettings.reflectionIntensity=.16f;
 foreach(var v in new[]{new Vector3(-4.32f,.73f,2.81f),new Vector3(-.70f,1.3f,2.18f),new Vector3(3.89f,.76f,.77f),new Vector3(3.55f,1.56f,5.1f)}){var l=Node("火把暖光").gameObject.AddComponent<Light>();l.transform.position=v;l.type=LightType.Point;l.range=2.35f;l.color=new Color(1,.63f,.32f);l.intensity=.68f;}
 string pp=Rd+"/木屋·暮色调色.asset";var vp=Asset<VolumeProfile>(pp);if(!vp){vp=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(vp,pp);}
 Part<Tonemapping>(vp,pp).mode.Override(TonemappingMode.Neutral);var col=Part<ColorAdjustments>(vp,pp);col.postExposure.Override(-.64f);col.saturation.Override(-10);col.contrast.Override(5);var bloom=Part<Bloom>(vp,pp);bloom.threshold.Override(1.22f);bloom.intensity.Override(.07f);foreach(var c in vp.components)EditorUtility.SetDirty(c);EditorUtility.SetDirty(vp);var vol=Node("木屋 · 独立后期").gameObject.AddComponent<Volume>();vol.isGlobal=true;vol.sharedProfile=vp;
 }
 static GameObject MakePlayer(Dictionary<string,Mesh> meshes,Material mat){
 var r=Node("林间旅人");var cc=r.gameObject.AddComponent<CharacterController>();cc.center=new Vector3(0,.59f,0);cc.radius=.172f;cc.height=1.16f;cc.stepOffset=.30f;cc.skinWidth=.025f;cc.minMoveDistance=0;cc.slopeLimit=48;
 var k=r.gameObject.AddComponent<CabinTraveller>();k.body=Node("旅人朝向",r);k.body.localRotation=Quaternion.Euler(0,48,0);
 Transform piece(string n,float x,float y,float z){var t=Node(n,k.body);t.localPosition=new Vector3(x,y,z);Visual(t,meshes[n],mat);return t;}
 piece("旅人身躯",0,0,0);k.leftLeg=piece("旅人左腿",-.092f,.45f,0);k.rightLeg=piece("旅人右腿",.092f,.45f,0);k.shield=piece("旅人盾臂",-.20f,.77f,-.02f);k.sword=piece("旅人剑臂",.20f,.77f,-.02f);
 var pf=PrefabUtility.SaveAsPrefabAsset(r.gameObject,Pf+"/林间旅人.prefab");Object.DestroyImmediate(r.gameObject);return pf;
 }
 static RectTransform UI(string n,Transform p,Vector2 anchor,float x,float y,float w,float h){var go=new GameObject(n,typeof(RectTransform));var t=(RectTransform)go.transform;t.SetParent(p,false);t.anchorMin=t.anchorMax=anchor;t.pivot=Vector2.zero;t.anchoredPosition=new Vector2(x,y);t.sizeDelta=new Vector2(w,h);return t;}
 static RectTransform Panel(string n,Transform p,Vector2 a,float x,float y,float w,float h,Color c){var t=UI(n,p,a,x,y,w,h);var g=t.gameObject.AddComponent<Image>();g.color=c;g.raycastTarget=false;return t;}
 static Text Label(string n,Transform p,Vector2 a,float x,float y,float w,float h,string str,int size,TextAnchor align=TextAnchor.MiddleCenter){var t=UI(n,p,a,x,y,w,h);var l=t.gameObject.AddComponent<Text>();l.font=font;l.fontSize=size;l.text=str;l.alignment=align;l.color=new Color(.89f,.86f,.80f);l.raycastTarget=false;var sh=t.gameObject.AddComponent<Shadow>();sh.effectColor=new Color(0,0,0,.78f);sh.effectDistance=new Vector2(.8f,-.8f);return l;}
 static void Hud(Camera camera,CabinTraveller k){
 string fp=Rd+"/中文界面.fontsettings";font=Asset<Font>(fp);if(!font){font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},18);AssetDatabase.CreateAsset(font,fp);}
 var go=new GameObject("木屋界面",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=.4f;c.sortingOrder=4;var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(880,495);scaler.matchWidthOrHeight=.5f;var par=go.transform;Vector2 mid=new Vector2(.5f,0),bl=Vector2.zero,br=Vector2.right;
 var bar=UI("工具栏",par,mid,-198,-4,396,60);var raw=bar.gameObject.AddComponent<RawImage>();raw.texture=Asset<Texture2D>(Art+"/冒险者工具栏.png");raw.raycastTarget=false;
 k.slotMark=Panel("当前装备标记",par,mid,-147,0,31,2,new Color(.88f,.85f,.67f));k.slotMark.anchoredPosition=new Vector2(-147,0);
 Label("体力",bar,bl,4,5,54,42,"32",10);Label("耐力",bar,bl,336,5,51,42,"100",10);
 k.equipment=Label("装备名",bar,bl,210,39,77,13,"弯刃",9,TextAnchor.MiddleRight);
 var map=Panel("小地图",par,bl,3,4,108,108,new Color(.11f,.12f,.13f,.91f));var border=new Color(.42f,.42f,.40f);
 Panel("上框",map,bl,0,105,108,2,border);Panel("下框",map,bl,0,1,108,2,border);Panel("左框",map,bl,1,0,2,108,border);Panel("右框",map,bl,105,0,2,108,border);
 Color wood=new Color(.31f,.255f,.22f,.80f);Panel("屋内",map,bl,14,20,68,51,wood);Panel("卧室",map,bl,14,46,22,25,new Color(.23f,.28f,.24f));Panel("隔墙",map,bl,35,46,2,25,border);Panel("卧室前墙",map,bl,14,46,18,1,border);Panel("石槛",map,bl,49,18,10,3,new Color(.54f,.50f,.37f));k.mapMarker=Panel("旅人位置",map,bl,56,30,3,4,new Color(.64f,.91f,.65f));Label("方位",map,bl,83,84,19,18,"北",9);
 var help=Panel("操作",par,br,-108,5,104,70,new Color(.06f,.06f,.07f,.73f));Label("操作文字",help,bl,2,2,99,65,"WASD  移动\n左键  挥剑    右键  格挡\nE  交互    R  归位",9,TextAnchor.MiddleCenter);k.prompt=Label("交互提示",par,mid,-133,60,266,23,"",14);
 }
 [MenuItem("游戏渲染/Direland/重建林间木屋")]
 public static void Build(){
 if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("当前场景有未保存修改。");
 foreach(string p in new[]{Mdir,Pf,Rd,Root+"/Scenes"})Folder(p);TextureSettings(Art+"/木屋手工色板.png");TextureSettings(Art+"/冒险者工具栏.png",true);
 var mat=Asset<Material>(Rd+"/木屋·木石织物.mat");if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,Rd+"/木屋·木石织物.mat");}mat.SetTexture("_BaseMap",Asset<Texture2D>(Art+"/木屋手工色板.png"));mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Smoothness",.13f);mat.SetFloat("_Metallic",0);EditorUtility.SetDirty(mat);
 var basePath=Rd+"/木屋·剖面暗部.mat";var foundation=Asset<Material>(basePath);if(!foundation){foundation=new Material(Shader.Find("Direland/剖面地基"));AssetDatabase.CreateAsset(foundation,basePath);}
 var j=JObject.Parse(File.ReadAllText(Work+"/scene.json"));var meshes=j["meshes"].ToDictionary(x=>(string)x,x=>ReadMesh((string)x));var sc=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);GameRenderConfigurationSwitcher.SwitchDireland();
 var shell=Node("林间木屋");var furniture=Node("家具与陈设",shell);var structure=Node("房屋结构",shell);var shapes=Node("地面与边界",shell);
 var byName=new Dictionary<string,Transform>();var entries=new List<Transform>();var prefabs=new Dictionary<string,GameObject>();Transform door=null,npc=null;
 foreach(var o in j["objects"]){string n=(string)o["n"],mn=(string)o["m"];if(!prefabs.TryGetValue(mn,out var pf)){var src=Node(mn);Visual(src,meshes[mn],mn=="地基"?foundation:mat);pf=PrefabUtility.SaveAsPrefabAsset(src.gameObject,Pf+"/"+mn+".prefab");Object.DestroyImmediate(src.gameObject);prefabs[mn]=pf;}
 var t=((GameObject)PrefabUtility.InstantiatePrefab(pf)).transform;t.name=n;t.SetParent(Vec(o["p"])==Vector3.zero?structure:furniture,false);t.localPosition=Vec(o["p"]);t.localRotation=Quaternion.Euler(0,(float)o["a"],0);entries.Add(t);byName[n]=t;
 if(mn=="寝室门"){door=t;var col=t.gameObject.AddComponent<BoxCollider>();col.center=new Vector3(.385f,.86f,0);col.size=new Vector3(.775f,1.72f,.10f);}
 if(mn=="青衣客")npc=t;
 }
 foreach(var o in j["colliders"]){string n=(string)o["n"];Vector3 pos=Vec(o["p"]);Transform parent=shapes;if(byName.TryGetValue(n,out var same))parent=same;else if(n.StartsWith("踏步")||n=="楼梯平台")parent=byName["八级楼梯和平台"];else if(n=="餐椅"||n=="石炉")parent=entries.Where(t=>t.name.StartsWith(n)).OrderBy(t=>(t.position-pos).sqrMagnitude).First();else if(n=="旅商")parent=npc;else if(n=="床架")parent=byName["绿被单人床"];else if(n=="行李箱")parent=byName["床边行李箱"];else if(n=="壁炉")parent=byName["后墙砖壁炉"];else if(n=="木凳")parent=byName["靠墙窄木凳"];else if(n=="桌面")parent=byName["餐桌"];else if(n.StartsWith("柜台"))parent=byName["前厅折角矮柜"];var t=Node("碰撞·"+n);t.position=pos;t.rotation=Quaternion.Euler(0,(float)o["a"],0);t.SetParent(parent,true);t.gameObject.AddComponent<BoxCollider>().size=Vec(o["s"]);}
 var k=((GameObject)PrefabUtility.InstantiatePrefab(MakePlayer(meshes,mat))).GetComponent<CabinTraveller>();k.spawn=new Vector3(1.22f,.018f,1.41f);k.transform.position=k.spawn;k.door=door;k.merchant=npc;
 var cam=Node("主镜头 · 木屋剖面").gameObject.AddComponent<Camera>();cam.tag="MainCamera";cam.transform.SetPositionAndRotation(new Vector3(-3.689957f,17.79898f,-17.71795f),Quaternion.Euler(41.77542f,14.46674f,0));cam.fieldOfView=22.52697f;cam.nearClipPlane=.15f;cam.farClipPlane=70;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.allowHDR=true;cam.gameObject.AddComponent<AudioListener>();cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;k.view=cam;LightRoom();Hud(cam,k);
 PrefabUtility.RecordPrefabInstancePropertyModifications(k);PrefabUtility.RecordPrefabInstancePropertyModifications(k.transform);Physics.SyncTransforms();AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(sc,ScenePath))throw new IOException(ScenePath);
 if(SceneView.lastActiveSceneView){var sv=SceneView.lastActiveSceneView;sv.LookAtDirect(new Vector3(0,.6f,3.6f),cam.transform.rotation,7);sv.orthographic=false;}SceneView.RepaintAll();
 }
 public static void Capture(string label){
 var cam=Camera.main;var old=cam.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,810,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);Texture2D tex=null;try{cam.targetTexture=rt;Canvas.ForceUpdateCanvases();cam.Render();RenderTexture.active=rt;tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();Directory.CreateDirectory("Reconstruction/Direland/Preview");File.WriteAllBytes("Reconstruction/Direland/Preview/"+label+".png",tex.EncodeToPNG());}finally{cam.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);if(tex)Object.DestroyImmediate(tex);}}
}}
