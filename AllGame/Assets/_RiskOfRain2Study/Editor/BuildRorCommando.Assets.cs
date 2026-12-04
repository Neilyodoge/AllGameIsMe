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

namespace RiskOfRainStudy
{
    public static partial class BuildRorCommando
    {
        private const string Root="Assets/_RiskOfRain2Study";
        private const string Generated=Root+"/Commando";
        private static JObject source;
        private static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
        private static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        private static readonly Dictionary<string,GameObject> prefabs=new Dictionary<string,GameObject>();
        private static readonly Dictionary<string,AnimationClip> clips=new Dictionary<string,AnimationClip>();
        private static AnimatorController controller;

        private static float F(JToken t,float fallback=0)=>t==null?fallback:t.Value<float>();
        private static int I(JToken t,int fallback=0)=>t==null?fallback:t.Value<int>();
        private static Vector3 V(JToken t)=>t is JArray?new Vector3(F(t[0]),F(t[1]),F(t[2])):new Vector3(F(t?["x"]),F(t?["y"]),F(t?["z"]));
        private static Quaternion Q(JToken t)=>t is JArray?new Quaternion(F(t[0]),F(t[1]),F(t[2]),F(t[3],1)):new Quaternion(F(t?["x"]),F(t?["y"]),F(t?["z"]),F(t?["w"],1));
        private static Color C(JToken t)=>t==null?Color.white:t is JArray?new Color(F(t[0]),F(t[1]),F(t[2]),F(t[3],1)):new Color(F(t["r"]),F(t["g"]),F(t["b"]),F(t["a"],1));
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
                bool particle=!original.Contains("Deferred/Standard");
                var m=new Material(Shader.Find(particle?"RiskOfRainStudy/OriginalParticleAdapter":"Universal Render Pipeline/Lit")){name=(string)d["name"]};
                foreach(var p in ((JObject)d["floats"]).Properties())if(m.HasFloat(p.Name))m.SetFloat(p.Name,F(p.Value));
                foreach(var p in ((JObject)d["colors"]).Properties())if(m.HasColor(p.Name))m.SetColor(p.Name,C(p.Value));
                foreach(var binding in d["textures"])
                {
                    string key=(string)binding["key"],dest=particle?key:key=="_MainTex"?"_BaseMap":key=="_EmTex"?"_EmissionMap":key;
                    if(!m.HasProperty(dest))continue;
                    m.SetTexture(dest,Texture((string)binding["path"],dest=="_BumpMap"));
                    m.SetTextureScale(dest,new Vector2(F(binding["scale"][0]),F(binding["scale"][1])));
                    m.SetTextureOffset(dest,new Vector2(F(binding["offset"][0]),F(binding["offset"][1])));
                }
                if(particle)
                {
                    m.SetFloat("_ZWrite",0);m.renderQueue=3000;
                    m.SetFloat("_UseRemap",d["textures"].Any(t=>(string)t["key"]=="_RemapTex")?1:0);
                    if(original.Contains("Additive")) {m.SetFloat("_SrcBlend",5);m.SetFloat("_DstBlend",1);}
                }
                else
                {
                    m.SetColor("_BaseColor",C(d["colors"]["_Color"]));
                    m.SetColor("_EmissionColor",C(d["colors"]["_EmColor"])*F(d["floats"]["_EmPower"],1));m.EnableKeyword("_EMISSION");
                }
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

        private static GameObject Construct(JToken rig)
        {
            var nodes=new Dictionary<string,Transform>();var ts=new List<Transform>();
            foreach(var n in rig["nodes"])
            {
                var t=new GameObject((string)n["name"]).transform;int parent=I(n["parent"]);if(parent>=0)t.SetParent(ts[parent],false);
                t.localPosition=V(n["position"]);t.localRotation=Q(n["rotation"]);t.localScale=V(n["scale"]);t.gameObject.SetActive(n["active"].Value<bool>());ts.Add(t);nodes.Add((string)n["id"],t);
            }
            foreach(var r in rig["renderers"])
            {
                var go=ts[I(r["node"])].gameObject;Renderer renderer=null;string type=(string)r["type"];
                if(type=="MeshRenderer"&&r["mesh"]!=null) {go.AddComponent<MeshFilter>().sharedMesh=meshes[(string)r["mesh"]];renderer=go.AddComponent<MeshRenderer>();}
                if(type=="SkinnedMeshRenderer")
                {
                    var skin=go.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=meshes[(string)r["mesh"]];skin.bones=r["bones"].Select(v=>nodes[(string)v]).ToArray();skin.rootBone=nodes[(string)r["rootBone"]];skin.updateWhenOffscreen=true;renderer=skin;
                }
                if(type=="ParticleSystemRenderer")
                {
                    var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    EditorJsonUtility.FromJsonOverwrite(new JObject { ["ParticleSystem"]=NativeJson(r["particle"]) }.ToString(Newtonsoft.Json.Formatting.None),ps);
                    var main=ps.main;main.playOnAwake=false;
                    var pr=go.GetComponent<ParticleSystemRenderer>();EditorJsonUtility.FromJsonOverwrite(new JObject { ["ParticleSystemRenderer"]=NativeJson(r["source"]) }.ToString(Newtonsoft.Json.Formatting.None),pr);
                    if(r["particleMesh"]!=null)pr.mesh=meshes[(string)r["particleMesh"]];renderer=pr;
                }
                if(type=="LineRenderer")
                {
                    var line=go.AddComponent<LineRenderer>();EditorJsonUtility.FromJsonOverwrite(new JObject { ["LineRenderer"]=NativeJson(r["source"]) }.ToString(Newtonsoft.Json.Formatting.None),line);renderer=line;
                }
                if(!renderer)continue;
                renderer.sharedMaterials=r["materials"].Select(v=>materials[(string)v]).ToArray();renderer.enabled=r["enabled"].Value<bool>();
                renderer.shadowCastingMode=type=="MeshRenderer"||type=="SkinnedMeshRenderer"?ShadowCastingMode.On:ShadowCastingMode.Off;
            }
            ts[0].localPosition=Vector3.zero;ts[0].localRotation=Quaternion.identity;return ts[0].gameObject;
        }

