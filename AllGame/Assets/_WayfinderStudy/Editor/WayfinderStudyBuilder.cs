using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WayfinderStudy;

namespace WayfinderStudy.Editor
{
    /// <summary>Builds local study prefabs from the selected original Wayfinder exports.</summary>
    [InitializeOnLoad]
    public static class WayfinderStudyBuilder
    {
        private const string Root = "Assets/_WayfinderStudy";
        private const string Art = Root + "/Art";
        private const string Source = Root + "/Documentation/Source";
        private const string ScenePath = Root + "/Scenes/寻路者·初期高地.unity";
        private static readonly string Project = Directory.GetParent(Application.dataPath).FullName;
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        private static double nextCheck;

        [Serializable]
        private sealed class FoliageManifest
        {
            public int kept_instances;
            public FoliageSourceGroup[] groups;
        }

        [Serializable]
        private sealed class FoliageSourceGroup
        {
            public string source;
            public string instancer;
            public string prototype;
            public int offset;
            public int count;
        }

        [Serializable]
        private sealed class BuildReport
        {
            public string scene;
            public int materialCount;
            public int wingraveMeshes;
            public int nissMeshes;
            public int mapLayers;
            public int foliageGroups;
            public int foliageInstances;
            public int missingPrototypes;
            public string[] missingAssets;
        }

        static WayfinderStudyBuilder()
        {
            EditorApplication.update += TryBuildAutomatically;
        }

