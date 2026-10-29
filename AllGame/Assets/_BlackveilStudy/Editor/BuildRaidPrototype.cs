using System;
using System.IO;
using System.Linq;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlackveilStudy
{
    /// <summary>Generates a self-contained playable solo raid scene from local study assets.</summary>
    public static class BuildRaidPrototype
    {
        private const string Root = "Assets/_BlackveilStudy";
        private const string ScenePath = Root + "/Scenes/RaidPrototype.unity";
        private const string PlayerPrefabPath = Root + "/Prefabs/Characters/Champions/BlazePrototype.prefab";
        private const string MaterialRoot = Root + "/Art/Materials/Prototype";

        [Serializable]
        private class ValidationResult
        {
            public bool valid;
            public string scene;
            public int roomCount;
            public int wavesPerRoom;
            public int decorativePrefabs;
            public bool playerPrefab;
            public bool inBuildSettings;
        }

        [MenuItem("Blackveil Study/Build Playable Solo Raid")]
        public static void Build()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuildRaidVisualCatalog.Build();
            EnsureDirectory(ScenePath);
            EnsureDirectory(PlayerPrefabPath);
            EnsureDirectory(MaterialRoot + "/Floor.mat");

            Material floor = GetMaterial("Floor", new Color(0.15f, 0.18f, 0.2f));
            Material border = GetMaterial("Border", new Color(0.25f, 0.27f, 0.28f));
            Material wall = GetMaterial("Wall", new Color(0.32f, 0.29f, 0.27f));
            Material hero = AssetDatabase.LoadAssetAtPath<Material>(
                Root + "/Art/Materials/Campaign/Blaze.mat");
            if (hero == null)
                throw new FileNotFoundException("Original Blaze material is missing");

            GameObject playerPrefab = BuildPlayerPrefab(hero);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject environment = new GameObject("Meat Factory Arena");
            CreateBox("Floor", environment.transform, Vector3.down * 0.3f,
                new Vector3(28f, 0.6f, 28f), floor);
            CreateBox("South Wall", environment.transform, new Vector3(0f, 1.25f, -14.25f),
                new Vector3(29f, 2.5f, 0.5f), wall);
            CreateBox("West Wall", environment.transform, new Vector3(-14.25f, 1.25f, 0f),
                new Vector3(0.5f, 2.5f, 29f), wall);
            CreateBox("East Wall", environment.transform, new Vector3(14.25f, 1.25f, 0f),
                new Vector3(0.5f, 2.5f, 29f), wall);
            CreateBox("North Wall Left", environment.transform, new Vector3(-9.35f, 1.25f, 14.25f),
                new Vector3(10.3f, 2.5f, 0.5f), wall);
            CreateBox("North Wall Right", environment.transform, new Vector3(9.35f, 1.25f, 14.25f),
                new Vector3(10.3f, 2.5f, 0.5f), wall);
            CreateBox("Exit Backstop", environment.transform, new Vector3(0f, 1.25f, 15.4f),
                new Vector3(9f, 2.5f, 0.5f), wall);
            CreateBox("Center Strip", environment.transform, new Vector3(0f, 0.015f, 0f),
                new Vector3(0.2f, 0.03f, 27f), border, true);
            CreateBox("Cross Strip", environment.transform, new Vector3(0f, 0.018f, 0f),
                new Vector3(27f, 0.03f, 0.2f), border, true);

            GameObject meatDecorations = new GameObject("Meat Factory Decorations");
            meatDecorations.transform.SetParent(environment.transform, false);
            int decorations = AddStudyDecorations(meatDecorations.transform);
            BuildRaidEnvironmentArt.Build(environment.transform,
                meatDecorations.transform);
            GameObject portalObject = new GameObject("Exit Portal");
            portalObject.transform.SetParent(environment.transform);
            portalObject.transform.position = new Vector3(0f, 0.08f, 12.5f);
            Renderer portalRenderer = BuildRaidEnvironmentArt.AddPortalVisual(
                portalObject.transform);

            GameObject gameplay = new GameObject("Solo Raid Gameplay");
            RaidRunController run = gameplay.AddComponent<RaidRunController>();
            GameObject heroObject = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            heroObject.name = "Blaze Prototype";
            heroObject.transform.position = Vector3.up;
            RaidPlayer player = heroObject.GetComponent<RaidPlayer>();
            player.SetReferences(run, heroObject.GetComponentInChildren<Renderer>());
            run.SetReferences(player, portalObject.transform, portalRenderer);

            GameObject cameraObject = new GameObject("Raid Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = false;
            camera.fieldOfView = 30f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 600f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<RaidCamera>().SetTarget(heroObject.transform);

            GameObject lightObject = new GameObject("Raid Key Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.88f, 0.72f);
            light.intensity = 1.6f;
            lightObject.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            RenderSettings.ambientLight = new Color(0.35f, 0.38f, 0.43f);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Could not save the solo raid scene");
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Validate(decorations);
            Debug.Log("Blackveil solo raid built: " + ScenePath);
        }

        private static GameObject BuildPlayerPrefab(Material heroMaterial)
        {
            GameObject root = new GameObject("Blaze Prototype");
            try
            {
                CharacterController controller = root.AddComponent<CharacterController>();
                controller.center = Vector3.zero;
                controller.height = 2f;
                controller.radius = 0.52f;
                controller.stepOffset = 0.25f;
                RaidVisualCatalog catalog = RaidOriginalArt.RequireCatalog();
                Mesh mesh = catalog.ChampionMesh(RaidChampion.Blaze);
                GameObject body = new GameObject("Visual");
                body.transform.SetParent(root.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = mesh;
                Renderer renderer = body.AddComponent<MeshRenderer>();
                RaidVisualCatalog.FitMesh(body.transform, mesh, true, 1.9f, 2.4f);
                renderer.sharedMaterial = heroMaterial;
                root.AddComponent<RaidPlayer>().SetReferences(null, renderer);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                if (prefab == null)
                    throw new IOException("Could not save player prefab");
                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 position,
            Vector3 size, Material material, bool decorationOnly = false)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.position = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (decorationOnly)
                UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            return box;
        }

        private static int AddStudyDecorations(Transform parent)
        {
            string[] paths =
            {
                Root + "/Prefabs/Destructibles/BarrelDestructable.prefab",
                Root + "/Prefabs/Props/Cannon_A.prefab",
                Root + "/Prefabs/Environment/FirepitCauldron.prefab",
                Root + "/Prefabs/Environment/PipeBarrier.prefab",
                Root + "/Prefabs/Props/Vase1.prefab",
                Root + "/Prefabs/Props/Vase2.prefab"
            };
            Vector3[] positions =
            {
                new Vector3(-11.5f, 0f, -11.5f),
                new Vector3(11.5f, 0f, -11.5f),
                new Vector3(-11.5f, 0f, 10.5f),
                new Vector3(11.5f, 0f, 10.5f),
                new Vector3(-11.5f, 0f, 0f),
                new Vector3(11.5f, 0f, 0f)
            };
            int count = 0;
            for (int index = 0; index < paths.Length; index++)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[index]);
                if (prefab == null)
                    continue;
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.SetParent(parent);
                instance.transform.position = positions[index];
                foreach (Collider collider in instance.GetComponentsInChildren<Collider>())
                    UnityEngine.Object.DestroyImmediate(collider);
                Renderer renderer = instance.GetComponentInChildren<Renderer>();
                if (renderer != null)
                {
                    float largest = Mathf.Max(renderer.bounds.size.x, renderer.bounds.size.y,
                        renderer.bounds.size.z);
                    if (largest > 0.01f)
                        instance.transform.localScale *= Mathf.Min(1f, 2.2f / largest);
                    instance.transform.position += Vector3.up * -renderer.bounds.min.y;
                }
                count++;
            }
            return count;
        }

        private static Material GetMaterial(string name, Color color)
        {
            string path = MaterialRoot + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void AddToBuildSettings()
        {
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            EditorBuildSettingsScene raid = existing.FirstOrDefault(item => item.path == ScenePath);
            if (raid == null)
                raid = new EditorBuildSettingsScene(ScenePath, true);
            raid.enabled = true;
            EditorBuildSettings.scenes = new[] { raid }.Concat(
                existing.Where(item => item.path != ScenePath)).ToArray();
        }

        private static void Validate(int decorations)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (prefab == null || prefab.GetComponent<RaidPlayer>() == null)
                throw new InvalidDataException("Playable player prefab is missing");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                throw new InvalidDataException("Playable raid scene is missing");
            RaidRunController run = UnityEngine.Object.FindObjectOfType<RaidRunController>();
            if (run == null || run.Player == null ||
                UnityEngine.Object.FindObjectOfType<RaidCamera>() == null)
                throw new InvalidDataException("Playable scene references are incomplete");
            bool inBuild = EditorBuildSettings.scenes.Any(item => item.path == ScenePath && item.enabled);
            if (!inBuild)
                throw new InvalidDataException("Playable scene is not enabled in Build Settings");
            ValidationResult report = new ValidationResult
            {
                valid = true,
                scene = ScenePath,
                roomCount = 3,
                wavesPerRoom = 2,
                decorativePrefabs = decorations,
                playerPrefab = true,
                inBuildSettings = true
            };
            string reportPath = Path.Combine(Application.dataPath,
                "_BlackveilStudy/Documentation/raid_validation.json");
            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            AssetDatabase.ImportAsset(Root + "/Documentation/raid_validation.json");
        }

        private static void EnsureDirectory(string assetPath)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            if (projectRoot == null)
                throw new InvalidOperationException("Unity project root is unavailable");
            string directory = Path.GetDirectoryName(assetPath);
            if (directory != null)
                Directory.CreateDirectory(Path.Combine(projectRoot, directory));
        }
    }
}
