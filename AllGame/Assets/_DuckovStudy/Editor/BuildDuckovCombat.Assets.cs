using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DuckovStudy
{
    public static partial class BuildDuckovCombat
    {
        private const string Root="Assets/_DuckovStudy";
        private const string Generated=Root+"/Combat";
        private static JObject source;
        private static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
        private static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        private static readonly Dictionary<string,GameObject> prefabs=new Dictionary<string,GameObject>();
        private static readonly Dictionary<int,AnimationClip> clips=new Dictionary<int,AnimationClip>();
        private static AnimatorController controller;

        private static float F(JToken t,float fallback=0)=>t==null?fallback:t.Value<float>();
        private static int I(JToken t,int fallback=0)=>t==null?fallback:t.Value<int>();
        private static Vector3 V(JToken t)=>t is JArray?new Vector3(F(t[0]),F(t[1]),F(t[2])):new Vector3(F(t?["x"]),F(t?["y"]),F(t?["z"]));
        private static Quaternion Q(JToken t)=>t is JArray?new Quaternion(F(t[0]),F(t[1]),F(t[2]),F(t[3],1)):new Quaternion(F(t?["x"]),F(t?["y"]),F(t?["z"]),F(t?["w"],1));
        private static Color C(JToken t)=>t==null?Color.white:t is JArray?new Color(F(t[0]),F(t[1]),F(t[2]),F(t[3],1)):new Color(F(t["r"]),F(t["g"]),F(t["b"]),F(t["a"],1));
        private static int Ref(JToken t)=>I(t?["m_PathID"]);
        private static JObject Read(string path)=>JObject.Parse(File.ReadAllText(path));
        private static T Save<T>(T asset,string path) where T:Object
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var existing=AssetDatabase.LoadAssetAtPath<T>(path);
            if(existing) {EditorUtility.CopySerialized(asset,existing);Object.DestroyImmediate(asset);EditorUtility.SetDirty(existing);return existing;}
            AssetDatabase.CreateAsset(asset,path);return asset;
        }

        private static void ImportMeshes()
        {
            meshes.Clear();
            foreach(var entry in ((JObject)source["meshes"]).Properties())
            {
                var data=Read((string)entry.Value);var mesh=new Mesh{name=(string)data["name"],indexFormat=IndexFormat.UInt32};
                float[] v=data["vertices"].ToObject<float[]>();int count=v.Length/3;
                mesh.vertices=Enumerable.Range(0,count).Select(i=>new Vector3(v[i*3],v[i*3+1],v[i*3+2])).ToArray();
                float[] n=data["normals"].ToObject<float[]>();if(n.Length==count*3)mesh.normals=Enumerable.Range(0,count).Select(i=>new Vector3(n[i*3],n[i*3+1],n[i*3+2])).ToArray();
                float[] uv=data["uv"].ToObject<float[]>();if(uv.Length==count*2)mesh.uv=Enumerable.Range(0,count).Select(i=>new Vector2(uv[i*2],uv[i*2+1])).ToArray();
                float[] tangent=data["tangents"].ToObject<float[]>();if(tangent.Length==count*4)mesh.tangents=Enumerable.Range(0,count).Select(i=>new Vector4(tangent[i*4],tangent[i*4+1],tangent[i*4+2],tangent[i*4+3])).ToArray();
                mesh.subMeshCount=data["submeshes"].Count();int sub=0;foreach(var sm in data["submeshes"])mesh.SetTriangles(sm["triangles"].ToObject<int[]>(),sub++,false);
                if(data["bindposes"]!=null)
                {
                    float[] b=data["bindposes"].ToObject<float[]>();var bp=new Matrix4x4[b.Length/16];
                    for(int i=0;i<bp.Length;i++)for(int r=0;r<4;r++)for(int c=0;c<4;c++)bp[i][r,c]=b[i*16+r*4+c];mesh.bindposes=bp;
                    int[] ids=data["boneIndices"].ToObject<int[]>();float[] weights=data["boneWeights"].ToObject<float[]>();var bw=new BoneWeight[count];
                    for(int i=0;i<count;i++)bw[i]=new BoneWeight {boneIndex0=ids[i*4],boneIndex1=ids[i*4+1],boneIndex2=ids[i*4+2],boneIndex3=ids[i*4+3],weight0=weights[i*4],weight1=weights[i*4+1],weight2=weights[i*4+2],weight3=weights[i*4+3]};mesh.boneWeights=bw;
                }
                if(n.Length==0)mesh.RecalculateNormals();mesh.RecalculateBounds();meshes[entry.Name]=Save(mesh,Generated+"/Meshes/"+entry.Name+".asset");
            }
        }

        private static Texture2D Texture(string path,bool normal=false,bool linear=false)
        {
            if(string.IsNullOrEmpty(path))return null;
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer)
            {
                var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                if(importer.textureType!=type||importer.sRGBTexture==linear) {importer.textureType=type;importer.sRGBTexture=!linear;importer.SaveAndReimport();}
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void ImportMaterials()
        {
            materials.Clear();
            foreach(var entry in ((JObject)source["materials"]).Properties())
            {
                JToken d=entry.Value;string original=(string)d["shader"];
                bool overlay=original=="CharacterShowBack";
                bool particle=original.Contains("Particle")||original=="Lazer"||original=="OverlayTransparent"||original=="SodaCutout";
                string shader=overlay?"DuckovStudy/CharacterShowBack":particle?"Universal Render Pipeline/Particles/Unlit":original.Contains("Unlit")||original=="ZeroPoint"?"Universal Render Pipeline/Unlit":"DuckovStudy/SodaSurface";
                var m=new Material(Shader.Find(shader)){name=(string)d["name"]};
                foreach(var p in ((JObject)d["floats"]).Properties())if(m.HasFloat(p.Name)&&!float.IsInfinity(F(p.Value)))m.SetFloat(p.Name,F(p.Value));
                foreach(var p in ((JObject)d["colors"]).Properties())if(m.HasColor(p.Name)) {Color c=C(p.Value);if(!float.IsInfinity(c.maxColorComponent))m.SetColor(p.Name,c);}
                foreach(var binding in d["textures"])
                {
                    string key=(string)binding["key"],path=(string)binding["path"];
                    string dest=key=="_MainTex"||key=="_MianTex"?"_BaseMap":key=="_NormalMap"?"_BumpMap":key=="_MetallicSmoothness"?"_MetallicGlossMap":key;
                    if(!m.HasProperty(dest))continue;
                    bool normal=dest=="_BumpMap",linear=normal||dest=="_MetallicGlossMap"||dest=="_OcclusionMap";
                    m.SetTexture(dest,Texture(path,normal,linear));m.SetTextureScale(dest,new Vector2(F(binding["scale"][0]),F(binding["scale"][1])));m.SetTextureOffset(dest,new Vector2(F(binding["offset"][0]),F(binding["offset"][1])));
                    if(normal)m.EnableKeyword("_NORMALMAP");
                    if(dest=="_MetallicGlossMap")m.EnableKeyword("_METALLICSPECGLOSSMAP");
                    if(dest=="_EmissionMap")m.EnableKeyword("_EMISSION");
                }
                if(overlay) {Color c=C(d["colors"]["_Color0"]);c.a=.24f;m.SetColor("_BaseColor",c);}
                if(particle)
                {
                    m.SetFloat("_Surface",1);m.SetFloat("_ZWrite",0);m.SetFloat("_Cull",0);m.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;
                    if(d["colors"]["_Tint"]!=null)m.SetColor("_BaseColor",C(d["colors"]["_Tint"]));
                    if(original=="Lazer") {m.SetColor("_BaseColor",new Color(2,.85f,.15f,1));m.SetFloat("_DstBlend",1);}
                }
                if(original=="ZeroPoint") {m.SetColor("_BaseColor",Color.clear);m.SetFloat("_Surface",1);m.SetFloat("_ZWrite",0);m.SetFloat("_SrcBlend",5);m.SetFloat("_DstBlend",10);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;}
                materials[entry.Name]=Save(m,Generated+"/Materials/"+entry.Name+".mat");
            }
        }

        private static JToken NativeJson(JToken token)
        {
            if(token is JObject obj)
            {
                if(obj["m_PathID"]!=null)return null;
                var result=new JObject();foreach(var p in obj.Properties()) {if(p.Name=="m_GameObject")continue;var v=NativeJson(p.Value);if(v!=null)result[p.Name]=v;}return result;
            }
            if(token is JArray a)return new JArray(a.Select(v=>NativeJson(v)??JValue.CreateNull()));
            if(token.Type==JTokenType.Float&&(double.IsInfinity(token.Value<double>())||double.IsNaN(token.Value<double>())))return new JValue(0);
            return token.DeepClone();
        }

        private static GameObject Construct(JToken rig,out Dictionary<int,Transform> nodes,out Dictionary<int,Renderer> renderers)
        {
            nodes=new Dictionary<int,Transform>();renderers=new Dictionary<int,Renderer>();var transforms=new List<Transform>();
            foreach(var n in rig["nodes"])
            {
                var t=new GameObject((string)n["name"]).transform;int parent=I(n["parent"]);if(parent>=0)t.SetParent(transforms[parent],false);
                t.localPosition=V(n["position"]);t.localRotation=Q(n["rotation"]);t.localScale=V(n["scale"]);t.gameObject.SetActive(n["active"].Value<bool>());transforms.Add(t);nodes.Add(I(n["id"]),t);
            }
            foreach(var record in rig["renderers"])
            {
                GameObject go=transforms[I(record["node"])].gameObject;Renderer renderer=null;string type=(string)record["type"];
                if(type=="MeshRenderer")
                {
                    string key=(string)record["mesh"];if(string.IsNullOrEmpty(key))continue;
                    go.AddComponent<MeshFilter>().sharedMesh=meshes[key];renderer=go.AddComponent<MeshRenderer>();
                }
                if(type=="SkinnedMeshRenderer")
                {
                    var skin=go.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=meshes[(string)record["mesh"]];
                    skin.bones=record["bones"].Select(b=>nodesLocal(b,transforms,rig)).ToArray();skin.rootBone=nodes[I(record["rootBone"])];skin.updateWhenOffscreen=true;skin.localBounds=skin.sharedMesh.bounds;renderer=skin;
                }
                if(type=="SpriteRenderer"&&record["sprite"]!=null)
                {
                    string path=(string)record["sprite"];var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.textureType=TextureImporterType.Sprite;ti.spritePixelsPerUnit=F(record["ppu"]);ti.spriteImportMode=SpriteImportMode.Single;ti.alphaIsTransparency=true;ti.SaveAndReimport();
                    var sr=go.AddComponent<SpriteRenderer>();sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);sr.color=C(record["color"]);renderer=sr;
                }
                if(type=="ParticleSystemRenderer")
                {
                    var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    EditorJsonUtility.FromJsonOverwrite(new JObject { ["ParticleSystem"]=NativeJson(record["particle"]) }.ToString(Newtonsoft.Json.Formatting.None),ps);
                    var pr=go.GetComponent<ParticleSystemRenderer>();EditorJsonUtility.FromJsonOverwrite(new JObject { ["ParticleSystemRenderer"]=NativeJson(record["source"]) }.ToString(Newtonsoft.Json.Formatting.None),pr);
                    if(record["particleMesh"]!=null)pr.mesh=meshes[(string)record["particleMesh"]];
                    renderer=pr;
                }
                if(type=="TrailRenderer")
                {
                    var tr=go.AddComponent<TrailRenderer>();EditorJsonUtility.FromJsonOverwrite(new JObject { ["TrailRenderer"]=NativeJson(record["source"]) }.ToString(Newtonsoft.Json.Formatting.None),tr);renderer=tr;
                }
                if(!renderer)continue;
                if(type!="SpriteRenderer")renderer.sharedMaterials=record["materials"].Select(v=>materials[(string)v]).ToArray();
                renderer.enabled=record["enabled"].Value<bool>();renderer.shadowCastingMode=type=="SpriteRenderer"?ShadowCastingMode.Off:ShadowCastingMode.On;renderers[I(record["id"])]=renderer;
            }
            transforms[0].localPosition=Vector3.zero;transforms[0].localRotation=Quaternion.identity;
            return transforms[0].gameObject;
        }

        private static Transform nodesLocal(JToken bone,List<Transform> ts,JToken rig)
        {
            int id=I(bone);if(id==0)return null;int index=0;foreach(var n in rig["nodes"]) {if(I(n["id"])==id)return ts[index];index++;}throw new InvalidDataException("未解析骨骼 "+id);
        }

        private static Material Tint(Material sourceMaterial,Color color,string key)
        {
            var material=new Material(sourceMaterial);color.a=1;
            if(material.HasProperty("_Tint"))material.SetColor("_Tint",color);else if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",color);
            return Save(material,Generated+"/Materials/"+key+".mat");
        }

        private static void AddFace(GameObject go,JToken rig,Dictionary<int,Transform> nodes,Dictionary<int,Renderer> renderers)
        {
            string kind=(string)rig["kind"];var face=rig["face"];var settings=rig["faceSettings"];var faceRig=go.AddComponent<DuckovFaceRig>();
            faceRig.head=nodes[Ref(face["headJoint"])];faceRig.forehead=nodes[Ref(face["foreheadJoint"])];faceRig.hair=nodes[Ref(face["hairSocket"])];faceRig.headScale=1+F(settings["headSetting"]["headScaleOffset"]);faceRig.foreheadHeight=F(settings["headSetting"]["foreheadHeight"]);faceRig.foreheadRound=F(settings["headSetting"]["foreheadRound"]);
            faceRig.leftHand=nodes[Ref(face["leftHandSocket"])];faceRig.rightHand=nodes[Ref(face["righthandSocket"])];
            foreach(var r in face["mainRenderers"])
            {
                var renderer=renderers[Ref(r)];var mats=renderer.sharedMaterials;mats[0]=Tint(mats[0],C(settings["headSetting"]["mainColor"]),kind+"_body");renderer.sharedMaterials=mats;
            }
            int partIndex=0;
            foreach(var p in rig["parts"])
            {
                var original=source["rigs"].First(r=>(string)r["kind"]==(string)p["kind"]);
                var instance=Construct(original,out var partNodes,out var partRenderers);instance.transform.SetParent(nodes[I(p["socket"])],false);instance.transform.localPosition=Vector3.zero;instance.transform.localRotation=Quaternion.identity;instance.transform.localScale=new Vector3(p["mirror"].Value<bool>()?-1:1,1,1);
                JToken info=p["info"],record=original["part"];
                foreach(string which in new[]{"centerObject","leftObject","rightObject"})
                {
                    int id=Ref(record[which]);if(id==0)continue;var t=partNodes[id];float angle=-F(info["leftRightAngle"])+(which=="leftObject"?-F(info["distanceAngle"]):which=="rightObject"?F(info["distanceAngle"]):0);
                    Vector3 direction=Quaternion.Euler(0,angle,0)*Vector3.forward;t.localPosition=direction*F(info["radius"])+Vector3.up*(F(info["height"])+F(info["heightOffset"]));t.localRotation=Quaternion.AngleAxis((which=="rightObject"?-1:1)*F(info["twist"]),direction)*Quaternion.LookRotation(direction);t.localScale=Vector3.one*F(info["scale"],1);
                    if(I(p["socket"])==Ref(face["wingLPart"]["socket"]))faceRig.leftWing=t;
                    if(I(p["socket"])==Ref(face["wingRPart"]["socket"]))faceRig.rightWing=t;
                }
                foreach(var reference in record["customColorRenderers"])
                {
                    if(!partRenderers.TryGetValue(Ref(reference),out var renderer))continue;
                    if(renderer is SpriteRenderer sprite) {var c=C(info["color"]);c.a=1;sprite.color=c;}
                    else renderer.sharedMaterials=renderer.sharedMaterials.Select((m,i)=>Tint(m,C(info["color"]),kind+"_part"+partIndex+"_"+Ref(reference)+"_"+i)).ToArray();
                }
                partIndex++;
            }
            faceRig.forehead.localPosition=Vector3.up*(.19f+faceRig.foreheadHeight);
        }

        private static void ImportClips()
        {
            clips.Clear();
            foreach(var entry in source["clips"])
            {
                var data=Read((string)entry["path"]);var clip=new AnimationClip {name=(string)data["name"],frameRate=F(data["frameRate"])};
                foreach(var curve in data["curves"])
                {
                    var values=curve["keys"].ToObject<float[]>();var keys=new Keyframe[values.Length/4];
                    for(int i=0;i<keys.Length;i++)keys[i]=new Keyframe(values[i*4],values[i*4+1],values[i*4+2],values[i*4+3]);
                    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve((string)curve["path"],typeof(Transform),(string)curve["property"]),new AnimationCurve(keys));
                }
                var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=data["loop"].Value<bool>();settings.stopTime=F(data["length"]);AnimationUtility.SetAnimationClipSettings(clip,settings);clip.EnsureQuaternionContinuity();
                clips[I(entry["id"])]=Save(clip,Generated+"/Animations/"+I(entry["id"])+".anim");
            }
        }

        private static void BuildController(Transform rigRoot)
        {
            string path=Generated+"/Animations/鸭科夫·移动与持枪.controller";
            controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);if(controller)return;
            controller=AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach(string p in new[]{"MoveSpeed","MoveDirX","MoveDirY","Gait"})controller.AddParameter(p,AnimatorControllerParameterType.Float);
            controller.AddParameter("Dashing",AnimatorControllerParameterType.Bool);controller.AddParameter("GunReady",AnimatorControllerParameterType.Bool);controller.AddParameter("Attack",AnimatorControllerParameterType.Trigger);
            var sm=controller.layers[0].stateMachine;var locomotion=sm.AddState("待机与四向移动");sm.defaultState=locomotion;
            var directions=new BlendTree {name="原版四向步行",blendType=BlendTreeType.SimpleDirectional2D,blendParameter="MoveDirX",blendParameterY="MoveDirY",useAutomaticThresholds=false};AssetDatabase.AddObjectToAsset(directions,controller);
            directions.AddChild(clips[4934],Vector2.up);directions.AddChild(clips[4931],Vector2.down);directions.AddChild(clips[4937],Vector2.left);directions.AddChild(clips[4920],Vector2.right);
            var speed=new BlendTree {name="待机步行混合",blendType=BlendTreeType.Simple1D,blendParameter="MoveSpeed",useAutomaticThresholds=false};AssetDatabase.AddObjectToAsset(speed,controller);speed.AddChild(clips[4925],0);speed.AddChild(directions,1);locomotion.motion=speed;locomotion.speedParameter="Gait";locomotion.speedParameterActive=true;
            var dash=sm.AddState("翻滚");dash.motion=clips[4930];dash.speed=clips[4930].length/.5f;
            var to=sm.AddAnyStateTransition(dash);to.AddCondition(AnimatorConditionMode.If,0,"Dashing");to.duration=.04f;to.canTransitionToSelf=false;
            var back=dash.AddTransition(locomotion);back.AddCondition(AnimatorConditionMode.IfNot,0,"Dashing");back.duration=.08f;
            var attack=sm.AddState("近战挥击");attack.motion=clips[4926];attack.speed=clips[4926].length/.5f;
            var at=sm.AddAnyStateTransition(attack);at.AddCondition(AnimatorConditionMode.If,0,"Attack");at.duration=.04f;at.canTransitionToSelf=false;
            var ab=attack.AddTransition(locomotion);ab.hasExitTime=true;ab.exitTime=.95f;ab.duration=.08f;
            var mask=new AvatarMask {name="原版持枪右臂"};var maskNodes=rigRoot.GetComponentsInChildren<Transform>(true);mask.transformCount=maskNodes.Length;
            for(int i=0;i<maskNodes.Length;i++)mask.SetTransformPath(i,AnimationUtility.CalculateTransformPath(maskNodes[i],rigRoot));
            for(int i=0;i<mask.transformCount;i++)mask.SetTransformActive(i,mask.GetTransformPath(i).Contains("UpperArm.R"));AssetDatabase.AddObjectToAsset(mask,controller);
            var hand=new AnimatorStateMachine {name="持枪叠加"};AssetDatabase.AddObjectToAsset(hand,controller);
            var raised=hand.AddState("收枪与换弹");raised.motion=clips[4960];var ready=hand.AddState("瞄准持枪");ready.motion=clips[4959];hand.defaultState=ready;
            var r=ready.AddTransition(raised);r.AddCondition(AnimatorConditionMode.IfNot,0,"GunReady");r.duration=.2f;
            var a=raised.AddTransition(ready);a.AddCondition(AnimatorConditionMode.If,0,"GunReady");a.duration=.2f;
            controller.AddLayer(new AnimatorControllerLayer {name="持枪右臂",defaultWeight=1,avatarMask=mask,stateMachine=hand,blendingMode=AnimatorLayerBlendingMode.Override});
            EditorUtility.SetDirty(controller);
        }
    }
}