        private static void ImportClips()
        {
            clips.Clear();
            foreach(var entry in source["clips"])
            {
                var d=Read((string)entry["path"]);string name=(string)d["name"];
                var clip=new AnimationClip {name=name,frameRate=F(d["frameRate"]),legacy=false};
                foreach(var c in d["curves"])
                {
                    float[] k=c["keys"].ToObject<float[]>();var keys=new Keyframe[k.Length/4];
                    for(int i=0;i<keys.Length;i++)keys[i]=new Keyframe(k[i*4],k[i*4+1],Mathf.Abs(k[i*4+2])>1e20f?float.PositiveInfinity:k[i*4+2],Mathf.Abs(k[i*4+3])>1e20f?float.PositiveInfinity:k[i*4+3]);
                    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve((string)c["path"],typeof(Transform),(string)c["property"]),new AnimationCurve(keys));
                }
                var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=name.Contains("Run")||name.Contains("Idle")||name.Contains("Sprint")||name.Contains("Air");settings.stopTime=F(d["length"]);AnimationUtility.SetAnimationClipSettings(clip,settings);
                // Native Mecanim compressed Euler bindings use XYZ (qZ*qY*qX). The
                // editor's SetEditorCurve defaults to ZXY, which twists arms and guns.
                // Confirmed against the original clip loaded read-only from its bundle.
                var native=JObject.Parse(EditorJsonUtility.ToJson(clip));
                foreach(var e in native["AnimationClip"]["m_EulerCurves"])e["curve"]["m_RotationOrder"]=0;
                EditorJsonUtility.FromJsonOverwrite(native.ToString(Newtonsoft.Json.Formatting.None),clip);
                clip.EnsureQuaternionContinuity();clips[name.Split('|').Last()]=Save(clip,Generated+"/Animations/"+(string)entry["id"]+".anim");
            }
        }

        private static AnimatorController BuildController(GameObject model)
        {
            string path=Generated+"/突击队员.controller";
            var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(path)??AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.layers=Array.Empty<AnimatorControllerLayer>();ctrl.parameters=Array.Empty<AnimatorControllerParameter>();
            foreach(var a in AssetDatabase.LoadAllAssetsAtPath(path))if(a!=ctrl)Object.DestroyImmediate(a,true);
            ctrl.AddParameter("MoveX",AnimatorControllerParameterType.Float);ctrl.AddParameter("MoveY",AnimatorControllerParameterType.Float);
            var sm=new AnimatorStateMachine {name="基础移动",hideFlags=HideFlags.HideInHierarchy};AssetDatabase.AddObjectToAsset(sm,ctrl);
            var tree=new BlendTree {name="原版四向移动",blendType=BlendTreeType.FreeformDirectional2D,blendParameter="MoveX",blendParameterY="MoveY",useAutomaticThresholds=false};AssetDatabase.AddObjectToAsset(tree,ctrl);
            tree.AddChild(clips["Idle, Single"],Vector2.zero);tree.AddChild(clips["RunForward"],Vector2.up);tree.AddChild(clips["RunBackwards"],Vector2.down);tree.AddChild(clips["RunLeft"],Vector2.left);tree.AddChild(clips["RunRight"],Vector2.right);
            var move=sm.AddState("Move");move.motion=tree;sm.defaultState=move;
            foreach(string state in new[]{"Sprint","Jump","AirUp","AirDown","RollForward","RollBackward","RollLeft","RollRight"})
            {var s=sm.AddState(state);s.motion=clips[state=="Sprint"?"SprintForward":state];if(state.StartsWith("Roll"))s.speed=s.motion.averageDuration/.4f;}
            ctrl.layers=new[]{new AnimatorControllerLayer {name="Body",stateMachine=sm,defaultWeight=1}};
            for(int i=0;i<2;i++)
            {
                string side=i==0?"Left":"Right",suffix=i==0?".l":".r";
                var mask=new AvatarMask {name=side+"Arm"};mask.AddTransformPath(model.transform,true);
                for(int j=0;j<mask.transformCount;j++)mask.SetTransformActive(j,mask.GetTransformPath(j).Contains("upper_arm"+suffix));
                for(int j=0;j<(int)AvatarMaskBodyPart.LastBodyPart;j++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)j,false);
                AssetDatabase.AddObjectToAsset(mask,ctrl);
                var layer=new AnimatorStateMachine {name=side+"Fire",hideFlags=HideFlags.HideInHierarchy};AssetDatabase.AddObjectToAsset(layer,ctrl);
                var empty=layer.AddState("Rest");layer.defaultState=empty;var fire=layer.AddState("Fire"+side);fire.motion=clips["FirePistol, "+side];fire.speed=fire.motion.averageDuration/.15f;
                var transition=fire.AddTransition(empty);transition.hasExitTime=true;transition.exitTime=1;transition.duration=.035f;
                var layers=ctrl.layers.ToList();layers.Add(new AnimatorControllerLayer {name=side+"Arm",stateMachine=layer,avatarMask=mask,defaultWeight=1,blendingMode=AnimatorLayerBlendingMode.Override});ctrl.layers=layers.ToArray();
            }
            EditorUtility.SetDirty(ctrl);return ctrl;
        }
    }
}

