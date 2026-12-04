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
using Object=UnityEngine.Object;

namespace LegoHorizonStudy.Editor {
public static class ForestBuilder {
 const string Root="Assets/_LegoHorizonStudy", Art=Root+"/Art", Render=Root+"/Rendering", Work="Reconstruction/LegoHorizon/Work/", RigPath=Root+"/Prefabs/宽头兽.prefab";
 public const string ScenePath=Root+"/Scenes/乐高地平线大冒险·序章森林.unity";
 static Vector3 V(JToken a)=>new Vector3((float)a[0],(float)a[1],(float)a[2]);
 static Quaternion Q(JToken a)=>new Quaternion((float)a[0],(float)a[1],(float)a[2],(float)a[3]);
 static void Apply(Transform t,JToken d){t.localPosition=V(d["p"]);t.localRotation=Q(d["q"]);t.localScale=V(d["s"]);}
 static Transform Child(string name,Transform par=null){var t=new GameObject(name).transform;t.SetParent(par,false);return t;}
 static T Load<T>(string path) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(path);
 static Dictionary<string,Material> cache=new Dictionary<string,Material>();
 static Material Mat(string slot,int row=0){
 string label=slot.Contains("Eye")?"发光眼":slot.Contains("Machine_Decoration")?"机器印花":slot.Contains("Water")?"水砖": slot.Contains("Translucent")?"透光零件":slot.Contains("Gold")||slot.Contains("Silver")?"金属镀层":"色号塑料";
 string key=row==0?label:label+"·"+row.ToString("000");if(cache.TryGetValue(key,out var m))return m;
 string path=Render+"/"+key+".mat";m=Load<Material>(path);if(m==null){var shader=Shader.Find("LegoHorizon/原版积木");if(!shader||!shader.isSupported)throw new InvalidOperationException("积木着色器不可用");m=new Material(shader){name=label};AssetDatabase.CreateAsset(m,path);}
 m.SetFloat("_ColorRow",row);m.SetTexture("_BrickPalette",Load<Texture2D>(Art+"/Textures/原版砖块实例改色.png"));m.enableInstancing=true;m.SetTexture("_Surface",Load<Texture2D>(Art+"/Textures/LegoSurface_R.png"));
 m.SetFloat("_Gloss",label=="水砖"?.86f:.64f);m.SetFloat("_Metal",label=="金属镀层"?.62f:0f);
 if(label=="机器印花"){m.SetTexture("_BaseMap",Load<Texture2D>(Art+"/Textures/T_D_Machine_Decoration_01A.png"));m.SetFloat("_Decal",1);}
 if(label=="发光眼")m.SetFloat("_Glow",1.5f);EditorUtility.SetDirty(m);return cache[key]=m;
 }
 static GameObject Rig(Mesh mesh,Material[] mats){
 var data=JObject.Parse(File.ReadAllText(Work+"rig.json"));var r=Child("宽头兽");var nodes=(JArray)data["nodes"];var trs=new Transform[nodes.Count];
 for(int i=0;i<trs.Length;i++)trs[i]=Child((string)nodes[i]["name"],r);
 for(int i=0;i<trs.Length;i++)foreach(int k in nodes[i]["children"])trs[k].SetParent(trs[i],false);
 for(int i=0;i<trs.Length;i++)Apply(trs[i],nodes[i]);
 var skin=trs[trs.Length-1].gameObject.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=mesh;skin.sharedMaterials=mats;skin.bones=data["joints"].Select(j=>trs[(int)j]).ToArray();skin.rootBone=skin.bones[0];skin.localBounds=new Bounds(mesh.bounds.center,mesh.bounds.size+Vector3.one*2.3f);skin.updateWhenOffscreen=true;
 var anim=r.gameObject.AddComponent<Animation>();anim.cullingType=AnimationCullingType.AlwaysAnimate;
 foreach(var row in data["clips"]){
 string name=(string)row["name"];string path=Root+"/Prefabs/宽头兽·"+name+".anim";var clip=Load<AnimationClip>(path);
 if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.ClearCurves();clip.name=name;clip.legacy=true;clip.frameRate=30;clip.wrapMode=WrapMode.Loop;
 var binds=new List<EditorCurveBinding>();var curves=new List<AnimationCurve>();
 foreach(var tr in row["tracks"]){var bone=trs[(int)tr["node"]];string rel=AnimationUtility.CalculateTransformPath(bone,r);string k=(string)tr["kind"];int stride=k=="rotation"?4:3;string prop=k=="rotation"?"localRotation":k=="translation"?"localPosition":"localScale";
 var times=tr["t"].ToObject<float[]>();var values=tr["v"].ToObject<float[]>();for(int d=0;d<stride;d++){var keys=new Keyframe[times.Length];for(int n=0;n<keys.Length;n++){float value=values[n*stride+d];float left=n==0?0:(value-values[(n-1)*stride+d])/(times[n]-times[n-1]);float right=n+1==keys.Length?0:(values[(n+1)*stride+d]-value)/(times[n+1]-times[n]);keys[n]=new Keyframe(times[n],value,left,right);}binds.Add(EditorCurveBinding.FloatCurve(rel,typeof(Transform),prop+"."+"xyzw"[d]));curves.Add(new AnimationCurve(keys));}}
 AnimationUtility.SetEditorCurves(clip,binds.ToArray(),curves.ToArray());clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);anim.AddClip(clip,name);if(name=="待机")anim.clip=clip;
 }anim.playAutomatically=true;
 var saved=PrefabUtility.SaveAsPrefabAsset(r.gameObject,RigPath);Object.DestroyImmediate(r.gameObject);if(!saved)throw new Exception("角色预制体保存失败");return saved;
 }
 static T VolumePart<T>(VolumeProfile p,string path) where T:VolumeComponent {
 if(p.TryGet<T>(out var existing))return existing;var v=p.Add<T>();AssetDatabase.AddObjectToAsset(v,path);return v;}
 static void Lighting(){
 var skyPath=Render+"/序章森林·傍晚天空.mat";var sky=Load<Material>(skyPath);if(!sky){sky=new Material(Shader.Find("Skybox/Procedural"));AssetDatabase.CreateAsset(sky,skyPath);}sky.SetFloat("_SunSize",.02f);sky.SetFloat("_AtmosphereThickness",.92f);sky.SetColor("_SkyTint",new Color(.51f,.55f,.61f));sky.SetColor("_GroundColor",new Color(.46f,.49f,.52f));sky.SetFloat("_Exposure",1.1f);RenderSettings.skybox=sky;EditorUtility.SetDirty(sky);
 var sun=Child("傍晚日光 · 4500 K").gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(31.116896f,-200.40118f,-.06876f);sun.color=Color.white;sun.useColorTemperature=true;sun.colorTemperature=4500;sun.intensity=2.05f;sun.shadows=LightShadows.Soft;sun.shadowBias=.055f;sun.shadowNormalBias=.15f;RenderSettings.sun=sun;
 RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.66f,.77f,.89f);RenderSettings.ambientEquatorColor=new Color(.53f,.58f,.64f);RenderSettings.ambientGroundColor=new Color(.35f,.32f,.31f);
 RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.62f,.73f,.83f);RenderSettings.fogDensity=.008f;RenderSettings.reflectionIntensity=1f;
 var volume=Child("序章森林 · 独立调色").gameObject.AddComponent<Volume>();volume.isGlobal=true;
 var path=Render+"/序章森林·傍晚后处理.asset";var p=Load<VolumeProfile>(path);if(!p){p=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(p,path);}
 var tone=VolumePart<Tonemapping>(p,path);tone.mode.Override(TonemappingMode.ACES);var color=VolumePart<ColorAdjustments>(p,path);color.saturation.Override(7f);color.contrast.Override(4f);
 var grades=VolumePart<ShadowsMidtonesHighlights>(p,path);grades.shadows.Override(new Vector4(1.01419f,1.147656f,1.3f,0));grades.highlights.Override(new Vector4(.734203f,.857633f,1,0));
 var wb=VolumePart<WhiteBalance>(p,path);wb.temperature.Override(-5);
 var dof=VolumePart<DepthOfField>(p,path);dof.mode.Override(DepthOfFieldMode.Gaussian);dof.gaussianStart.Override(11f);dof.gaussianEnd.Override(33f);dof.gaussianMaxRadius.Override(.85f);
 var bloom=VolumePart<Bloom>(p,path);bloom.intensity.Override(.12f);bloom.threshold.Override(1.35f);volume.sharedProfile=p;foreach(var c in p.components)EditorUtility.SetDirty(c);EditorUtility.SetDirty(p);
 }
 static Transform Framed(string name,Transform parent,Vector3 focus,Quaternion rot,float distance){var t=Child(name,parent);t.rotation=rot;t.position=focus-rot*Vector3.forward*distance;return t;}
 public static void Build(){
 var active=SceneManager.GetActiveScene();if(active.isDirty)throw new Exception("请先保存当前场景");var data=JObject.Parse(File.ReadAllText(Work+"room.json"));var defs=new Dictionary<string,(Mesh mesh,Material[] mats)>();
 string atlas=Art+"/Textures/原版砖块实例改色.png";var ti=(TextureImporter)AssetImporter.GetAtPath(atlas);if(ti.sRGBTexture||ti.mipmapEnabled||ti.npotScale!=TextureImporterNPOTScale.None){ti.sRGBTexture=false;ti.mipmapEnabled=false;ti.filterMode=FilterMode.Point;ti.wrapMode=TextureWrapMode.Clamp;ti.npotScale=TextureImporterNPOTScale.None;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.alphaIsTransparency=false;ti.maxTextureSize=8192;ti.SaveAndReimport();}var slotData=data["assets"].ToDictionary(j=>(string)j["name"],j=>j["slots"].Select(k=>(string)k).ToArray());cache.Clear();foreach(var a in data["assets"]){string name=(string)a["name"];var mesh=Load<Mesh>(Art+"/Meshes/"+name+".lhmesh");if(!mesh)throw new Exception("缺少网格 "+name);defs[name]=(mesh,a["slots"].Select(k=>Mat((string)k)).ToArray());}
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var root=Child("序章森林 · B0_Room_003");var groups=new Dictionary<string,Transform>();var cn=new Dictionary<string,string>{{"Terrain","积木地形"},{"Foliage","树木与植被"},{"Render","场景与水面"},{"Vista","远景"},{"Gameplay","关卡道具"},{"Collision","原版地形碰撞"}};
 foreach(var o in data["objects"]){string g=(string)o["group"],n=(string)o["mesh"];if(!groups.ContainsKey(g))groups[g]=Child(cn[g],root);var t=Child((string)o["label"],groups[g]);Apply(t,o);var def=defs[n];if(g=="Collision"){t.gameObject.AddComponent<MeshCollider>().sharedMesh=def.mesh;continue;}
 t.gameObject.AddComponent<MeshFilter>().sharedMesh=def.mesh;var mr=t.gameObject.AddComponent<MeshRenderer>();int row=(int?)o["row"]??0;mr.sharedMaterials=row==0?def.mats:slotData[n].Select(k=>Mat(k,row)).ToArray();mr.lightProbeUsage=LightProbeUsage.Off;if(g=="Vista")mr.shadowCastingMode=ShadowCastingMode.Off;
 }
 var leaves=Child("原版环境特效 · 落叶",root);int leafId=0;foreach(var e in data["leaves"]){
 var node=Child("落叶区域 "+(++leafId),leaves);Apply(node,e);var fx=node.gameObject.AddComponent<ParticleSystem>();fx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
 float radius=(float)e["radius"],height=(float)e["height"],depth=(float)e["depth"];var particle=fx.main;particle.loop=true;particle.prewarm=true;particle.startLifetime=(height+depth)/1.65f;particle.startSpeed=0;particle.startSize=1f;particle.startRotation=new ParticleSystem.MinMaxCurve(0,6.283f);particle.startColor=new Color(.46f,.60f,.31f);particle.maxParticles=60;var emit=fx.emission;emit.rateOverTime=(float)e["rate"];
 var shape=fx.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(2*radius,height,2*radius);var vel=fx.velocityOverLifetime;vel.enabled=true;vel.x=new ParticleSystem.MinMaxCurve(.12f,.33f);vel.y=new ParticleSystem.MinMaxCurve(-1.7f,-1.45f);vel.z=new ParticleSystem.MinMaxCurve(-.08f,.12f);
 var rot=fx.rotationOverLifetime;rot.enabled=true;rot.z=new ParticleSystem.MinMaxCurve(-1.6f,1.6f);
 var pr=fx.GetComponent<ParticleSystemRenderer>();pr.renderMode=ParticleSystemRenderMode.Mesh;pr.SetMeshes(new[]{defs["SM_Glow_39739_VFX"].mesh,defs["SM_Glow_32607_VFX"].mesh});pr.sharedMaterial=Mat("Brick");pr.shadowCastingMode=ShadowCastingMode.Off;}
 var bh=defs["SK_Broadhead"];var prefab=Rig(bh.mesh,bh.mats);var machine=(GameObject)PrefabUtility.InstantiatePrefab(prefab);Apply(machine.transform,data["actor"]);var previewIdle=machine.GetComponent<Animation>().clip;previewIdle.SampleAnimation(machine,0);Lighting();
 var refl=Child("宽头兽场地 · 环境反射").gameObject.AddComponent<ReflectionProbe>();refl.transform.position=machine.transform.position+Vector3.up*1.5f;refl.mode=ReflectionProbeMode.Custom;refl.size=new Vector3(170,65,180);refl.resolution=128;refl.nearClipPlane=.15f;refl.farClipPlane=220;refl.clearFlags=ReflectionProbeClearFlags.Skybox;refl.intensity=.95f;refl.hdr=true;string refPath=Render+"/林间环境反射.exr";
 var cube=Load<Cubemap>(refPath);if(!cube){bool ok=Lightmapping.BakeReflectionProbe(refl,refPath);if(ok){AssetDatabase.ImportAsset(refPath);cube=Load<Cubemap>(refPath);}}refl.customBakedTexture=cube;
 var cam=Child("主摄像机").gameObject.AddComponent<Camera>();cam.tag="MainCamera";cam.nearClipPlane=.08f;cam.farClipPlane=350;cam.clearFlags=CameraClearFlags.Skybox;cam.backgroundColor=RenderSettings.fogColor;cam.allowHDR=true;cam.gameObject.AddComponent<AudioListener>();var urp=cam.GetUniversalAdditionalCameraData();urp.renderPostProcessing=true;urp.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
 var rig=Child("镜头机位");var pos=machine.transform.position;
 var main=Framed("宽头兽 · 林间观察",rig,pos+Vector3.up*.95f,Quaternion.Euler(24,-13,0),6.1f);
 var shot=Child("出场镜头 · 原轨道第 40 帧",rig);Apply(shot,data["shot"]);var sourceShot=Child("原始摄影机旋转参考",rig);Apply(sourceShot,data["shot"]);shot.LookAt(pos+Vector3.up*.93f);shot.name="出场机位 · 原焦距与位置";
 var entry=Framed("入口 · 原版固定镜头",rig,new Vector3(-1.4091423f,1.6f,-45.35428f),Quaternion.Euler(20,0,0),12);
 var poi=Framed("观景点 · 原版固定镜头",rig,new Vector3(14.39f,10.67f,11.62f),Quaternion.Euler(20,0,0),12);
 var broad=Framed("森林全景 · 研究机位",rig,new Vector3(0,4,5),Quaternion.Euler(43,32,0),82);
 var view=cam.gameObject.AddComponent<ForestStudyView>();view.views=new[]{main,shot,entry,poi,broad};float vf=Camera.HorizontalToVerticalFieldOfView(54,16f/9);view.verticalFields=new[]{40f,2*Mathf.Atan(15f/27f)*Mathf.Rad2Deg,vf,vf,44f};view.machine=machine.GetComponent<Animation>();view.View(0);
 AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException(ScenePath);
 if(SceneView.lastActiveSceneView){SceneView.lastActiveSceneView.LookAtDirect(pos+Vector3.up,main.rotation,6f);SceneView.lastActiveSceneView.orthographic=false;}SceneView.RepaintAll();
 }
 [MenuItem("游戏渲染/乐高地平线/重建序章森林")] static void MenuBuild()=>Build();
 [MenuItem("游戏渲染/乐高地平线/保存当前镜头预览")]public static void Capture()=>Snapshot("序章森林");
 public static void Snapshot(string label){var c=Camera.main;const int width=1280,height=720;var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var before=RenderTexture.active;var target=c.targetTexture;Texture2D t=null;try{c.targetTexture=rt;c.Render();RenderTexture.active=rt;t=new Texture2D(width,height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,width,height),0,0);t.Apply();string folder="Reconstruction/LegoHorizon/Preview";Directory.CreateDirectory(folder);File.WriteAllBytes(folder+"/"+label+".png",t.EncodeToPNG());}finally{c.targetTexture=target;RenderTexture.active=before;RenderTexture.ReleaseTemporary(rt);if(t)Object.DestroyImmediate(t);}}
 }}
