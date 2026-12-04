using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace RiskOfRainStudy
{
    public static partial class BuildRorStudy
    {
        public const string Root = "Assets/_RiskOfRain2Study";
        public const string ScenePath = Root + "/Scenes/雨中冒险2·地图随机与小怪展示.unity";
        const string Generated = Root + "/Generated";
        [Serializable] class Catalog { public MeshRef[] meshes; public Mat[] materials; public Enemy[] enemies; }
        [Serializable] class MeshRef { public string path, binary; }
        [Serializable] class Slot { public string property, path; public float[] scale, offset; }
        [Serializable] class FloatValue { public string property; public float value; }
        [Serializable] class ColorValue { public string property; public float[] value; }
        [Serializable] class Mat
        {
            public string path, name, shaderName; public Slot @base, normal, emission; public Slot[] allTextures;
            public FloatValue[] floatProperties; public ColorValue[] colorProperties;
            public float[] baseColor, emissionColor; public bool alphaClip, transparent;
            public float cutoff, smoothness, metallic; public int cull, renderQueue, srcBlend, dstBlend;
        }
        [Serializable] class Node
        {
            public string id, parent, name; public bool active, hasRenderer, hasLight;
            public float[] position, rotation, scale; public Render renderer; public Lamp light; public Collision[] colliders;
        }
        [Serializable] class Render { public string mesh; public string[] materials; public bool skinned, enabled, receiveShadows; public int castShadows, staticFirst, staticCount; public float[] lightmapOffset; }
        [Serializable] class Lamp { public int type, shadows; public bool enabled; public float[] color; public float intensity, range, spotAngle, innerSpotAngle; }
        [Serializable] class Collision { public string kind, mesh; public bool trigger, enabled, convex; public float[] center, size; public float radius, height; public int direction; }
        [Serializable] class Lighting { public int ambientMode; public float[] ambientSkyColor, ambientProbe, fogColor; public bool fog; public float fogDensity; }
        [Serializable] class Toggle { public int min, max; public string[] ids; }
        [Serializable] class EnableEvent { public string owner; public EnableCall[] calls; }
        [Serializable] class EnableCall { public string target; public bool active; }
        [Serializable] class SourceLod { public string node; public float size; public float[] reference; public LodLevel[] levels; }
        [Serializable] class LodLevel { public float height; public string[] nodes; }
        [Serializable] class GraphNode { public Vector3 position; public int forbiddenHulls, gateIndex, flags; }
        [Serializable] class GraphValues { public GraphNode[] nodes; }
        [Serializable] class Graph { public GraphValues values; }
        [Serializable] class Graphs { public Graph groundNodes, airNodes; }
        [Serializable] class SceneData { public Node[] nodes; public Lighting lighting; public Toggle[] toggleGroups; public EnableEvent[] enableEvents; public SourceLod[] lods; public Graphs nodeGraphs; public string[] spawnPoints, disableOnStart; }
        [Serializable] class RigNode { public string name; public int parent; public float[] position, rotation, scale; public bool active; }
        [Serializable] class Skin { public int node, rootBone; public int[] bones; public string mesh; public string[] materials; }
        [Serializable] class ClipRef { public string name, id, path; public float length; }
        [Serializable] class Enemy { public string key, label; public RigNode[] nodes; public Skin[] skins; public ClipRef[] clips; }
        [Serializable] class SkinMesh { public string name; public float[] vertices, normals, uv, tangents, bindposes, boneWeights; public int[] boneIndices; public Submesh[] submeshes; }
        [Serializable] class Submesh { public int[] triangles; }
        [Serializable] class ClipData { public string name; public float length, frameRate; public bool loop; public CurveData[] curves; }
        [Serializable] class CurveData { public string path, property; public float[] keys; }
        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        static T Read<T>(string path) => JsonUtility.FromJson<T>(File.ReadAllText(path));
        static Vector3 V(float[] a, int i = 0) => new Vector3(a[i], a[i + 1], a[i + 2]);
        static Vector2 V2(float[] a) => new Vector2(a[0], a[1]);
        static Color C(float[] a) => new Color(a[0], a[1], a[2], a[3]);
        static Quaternion Q(float[] a) => new Quaternion(a[0], a[1], a[2], a[3]);
        static Vector3[] Vectors(float[] a) => Enumerable.Range(0, a.Length / 3).Select(i => V(a, i * 3)).ToArray();
        static T Save<T>(T value, string path) where T : Object
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, old); Object.DestroyImmediate(value); EditorUtility.SetDirty(old); return old;
        }
        static string Name(string key) => Path.GetFileName(Path.GetDirectoryName(key)) + "_" + Path.GetFileNameWithoutExtension(key);

        [MenuItem("雨中冒险2/生成地图随机与小怪展示")]
        static void BuildMenu() => Debug.Log(Build());
        [MenuItem("雨中冒险2/打开展示场景")]
        static void OpenMenu() => GameRenderConfigurationSwitcher.SwitchAndOpen("RiskOfRain2");
        public static string Build()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) throw new InvalidOperationException("需在编辑模式完成编译后生成");
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("当前场景有未保存编辑，请先保存");
            foreach (string dir in new[] { "Generated/Meshes", "Generated/Materials", "Generated/Animations", "Prefabs", "Scenes", "Rendering" }) Directory.CreateDirectory(Root + "/" + dir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var catalog = Read<Catalog>(Root + "/Source/catalog.json");
            Meshes.Clear(); Materials.Clear();
            foreach (var m in catalog.meshes) Meshes[m.path] = ReadBinaryMesh(m.binary);
            foreach (var m in catalog.materials) Materials[m.path] = BuildMaterial(m);
            GameObject[] prefabs = catalog.enemies.Select(BuildEnemy).ToArray();
            var src = Read<SceneData>(Root + "/Source/scene.json");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var map = new GameObject("远方栖木 · 原版场景层级");
            var nodes = src.nodes.ToDictionary(n => n.id, n => new GameObject(n.name));
            foreach (var n in src.nodes)
            {
                var t = nodes[n.id].transform;
                t.SetParent(nodes.TryGetValue(n.parent, out var parent) ? parent.transform : map.transform, false);
                t.localPosition = V(n.position); t.localRotation = Q(n.rotation); t.localScale = V(n.scale);
                t.gameObject.SetActive(n.active);
            }
            int renderers = 0, omittedSkins = 0, omittedFx = 0, colliders = 0;
            var matInfo = catalog.materials.ToDictionary(m => m.path);
            foreach (var n in src.nodes)
            {
                var go = nodes[n.id];
                if (n.hasRenderer && n.renderer != null)
                {
                    var r = n.renderer;
                    if (r.skinned) omittedSkins++;
                    // Source projector/particle-volume materials need their original renderer, not an opaque cube.
                    else if (r.materials.Any(p => string.IsNullOrEmpty(p) || matInfo[p].shaderName.Contains("Decal") || matInfo[p].name.Contains("EditorTemporary"))) omittedFx++;
                    else if (!string.IsNullOrEmpty(r.mesh))
                    {
                        var mesh = Meshes[r.mesh];
                        if (r.staticCount > 0)
                        {
                            var st = r.lightmapOffset;
                            string staticPath = Generated + "/Meshes/Static_" + n.id + ".asset";
                            mesh = AssetDatabase.LoadAssetAtPath<Mesh>(staticPath) ?? Save(SliceStaticMesh(mesh, r.staticFirst, r.staticCount, go.transform.worldToLocalMatrix, go.transform.localToWorldMatrix, new Vector4(st[0], st[1], st[2], st[3])), staticPath);
                        }
                        go.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = r.materials.Select(p => Materials[p]).ToArray();
                        mr.enabled = r.enabled; mr.shadowCastingMode = (ShadowCastingMode)r.castShadows; mr.receiveShadows = r.receiveShadows; renderers++;
                    }
                }
                if (n.hasLight)
                {
                    var l = go.AddComponent<Light>(); var p = n.light; l.type = (LightType)p.type; l.color = C(p.color); l.intensity = p.intensity;
                    l.range = p.range; l.spotAngle = p.spotAngle; l.innerSpotAngle = p.innerSpotAngle; l.enabled = p.enabled; l.shadows = (LightShadows)p.shadows;
                }
                if (n.colliders != null) foreach (var p in n.colliders)
                {
                    Collider c = null;
                    if (p.kind == "BoxCollider") { var a = go.AddComponent<BoxCollider>(); a.center = V(p.center); a.size = V(p.size); c = a; }
                    if (p.kind == "SphereCollider") { var a = go.AddComponent<SphereCollider>(); a.center = V(p.center); a.radius = p.radius; c = a; }
                    if (p.kind == "CapsuleCollider") { var a = go.AddComponent<CapsuleCollider>(); a.center = V(p.center); a.radius = p.radius; a.height = p.height; a.direction = p.direction; c = a; }
                    if (p.kind == "MeshCollider" && !string.IsNullOrEmpty(p.mesh)) { var a = go.AddComponent<MeshCollider>(); a.sharedMesh = Meshes[p.mesh]; a.convex = p.convex; c = a; }
                    if (c != null) { c.isTrigger = p.trigger; c.enabled = p.enabled; colliders++; }
                }
            }
            foreach (var entry in src.lods)
            {
                var lod = nodes[entry.node].AddComponent<LODGroup>(); lod.size = entry.size; lod.localReferencePoint = V(entry.reference);
                lod.SetLODs(entry.levels.Select(l => new LOD(l.height, l.nodes.Select(id => nodes[id].GetComponent<Renderer>()).Where(r => r != null).ToArray())).ToArray());
            }
            foreach (string id in src.disableOnStart) nodes[id].SetActive(false);
            var layout = map.AddComponent<RorLayoutRandomizer>();
            string[] groupLabels = { "遗迹柱体", "桥梁完整／断裂", "下层门开／关", "蝾螈祭坛" };
            layout.groups = src.toggleGroups.Select((g, i) => new RorLayoutRandomizer.Group { label = groupLabels[i], min = g.min, max = g.max, objects = g.ids.Select(id => nodes[id]).ToArray() }).ToArray();
            layout.enableEvents = src.enableEvents.SelectMany(e => e.calls.Select(c => new RorLayoutRandomizer.Activation { owner = nodes[e.owner], target = nodes[c.target], active = c.active })).ToArray();
            layout.groundNodes = src.nodeGraphs.groundNodes.values.nodes.Select(n => n.position).ToArray();
            layout.airNodes = src.nodeGraphs.airNodes.values.nodes.Select(n => n.position).ToArray(); layout.Apply();
            RenderSettings.ambientMode = (AmbientMode)src.lighting.ambientMode; RenderSettings.ambientLight = C(src.lighting.ambientSkyColor);
            var probe = new SphericalHarmonicsL2(); for (int c = 0; c < 3; c++) for (int j = 0; j < 9; j++) probe[c, j] = src.lighting.ambientProbe[c * 9 + j]; RenderSettings.ambientProbe = probe;
            RenderSettings.fog = src.lighting.fog; RenderSettings.fogColor = C(src.lighting.fogColor); RenderSettings.fogDensity = src.lighting.fogDensity;
            var camera = new GameObject("展示镜头").AddComponent<Camera>(); camera.tag = "MainCamera"; camera.fieldOfView = 60; camera.nearClipPlane = .1f; camera.farClipPlane = 1000;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.20f, .26f, .34f); camera.allowHDR = true;
            camera.gameObject.AddComponent<AudioListener>(); camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var panel = new GameObject("地图随机与小怪控制").AddComponent<RorStudyShowcase>(); panel.layout = layout; panel.view = camera;
            panel.chineseFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Art/Fonts/原版中文.otf");
            if (panel.chineseFont == null) panel.chineseFont = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 16);
            // Original ground-node 180: raycast-verified level ground over a 12 x 12 metre area.
            Vector3 origin = layout.groundNodes[180];
            Physics.SyncTransforms();
            panel.enemies = new RorEnemyDemo[prefabs.Length];
            for (int i = 0; i < prefabs.Length; i++)
            {
                var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i]); enemy.name = catalog.enemies[i].label + " · 原版动作";
                Vector3 pos = origin + new Vector3((i - 1) * 5, 0, 0);
                if (Physics.Raycast(pos + Vector3.up * 4, Vector3.down, out var hit, 8, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;
                if (i == 2) pos.y += 2;
                enemy.transform.position = pos; enemy.transform.rotation = Quaternion.identity; panel.enemies[i] = enemy.GetComponent<RorEnemyDemo>();
            }
            var points = new List<Transform>();
            foreach (var groupIndex in new[] { 1, 2 })
            {
                var roots = groupIndex == 1 ? layout.enableEvents.Where(e => layout.groups[1].objects.Contains(e.owner)).Select(e => e.target).Distinct() : layout.groups[groupIndex].objects.AsEnumerable();
                var objects = roots.SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).ToArray();
                var b = objects[0].bounds; foreach (var r in objects) b.Encapsulate(r.bounds);
                var t = new GameObject(groupIndex == 1 ? "桥梁观察位" : "下层门观察位").transform;
                t.position = b.center + new Vector3(0, Mathf.Max(8, b.extents.magnitude * .7f), Mathf.Max(15, b.extents.magnitude * 1.7f)); t.LookAt(b.center); points.Add(t);
            }
            var overview = new GameObject("全景观察位").transform; overview.position = origin + new Vector3(0, 130, 130); overview.LookAt(origin); points.Add(overview); panel.viewpoints = points.ToArray();
            panel.Focus(panel.enemies[1].transform.position, 14);
            EditorSceneManager.SaveScene(scene, ScenePath); GameRenderConfigurationSwitcher.SwitchRiskOfRain2();
            SetupVolume();
            EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            var report = new { scene = ScenePath, objects = nodes.Count, renderers, omittedSkins, omittedFx, colliders, lodGroups = src.lods.Length, clips = catalog.enemies.Sum(e => e.clips.Length) };
            Directory.CreateDirectory("Logs/RiskOfRain2"); string text = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented); File.WriteAllText("Logs/RiskOfRain2/build.json", text);
            return text;
        }

        static Material BuildMaterial(Mat s)
        {
            var m = new Material(Shader.Find(s.shaderName.Contains("Triplanar Terrain Blend") ? "RiskOfRainStudy/Terrain" : "Universal Render Pipeline/Lit")) { name = s.name };
            m.SetColor("_BaseColor", C(s.baseColor));
            // A missing main texture means white in the source shader. Never use a normal or ramp as albedo.
            SetTexture(m, "_BaseMap", s.allTextures.FirstOrDefault(t => t.property == "_MainTex"));
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", s.smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", s.metallic);
            m.SetFloat("_Cull", s.cull);
            bool foliage = s.shaderName.Contains("Speedtree") || s.shaderName.Contains("Waving Grass");
            if (foliage || s.alphaClip) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", s.cutoff); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; m.SetOverrideTag("RenderType", "TransparentCutout"); if (foliage) m.SetFloat("_Cull", 0); }
            if (!string.IsNullOrEmpty(s.normal.path))
            {
                var ti = AssetImporter.GetAtPath(s.normal.path) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
                SetTexture(m, "_BumpMap", s.normal); m.EnableKeyword("_NORMALMAP");
                var strength = s.floatProperties.FirstOrDefault(f => f.property == "_NormalStrength");
                if (strength != null) m.SetFloat("_BumpScale", strength.value);
            }
            var emission = s.colorProperties.FirstOrDefault(p => p.property == "_EmColor");
            var emissionColor = emission == null ? C(s.emissionColor) : C(emission.value);
            if (emissionColor.maxColorComponent > 0)
            { m.SetColor("_EmissionColor", emissionColor); SetTexture(m, "_EmissionMap", s.emission); m.EnableKeyword("_EMISSION"); }
            if (s.shaderName.Contains("Triplanar Terrain Blend"))
            {
                foreach (var tex in s.allTextures) SetTexture(m, tex.property, tex);
                foreach (var f in s.floatProperties) if (m.HasProperty(f.property)) m.SetFloat(f.property, f.value);
            }
            if (s.transparent || s.shaderName.Contains("Cloud"))
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
            }
            return Save(m, Generated + "/Materials/" + Name(s.path) + ".mat");
        }
        static void SetTexture(Material m, string key, Slot slot)
        { if (slot == null || !m.HasProperty(key) || string.IsNullOrEmpty(slot.path)) return; m.SetTexture(key, AssetDatabase.LoadAssetAtPath<Texture2D>(slot.path)); m.SetTextureScale(key, V2(slot.scale)); m.SetTextureOffset(key, V2(slot.offset)); }

        static GameObject BuildEnemy(Enemy e)
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var reference in e.clips)
            {
                var s = Read<ClipData>(reference.path); var clip = new AnimationClip { name = s.name, frameRate = s.frameRate };
                foreach (var c in s.curves)
                {
                    var keys = new Keyframe[c.keys.Length / 4];
                    for (int i = 0; i < keys.Length; i++) { int k = i * 4; keys[i] = new Keyframe(c.keys[k], c.keys[k + 1], c.keys[k + 2], c.keys[k + 3]); }
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(c.path, typeof(Transform), c.property), new AnimationCurve(keys));
                }
                var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = s.loop; settings.stopTime = s.length; AnimationUtility.SetAnimationClipSettings(clip, settings);
                clip.EnsureQuaternionContinuity(); clips[s.name] = Save(clip, Generated + "/Animations/" + e.key + "_" + reference.id + ".anim");
            }
            var controller = BuildController(e, clips);
            var nodes = new Transform[e.nodes.Length];
            try
            {
                for (int i = 0; i < nodes.Length; i++)
                {
                    var s = e.nodes[i]; var t = new GameObject(s.name).transform; nodes[i] = t;
                    if (s.parent >= 0) t.SetParent(nodes[s.parent], false); t.localPosition = V(s.position); t.localRotation = Q(s.rotation); t.localScale = V(s.scale); t.gameObject.SetActive(s.active);
                }
                foreach (var s in e.skins)
                {
                    var d = Read<SkinMesh>(s.mesh); var m = new Mesh { name = d.name, indexFormat = IndexFormat.UInt32, vertices = Vectors(d.vertices), normals = Vectors(d.normals) };
                    m.uv = Enumerable.Range(0, d.uv.Length / 2).Select(i => new Vector2(d.uv[i * 2], d.uv[i * 2 + 1])).ToArray();
                    m.tangents = Enumerable.Range(0, d.tangents.Length / 4).Select(i => new Vector4(d.tangents[i * 4], d.tangents[i * 4 + 1], d.tangents[i * 4 + 2], d.tangents[i * 4 + 3])).ToArray();
                    var poses = new Matrix4x4[d.bindposes.Length / 16]; for (int i = 0; i < poses.Length; i++) for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) poses[i][r, c] = d.bindposes[i * 16 + r * 4 + c]; m.bindposes = poses;
                    var weights = new BoneWeight[m.vertexCount];
                    for (int i = 0; i < weights.Length; i++) { int j = i * 4; weights[i] = new BoneWeight { boneIndex0 = d.boneIndices[j], boneIndex1 = d.boneIndices[j + 1], boneIndex2 = d.boneIndices[j + 2], boneIndex3 = d.boneIndices[j + 3], weight0 = d.boneWeights[j], weight1 = d.boneWeights[j + 1], weight2 = d.boneWeights[j + 2], weight3 = d.boneWeights[j + 3] }; }
                    m.boneWeights = weights; m.subMeshCount = d.submeshes.Length; for (int i = 0; i < d.submeshes.Length; i++) m.SetTriangles(d.submeshes[i].triangles, i); m.RecalculateBounds();
                    var skin = nodes[s.node].gameObject.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = Save(m, Generated + "/Meshes/" + e.key + "_skin.asset");
                    skin.bones = s.bones.Select(i => nodes[i]).ToArray(); skin.rootBone = nodes[s.rootBone]; skin.sharedMaterials = s.materials.Select(p => Materials[p]).ToArray(); skin.updateWhenOffscreen = true;
                }
                var animator = nodes[0].gameObject.AddComponent<Animator>(); animator.runtimeAnimatorController = controller; animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var demo = nodes[0].gameObject.AddComponent<RorEnemyDemo>(); demo.label = e.label; demo.kind = e.key; demo.animator = animator; demo.bodies = nodes[0].GetComponentsInChildren<Renderer>();
                string idle = e.key == "beetle" ? "|IdleLoop" : e.key == "lemurian" ? "|Idle, Single" : "|idle/Walk";
                clips.Single(p => p.Key.EndsWith(idle, StringComparison.Ordinal)).Value.SampleAnimation(nodes[0].gameObject, 0);
                return PrefabUtility.SaveAsPrefabAsset(nodes[0].gameObject, Root + "/Prefabs/" + e.label + "·原版动画.prefab");
            }
            finally { if (nodes[0] != null) Object.DestroyImmediate(nodes[0].gameObject); }
        }
        static AnimatorController BuildController(Enemy e, Dictionary<string, AnimationClip> clips)
        {
            string path = Generated + "/Animations/" + e.key + ".controller";
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.layers = Array.Empty<AnimatorControllerLayer>();
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path)) if (a != ctrl) Object.DestroyImmediate(a, true);
            ctrl.parameters = Array.Empty<AnimatorControllerParameter>();
            foreach (var trigger in new[] { "Spawn", "Idle", "Move", "Attack", "Hurt", "Death", "Bite" }) ctrl.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            var machine = new AnimatorStateMachine { name = "原版动作展示", hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(machine, ctrl);
            ctrl.layers = new[] { new AnimatorControllerLayer { name = "Body", defaultWeight = 1, stateMachine = machine } };
            var states = new Dictionary<string, AnimatorState>();
            void State(string name, string suffix, float duration = 0, bool loop = false)
            {
                var clip = clips.Single(p => p.Key.EndsWith("|" + suffix, StringComparison.Ordinal)).Value;
                var state = machine.AddState(name, new Vector3(250 * (states.Count % 3), 90 * (states.Count / 3), 0)); state.motion = clip; state.speed = duration > 0 ? clip.length / duration : 1; states[name] = state;
                if (loop) { var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, settings); }
            }
            if (e.key == "beetle") { State("Idle", "IdleLoop", 0, true); State("Spawn", "Spawn1", 5); State("Move", "RunForwardRM", 0, true); State("Attack", "Headbutt", 1.5f); State("Hurt", "Hurt1"); State("Death", "Death"); }
            if (e.key == "lemurian") { State("Idle", "Idle, Single", 0, true); State("Spawn", "Spawn", 1.2f); State("Move", "RunForwardRM", 0, true); State("Charge", "ChargeFireball", .6f); State("Fire", "FireFireball", .5f); State("Bite", "bite", 1); State("Hurt", "Hit1"); State("Death", "Death2"); }
            if (e.key == "wisp") { State("Idle", "idle/Walk", 0, true); State("Spawn", "Spawn2", 1); State("Move", "idle/Walk", 0, true); State("Charge", "chargeEmbers", 1.6f); State("Fire", "FireEmbers", 2); State("Hurt", "Hurt1"); }
            machine.defaultState = states["Spawn"];
            foreach (var pair in states)
            {
                string trigger = pair.Key == "Charge" ? "Attack" : pair.Key;
                if (pair.Key != "Fire") { var t = machine.AddAnyStateTransition(pair.Value); t.AddCondition(AnimatorConditionMode.If, 0, trigger); t.duration = .08f; t.hasFixedDuration = true; t.canTransitionToSelf = true; }
                if (pair.Key != "Idle" && pair.Key != "Move" && pair.Key != "Death")
                { var t = pair.Value.AddTransition(states[pair.Key == "Charge" ? "Fire" : "Idle"]); t.hasExitTime = true; t.exitTime = 1; t.duration = 0; }
            }
            EditorUtility.SetDirty(ctrl); return ctrl;
        }
        static void SetupVolume()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/_RenderingProfiles/RiskOfRain2/RiskOfRain2-Renderer.asset");
            if (renderer != null && !renderer.rendererFeatures.OfType<RorFogFeature>().Any())
            {
                var fog = ScriptableObject.CreateInstance<RorFogFeature>(); fog.name = "原关卡 RampFog 适配"; fog.shader = Shader.Find("Hidden/RiskOfRainStudy/RampFog");
                AssetDatabase.AddObjectToAsset(fog, renderer); renderer.rendererFeatures.Add(fog); fog.Create(); EditorUtility.SetDirty(renderer);
            }
            if (renderer != null)
            {
                var serialized = new SerializedObject(renderer); var ids = serialized.FindProperty("m_RendererFeatureMap"); ids.arraySize = renderer.rendererFeatures.Count;
                for (int i = 0; i < renderer.rendererFeatures.Count; i++)
                { AssetDatabase.TryGetGUIDAndLocalFileIdentifier(renderer.rendererFeatures[i], out string guid, out long id); ids.GetArrayElementAtIndex(i).longValue = id; }
                serialized.ApplyModifiedPropertiesWithoutUndo(); renderer.SetDirty();
            }
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root + "/Rendering/雨中冒险2·展示后期.asset");
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, Root + "/Rendering/雨中冒险2·展示后期.asset");
                var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(.15f); bloom.threshold.Override(1.2f);
                foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            }
            var volume = new GameObject("雨中冒险2 · 独立展示后期").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = profile;
        }
    }
}