        private static void TryBuildAutomatically()
        {
            if (EditorApplication.timeSinceStartup < nextCheck)
                return;
            nextCheck = EditorApplication.timeSinceStartup + 15;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;
            string completed = Path.Combine(Project, Root, "Documentation/Source/editor_build_complete.json");
            string latestIdle = Path.Combine(Project, Art, "Atlas/Content/Characters/Wayfinders/Niss/Animations/Niss_NC_Idle.fbx");
            if (File.Exists(completed) && File.Exists(latestIdle) &&
                File.GetLastWriteTimeUtc(completed) >= File.GetLastWriteTimeUtc(latestIdle))
            {
                EditorApplication.update -= TryBuildAutomatically;
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Art + "/Atlas/Content/Characters/Wayfinders/Niss/Base/Mesh/Niss_Base01.fbx") == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(Art + "/Atlas/Content/Maps/World/Highlands/Overland/Highlands_OL01_Interior.fbx") == null ||
                AssetDatabase.LoadAssetAtPath<TextAsset>(Source + "/highlands_ol01_foliage.bytes") == null)
                return;
            EditorApplication.update -= TryBuildAutomatically;
            try { Build(); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        [MenuItem("Wayfinder Study/重建原版角色与初期高地")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.Combine(Project, Root, "Materials"));
            Directory.CreateDirectory(Path.Combine(Project, Root, "Materials/Terrain"));
            Directory.CreateDirectory(Path.Combine(Project, Root, "Art/TerrainBaked/Meshes"));
            Directory.CreateDirectory(Path.Combine(Project, Root, "Prefabs/Characters"));
            Directory.CreateDirectory(Path.Combine(Project, Root, "Prefabs/Maps"));
            Directory.CreateDirectory(Path.Combine(Project, Root, "Scenes"));
            AssetDatabase.Refresh();

            var report = new BuildReport();
            var missing = new List<string>();
            BuildMaterials();
            report.materialCount = Materials.Count;
            GameObject wingrave = BuildCharacter("Wingrave", "温格瑞夫", "Wingrave_Base", "Cr_NC_Idle", out report.wingraveMeshes);
            GameObject niss = BuildCharacter("Niss", "妮丝", "Niss_Base01", "Niss_NC_Idle", out report.nissMeshes);
            WayfinderBlendTreeBuilder.Build();
            GameObject map = BuildMap(report, missing);
            BuildScene(map, wingrave, niss);
            report.scene = ScenePath;
            report.missingAssets = missing.ToArray();
            var reportPath = Path.Combine(Project, Source, "editor_build_complete.json");
            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true), Encoding.UTF8);
            AssetDatabase.Refresh();
            Debug.Log($"Wayfinder OL01: {report.wingraveMeshes}+{report.nissMeshes} character meshes, {report.mapLayers} map layers, " +
                      $"{report.foliageInstances} original foliage instances; {report.missingPrototypes} missing prototypes.");
        }

        private static void BuildMaterials()
        {
            Materials.Clear();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string absoluteArt = Path.Combine(Project, Art);
            foreach (string file in Directory.GetFiles(absoluteArt, "*.json", SearchOption.AllDirectories).OrderBy(x => x))
            {
                string relative = file.Substring(absoluteArt.Length + 1).Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(file);
                string text = File.ReadAllText(file);
                string baseTexture = FindTexture(text, "Base_Color", "Base Color", "Base Texture", "Albedo", "PM_Diffuse");
                if (baseTexture == null)
                    continue;
                string target = Root + "/Materials/" + name + "_" + StableId(relative) + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(target);
                if (material == null)
                {
                    material = new Material(shader) { name = name };
                    AssetDatabase.CreateAsset(material, target);
                }
                Texture2D texture = LoadTexture(baseTexture);
                if (texture != null)
                    material.SetTexture("_BaseMap", texture);
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                if (!Materials.ContainsKey(name))
                    Materials.Add(name, material);
            }
            AssetDatabase.SaveAssets();
        }

        private static string FindTexture(string json, params string[] keys)
        {
            foreach (string key in keys)
            {
                string pattern = "\"" + Regex.Escape(key) + "\"\\s*:\\s*\\{[^}]*?\"ObjectPath\"\\s*:\\s*\"([^\"]+)\"";
                Match match = Regex.Match(json, pattern, RegexOptions.Singleline);
                if (match.Success)
                    return match.Groups[1].Value;
            }
            return null;
        }

        private static Texture2D LoadTexture(string objectPath)
        {
            string path = Regex.Replace(objectPath, @"\.\d+$", "");
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/" + path + ".png");
        }

        private static string StableId(string value)
        {
            using (var md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(value));
                return BitConverter.ToString(hash, 0, 4).Replace("-", "");
            }
        }

        private static Material Resolve(Material original)
        {
            if (original == null) return null;
            string name = Regex.Replace(original.name, @"\.\d{3}$", "");
            return Materials.TryGetValue(name, out Material material) ? material : original;
        }

        private static AnimationClip MainClip(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(clip => !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase));
        }

        private static GameObject BuildCharacter(string sourceName, string chineseName, string baseMesh, string idle, out int meshCount)
        {
            string characterRoot = Art + "/Atlas/Content/Characters/Wayfinders/" + sourceName;
            string idlePath = characterRoot + "/Animations/" + idle + ".fbx";
            GameObject idleModel = AssetDatabase.LoadAssetAtPath<GameObject>(idlePath);
            if (idleModel == null) throw new FileNotFoundException(idlePath);
            GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(idleModel);
            rig.name = chineseName;
            Transform skeleton = rig.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "Male_Med_Base_Skeleton");
            if (skeleton == null) throw new InvalidOperationException(chineseName + " 缺少原版动作骨架。");
            var bones = rig.GetComponentsInChildren<Transform>(true)
                .GroupBy(t => t.name).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
            string meshFolder = Path.Combine(Project, characterRoot, "Base/Mesh");
            meshCount = 0;
            foreach (string file in Directory.GetFiles(meshFolder, "*.fbx").OrderBy(path => path))
            {
                string assetPath = characterRoot + "/Base/Mesh/" + Path.GetFileName(file);
                GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (source == null) continue;
                GameObject temporary = (GameObject)PrefabUtility.InstantiatePrefab(source);
                foreach (SkinnedMeshRenderer renderer in temporary.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (renderer.sharedMesh == null) continue;
                    var part = new GameObject(Path.GetFileNameWithoutExtension(file));
                    part.transform.SetParent(rig.transform, false);
                    part.transform.position = renderer.transform.position;
                    part.transform.rotation = renderer.transform.rotation;
                    part.transform.localScale = renderer.transform.lossyScale;
                    var skin = part.AddComponent<SkinnedMeshRenderer>();
                    skin.sharedMesh = renderer.sharedMesh;
                    skin.sharedMaterials = renderer.sharedMaterials.Select(Resolve).ToArray();
                    skin.bones = renderer.bones.Select(bone => EnsureBone(bone, bones, skeleton)).ToArray();
                    skin.rootBone = EnsureBone(renderer.rootBone, bones, skeleton);
                    skin.localBounds = renderer.localBounds;
                    skin.updateWhenOffscreen = true;
                    if (sourceName == "Niss" && part.name.EndsWith("_Helm", StringComparison.OrdinalIgnoreCase))
                        part.SetActive(false);
                    meshCount++;
                }
                UnityEngine.Object.DestroyImmediate(temporary);
            }
            Animator animator = rig.GetComponent<Animator>();
            if (animator == null) animator = rig.AddComponent<Animator>();
            string controllerPath = Root + "/Prefabs/Characters/" + chineseName + ".controller";
            AssetDatabase.DeleteAsset(controllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorState state = controller.layers[0].stateMachine.AddState("待机");
            state.motion = MainClip(idlePath);
            controller.layers[0].stateMachine.defaultState = state;
            animator.runtimeAnimatorController = controller;
            string prefabPath = Root + "/Prefabs/Characters/" + chineseName + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rig, prefabPath);
            UnityEngine.Object.DestroyImmediate(rig);
            return prefab;
        }

        private static Transform EnsureBone(Transform source, Dictionary<string, Transform> bones, Transform skeleton)
        {
            if (source == null) return skeleton;
            if (bones.TryGetValue(source.name, out Transform existing)) return existing;
            if (source.name.EndsWith("_Skeleton", StringComparison.Ordinal)) return skeleton;
            Transform parent = EnsureBone(source.parent, bones, skeleton);
            var extra = new GameObject(source.name).transform;
            extra.SetParent(parent, false);
            extra.localPosition = source.localPosition;
            extra.localRotation = source.localRotation;
            extra.localScale = source.localScale;
            bones.Add(source.name, extra);
            return extra;
        }

        private static GameObject BuildMap(BuildReport report, List<string> missing)
        {
            var root = new GameObject("初期高地 OL01 · 原版子关卡");
            string overland = Art + "/Atlas/Content/Maps/World/Highlands/Overland/";
            string[] layers = { "Highlands_Landscape_01", "Highlands_OL01_Art", "Highlands_OL01_Design",
                "Highlands_OL01_Interior", "Highlands_OL01_Encounters", "Highlands_OL01_Events",
                "Highlands_OL01_Quests", "Highlands_Lighting_01", "Highlands_Collision/Highlands_OL01_Collision" };
            foreach (string layer in layers)
            {
                string path = overland + layer + ".fbx";
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) { missing.Add(path); continue; }
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                instance.transform.SetParent(root.transform, false);
                // Blender's FBX light export uses a different intensity scale from Unity.
                // Preserve source colors and placement while mapping the OL01 sun to 1.0.
                foreach (Light light in instance.GetComponentsInChildren<Light>(true))
                    light.intensity /= 36f;
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer.name.StartsWith("FoliageInstancedStaticMeshComponent", StringComparison.Ordinal) ||
                        layer.StartsWith("Highlands_Collision/", StringComparison.Ordinal))
                        renderer.enabled = false;
                    else
                        renderer.sharedMaterials = renderer.sharedMaterials.Select(Resolve).ToArray();
                    if (renderer.name.StartsWith("LandscapeComponent_", StringComparison.Ordinal))
                    {
                        MeshFilter filter = renderer.GetComponent<MeshFilter>();
                        if (filter != null && filter.sharedMesh != null)
                        {
                            ApplyOriginalTerrainColor(renderer, filter);
                            renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                        }
                    }
                }
                report.mapLayers++;
            }
            TextAsset manifestText = AssetDatabase.LoadAssetAtPath<TextAsset>(Source + "/highlands_ol01_foliage.json");
            if (manifestText == null) throw new FileNotFoundException("OL01 植被清单丢失。");
            FoliageManifest manifest = JsonUtility.FromJson<FoliageManifest>(manifestText.text);
            var foliageObject = new GameObject("原版植被实例");
            foliageObject.transform.SetParent(root.transform, false);
            var foliage = foliageObject.AddComponent<WayfinderFoliageRenderer>();
            foliage.originalTransforms = AssetDatabase.LoadAssetAtPath<TextAsset>(Source + "/highlands_ol01_foliage.bytes");
            var groups = new List<WayfinderFoliageRenderer.Group>();
            foreach (FoliageSourceGroup item in manifest.groups)
            {
                string path = Art + "/" + Path.ChangeExtension(item.prototype, ".fbx").Replace('\\', '/');
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                MeshFilter filter = model != null ? model.GetComponentInChildren<MeshFilter>(true) : null;
                MeshRenderer renderer = filter != null ? filter.GetComponent<MeshRenderer>() : null;
                if (filter == null || renderer == null || filter.sharedMesh == null)
                {
                    missing.Add(path);
                    report.missingPrototypes++;
                    continue;
                }
                Material[] materials = renderer.sharedMaterials.Select(Resolve).ToArray();
                foreach (Material material in materials)
                    if (material != null) material.enableInstancing = true;
                groups.Add(new WayfinderFoliageRenderer.Group { source = item.source + "/" + item.instancer,
                    mesh = filter.sharedMesh, materials = materials, offset = item.offset, count = item.count });
                report.foliageGroups++;
                report.foliageInstances += item.count;
            }
            foliage.groups = groups.ToArray();
            string prefabPath = Root + "/Prefabs/Maps/Highlands_OL01.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        private static void ApplyOriginalTerrainColor(Renderer renderer, MeshFilter filter)
        {
            string name = renderer.name;
            string texturePath = Root + "/Art/TerrainBaked/" + name + ".png";
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null) throw new FileNotFoundException("原版地形颜色贴图未导入：" + texturePath);
            string meshPath = Root + "/Art/TerrainBaked/Meshes/" + name + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
                mesh.name = name + "_原版权重坐标";
                Vector2[] weightUv = mesh.uv2;
                if (weightUv.Length != mesh.vertexCount)
                    throw new InvalidOperationException(name + " 缺少原版权重贴图 UV。");
                mesh.uv = weightUv;
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            filter.sharedMesh = mesh;
            string materialPath = Root + "/Materials/Terrain/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader) { name = name + " 原版地表颜色" };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(material);
            renderer.sharedMaterial = material;
        }

        private static void BuildScene(GameObject map, GameObject wingrave, GameObject niss)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(map, scene);
            GameObject first = (GameObject)PrefabUtility.InstantiatePrefab(wingrave, scene);
            GameObject second = (GameObject)PrefabUtility.InstantiatePrefab(niss, scene);
            // PlayerStart_From_Skyhold2 and PlayerStart_From_Skyhold1_5 in the original OL01 Design layer.
            first.transform.position = new Vector3(278.06084f, 153.42329f, 66.12397f);
            second.transform.position = new Vector3(275.90854f, 153.35459f, 70.92194f);
            var cameraObject = new GameObject("预览镜头");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 60;
            camera.farClipPlane = 4000;
            cameraObject.transform.position = new Vector3(278, 163, 47);
            cameraObject.transform.LookAt(new Vector3(278, 153, 68));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
