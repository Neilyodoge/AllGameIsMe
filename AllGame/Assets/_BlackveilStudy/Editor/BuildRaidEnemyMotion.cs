using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BlackveilStudy
{
    public static class BuildRaidEnemyMotion
    {
        const string Root = "Assets/_BlackveilStudy";
        const string Output = Root + "/Art/EnemyMotion/Generated";
        [Serializable] public class Manifest { public Enemy[] enemies; }
        [Serializable] class ProjectileManifest { public Node[] nodes; public ProjectileComponent[] components; }
        [Serializable] class ProjectileComponent { public int node, sourceId, builtinMeshId; public int[] subEmitterIds; public string type, path; public MaterialData[] materials; }
        [Serializable] public class Node { public string name; public int id, parent; public float[] position, rotation, scale; public bool active; }
        [Serializable] public class MaterialData { public string name, @base, normal, mask; public int sourceId; public float[] color; }
        [Serializable] public class ClipRef { public string name, path; public int sourceId; }
        [Serializable] public class Enemy
        {
            public string kind, displayName, meshPath;
            public int sourceId, animatorNode, meshNode, rootBone;
            public int[] bones;
            public Node[] nodes;
            public ClipRef[] clips;
            public MaterialData[] materials;
            public float capsuleRadius, capsuleHeight;
            public float[] capsuleCenter;
            public ControllerData controller;
            public RaidEnemyMotionProfile.Tuning tuning;
        }
        [Serializable] public class MeshData
        {
            public string name;
            public float[] vertices, normals, uv, tangents, bindposes, boneWeights;
            public int[] boneIndices;
            public SubMesh[] submeshes;
        }
        [Serializable] public class SubMesh { public int[] triangles; }
        [Serializable] public class ClipData { public string name; public float length, frameRate; public bool loop; public CurveData[] curves; }
        [Serializable] public class CurveData { public string path, property; public float[] keys; }
        [Serializable] public class ControllerData { public Parameter[] parameters; public Layer[] layers; }
        [Serializable] public class Parameter { public string name; public int type; public float value; }
        [Serializable] public class Layer { public string name; public float weight; public int blending, defaultState; public State[] states; public Transition[] anyTransitions; }
        [Serializable] public class State { public string name; public float speed, cycleOffset; public bool writeDefaults; public MotionData[] motions; public Transition[] transitions; }
        [Serializable] public class MotionData { public int clipId; public int[] children; public string parameter; public float[] thresholds; }
        [Serializable] public class Condition { public string parameter; public int mode; public float threshold; }
        [Serializable] public class Transition
        {
            public int destination, interruption;
            public float duration, offset, exitTime;
            public bool hasExitTime, fixedDuration, ordered, canSelf;
            public Condition[] conditions;
        }

        static T Read<T>(string path) => JsonUtility.FromJson<T>(File.ReadAllText(path));
        static Vector3 V(float[] a, int i = 0) => new Vector3(a[i], a[i + 1], a[i + 2]);
        static Vector3[] Vectors(float[] a) => Enumerable.Range(0, a.Length / 3).Select(i => V(a, i * 3)).ToArray();
        static T Save<T>(T value, string path) where T : UnityEngine.Object
        {
            T old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, old);
            UnityEngine.Object.DestroyImmediate(value);
            EditorUtility.SetDirty(old); return old;
        }

        [MenuItem("黑纱掠袭/小怪/重建原版骨骼、动作与配置")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("请先停止运行模式");
            Directory.CreateDirectory(Output);
            Directory.CreateDirectory(Root + "/Resources/BlackveilEnemies");
            Directory.CreateDirectory(Root + "/Prefabs/Enemies");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var manifest = Read<Manifest>(Root + "/Art/EnemyMotion/manifest.json");
            foreach (Enemy source in manifest.enemies) BuildEnemy(source);
            BuildProjectile();
            AssetDatabase.SaveAssets();
            Debug.Log("已重建三种原版小怪、27 段骨骼动作与三套状态机。");
        }

        static void BuildEnemy(Enemy e)
        {
            var clips = new Dictionary<int, AnimationClip>();
            foreach (ClipRef reference in e.clips)
            {
                ClipData src = Read<ClipData>(reference.path);
                var clip = new AnimationClip { name = src.name, frameRate = src.frameRate };
                foreach (CurveData c in src.curves)
                {
                    var keys = new Keyframe[c.keys.Length / 4];
                    for (int i = 0; i < keys.Length; ++i)
                    {
                        int k = i * 4;
                        keys[i] = new Keyframe(c.keys[k], c.keys[k + 1], c.keys[k + 2],
                            c.keys[k + 3] > 1e25f ? float.PositiveInfinity : c.keys[k + 3]);
                    }
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(c.path, typeof(Transform), c.property), new AnimationCurve(keys));
                }
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = src.loop;
                settings.startTime = 0;
                settings.stopTime = Mathf.Max(src.length, 0.001f);
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                clips.Add(reference.sourceId, Save(clip, Output + "/" + e.kind + "_" + reference.sourceId + ".anim"));
            }
            AnimatorController controller = BuildController(e, clips);
            MeshData md = Read<MeshData>(e.meshPath);
            var mesh = new Mesh { name = md.name, vertices = Vectors(md.vertices), normals = Vectors(md.normals) };
            mesh.uv = Enumerable.Range(0, md.uv.Length / 2).Select(i => new Vector2(md.uv[i * 2], md.uv[i * 2 + 1])).ToArray();
            mesh.tangents = Enumerable.Range(0, md.tangents.Length / 4).Select(i => new Vector4(md.tangents[i*4], md.tangents[i*4+1], md.tangents[i*4+2], md.tangents[i*4+3])).ToArray();
            var weights = new BoneWeight[mesh.vertexCount];
            for (int i = 0; i < weights.Length; i++)
            {
                int k = i * 4;
                weights[i] = new BoneWeight { boneIndex0=md.boneIndices[k], boneIndex1=md.boneIndices[k+1], boneIndex2=md.boneIndices[k+2], boneIndex3=md.boneIndices[k+3],
                    weight0=md.boneWeights[k], weight1=md.boneWeights[k+1], weight2=md.boneWeights[k+2], weight3=md.boneWeights[k+3] };
            }
            mesh.boneWeights = weights;
            var binds = new Matrix4x4[md.bindposes.Length / 16];
            for (int i = 0; i < binds.Length; i++)
                for (int row = 0; row < 4; row++)
                    for (int col = 0; col < 4; col++) binds[i][row, col] = md.bindposes[i*16+row*4+col];
            mesh.bindposes = binds; mesh.subMeshCount = md.submeshes.Length;
            for (int i = 0; i < md.submeshes.Length; i++) mesh.SetTriangles(md.submeshes[i].triangles, i);
            mesh.RecalculateBounds(); mesh = Save(mesh, Output + "/" + e.kind + ".asset");
            var transforms = new Transform[e.nodes.Length];
            GameObject root = null;
            try
            {
                for (int i = 0; i < e.nodes.Length; i++)
                {
                    Node node = e.nodes[i]; var go = new GameObject(node.name); transforms[i] = go.transform;
                    if (i == 0) root = go;
                    if (node.parent >= 0) go.transform.SetParent(transforms[node.parent], false);
                    go.transform.localPosition = i == 0 ? Vector3.zero : V(node.position);
                    go.transform.localRotation = new Quaternion(node.rotation[0], node.rotation[1], node.rotation[2], node.rotation[3]);
                    go.transform.localScale = V(node.scale); go.SetActive(node.active);
                }
                var skin = transforms[e.meshNode].gameObject.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh = mesh; skin.bones = e.bones.Select(i => transforms[i]).ToArray(); skin.rootBone = transforms[e.rootBone];
                skin.updateWhenOffscreen = true;
                skin.sharedMaterials = e.materials.Select(BuildMaterial).ToArray();
                var animator = transforms[e.animatorNode].gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var rig = root.AddComponent<RaidEnemyRig>(); rig.nodes = transforms; rig.animator = animator; rig.body = skin;
                string prefabPath = Root + "/Prefabs/Enemies/" + e.displayName + "·原版动作.prefab";
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                var profile = ScriptableObject.CreateInstance<RaidEnemyMotionProfile>();
                profile.kind = (RaidEnemy.Kind)Enum.Parse(typeof(RaidEnemy.Kind), e.kind); profile.displayName = e.displayName;
                profile.sourceId = e.sourceId; profile.visualPrefab = prefab; profile.tuning = e.tuning;
                profile.capsuleRadius = e.capsuleRadius; profile.capsuleHeight = e.capsuleHeight; profile.capsuleCenter = V(e.capsuleCenter);
                Save(profile, Root + "/Resources/BlackveilEnemies/" + e.kind + ".asset");
            }
            finally { if (root != null) UnityEngine.Object.DestroyImmediate(root); }
        }

        static Material BuildMaterial(MaterialData src)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = src.name };
            mat.SetColor("_BaseColor", new Color(src.color[0], src.color[1], src.color[2], src.color[3]));
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(src.@base));
            if (!string.IsNullOrEmpty(src.normal))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(src.normal);
                if (importer.textureType != TextureImporterType.NormalMap) { importer.textureType = TextureImporterType.NormalMap; importer.SaveAndReimport(); }
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(src.normal)); mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", 0.2f);
            return Save(mat, Output + "/" + src.sourceId + ".mat");
        }

        static AnimatorController BuildController(Enemy e, Dictionary<int, AnimationClip> clips)
        {
            string path = Output + "/" + e.kind + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) { controller = new AnimatorController(); AssetDatabase.CreateAsset(controller, path); }
            // Replace only generated subassets, retaining the controller GUID.
            controller.layers = Array.Empty<AnimatorControllerLayer>();
            foreach (var child in AssetDatabase.LoadAllAssetsAtPath(path))
                if (child != controller) UnityEngine.Object.DestroyImmediate(child, true);
            controller.parameters = e.controller.parameters.Select(p => new AnimatorControllerParameter {
                name=p.name, type=(AnimatorControllerParameterType)p.type, defaultFloat=p.value, defaultInt=(int)p.value, defaultBool=p.value!=0 }).ToArray();
            var layers = new List<AnimatorControllerLayer>();
            foreach (Layer src in e.controller.layers)
            {
                var machine = new AnimatorStateMachine { name = src.name, hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(machine, controller);
                var states = new AnimatorState[src.states.Length];
                for (int i = 0; i < states.Length; i++)
                {
                    State s = src.states[i]; states[i] = machine.AddState(s.name);
                    states[i].speed=s.speed; states[i].cycleOffset=s.cycleOffset; states[i].writeDefaultValues=s.writeDefaults;
                    if (s.motions.Length > 0) states[i].motion = BuildMotion(s.motions, 0, clips, controller);
                }
                machine.defaultState = states[src.defaultState];
                for (int i = 0; i < states.Length; i++)
                    foreach (Transition t in src.states[i].transitions) SetTransition(states[i].AddTransition(states[t.destination]), t);
                foreach (Transition t in src.anyTransitions) SetTransition(machine.AddAnyStateTransition(states[t.destination]), t);
                layers.Add(new AnimatorControllerLayer { name=src.name, stateMachine=machine, defaultWeight=src.weight,
                    blendingMode=(AnimatorLayerBlendingMode)src.blending });
            }
            controller.layers = layers.ToArray(); EditorUtility.SetDirty(controller); return controller;
        }

        static Motion BuildMotion(MotionData[] all, int index, Dictionary<int, AnimationClip> clips, AnimatorController owner)
        {
            MotionData m=all[index];
            if (m.children.Length == 0) return m.clipId == 0 ? null : clips[m.clipId];
            var blend = new BlendTree { name="原版移动混合", blendType=BlendTreeType.Simple1D, blendParameter=m.parameter, useAutomaticThresholds=false };
            AssetDatabase.AddObjectToAsset(blend, owner);
            for (int i=0;i<m.children.Length;i++) blend.AddChild(BuildMotion(all,m.children[i],clips,owner),m.thresholds[i]);
            return blend;
        }

        static void SetTransition(AnimatorStateTransition dst, Transition src)
        {
            dst.duration=src.duration; dst.offset=src.offset; dst.exitTime=src.exitTime; dst.hasExitTime=src.hasExitTime;
            dst.hasFixedDuration=src.fixedDuration; dst.interruptionSource=(TransitionInterruptionSource)src.interruption;
            dst.orderedInterruption=src.ordered; dst.canTransitionToSelf=src.canSelf;
            foreach (Condition c in src.conditions) dst.AddCondition((AnimatorConditionMode)c.mode,c.threshold,c.parameter);
        }

        static void BuildProjectile()
        {
            var src=Read<ProjectileManifest>(Root+"/Art/EnemyMotion/projectile_manifest.json");
            var nodes=new GameObject[src.nodes.Length];
            var components=new Dictionary<int,Component>();
            try
            {
                for(int i=0;i<nodes.Length;i++)
                {
                    Node n=src.nodes[i]; var go=new GameObject(n.name); nodes[i]=go;
                    if(n.parent>=0)go.transform.SetParent(nodes[n.parent].transform,false);
                    go.transform.localPosition=V(n.position);go.transform.localScale=V(n.scale);
                    go.transform.localRotation=new Quaternion(n.rotation[0],n.rotation[1],n.rotation[2],n.rotation[3]);go.SetActive(n.active);
                }
                foreach(var c in src.components)
                {
                    var go=nodes[c.node]; Component component;
                    if(c.type=="ParticleSystem")
                    {
                        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);component=ps;
                    }
                    else if(c.type=="ParticleSystemRenderer")component=go.GetComponent<ParticleSystemRenderer>();
                    else component=go.AddComponent<TrailRenderer>();
                    EditorJsonUtility.FromJsonOverwrite(File.ReadAllText(c.path),component);
                    components[c.sourceId]=component;
                    if(component is ParticleSystemRenderer pr && c.builtinMeshId!=0)
                    {
                        // Resolve by verified built-in file ID, never by visual resemblance.
                        foreach(PrimitiveType kind in Enum.GetValues(typeof(PrimitiveType)))
                        {
                            var primitive=GameObject.CreatePrimitive(kind);
                            try {
                                var builtIn=primitive.GetComponent<MeshFilter>().sharedMesh;
                                if(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(builtIn,out string guid,out long id) && id==c.builtinMeshId)pr.mesh=builtIn;
                            } finally {UnityEngine.Object.DestroyImmediate(primitive);}
                        }
                        if(pr.mesh==null)throw new InvalidDataException("Original built-in mesh missing: "+c.builtinMeshId);
                    }
                    if(component is Renderer renderer)
                    {
                        renderer.sharedMaterials=c.materials.Select(m=> {
                            var material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) {name=m.name};
                            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(m.@base));
                            material.SetColor("_BaseColor",new Color(m.color[0],m.color[1],m.color[2],m.color[3]));
                            material.SetFloat("_Surface",1);material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                            material.SetFloat("_DstBlend",(float)(m.name.Contains("Additive") ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
                            material.SetFloat("_ZWrite",0);material.SetFloat("_Cull",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3000;
                            return Save(material,Output+"/Projectile_"+m.sourceId+".mat");
                        }).ToArray();
                    }
                }
                foreach(var c in src.components)
                    if(c.type=="ParticleSystem" && c.subEmitterIds.Length>0)
                    {
                        var ps=(ParticleSystem)components[c.sourceId]; var sub=ps.subEmitters;
                        for(int i=0;i<c.subEmitterIds.Length;i++)
                            if(c.subEmitterIds[i]!=0)sub.SetSubEmitterSystem(i,(ParticleSystem)components[c.subEmitterIds[i]]);
                    }
                PrefabUtility.SaveAsPrefabAsset(nodes[0],Root+"/Resources/BlackveilEnemies/诅咒魔书·旋转弹幕.prefab");
            }
            finally {if(nodes[0]!=null)UnityEngine.Object.DestroyImmediate(nodes[0]);}
        }
    }
}
