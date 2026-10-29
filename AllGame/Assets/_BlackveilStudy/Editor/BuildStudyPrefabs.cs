using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlackveilStudy
{
    /// <summary>Builds simple visual study prefabs from the extracted art manifest.</summary>
    public static class BuildStudyPrefabs
    {
        private const string Root = "Assets/_BlackveilStudy";
        private const string ManifestPath = Root + "/Documentation/import_manifest.json";

        [Serializable]
        private class Manifest
        {
            public PrefabRecord[] prefabs;
        }

        [Serializable]
        private class PrefabRecord
        {
            public string name;
            public string category;
            public string meshPath;
            public MaterialRecord[] materials;
            public float[] scale;
            public float[] rotation;
        }

        [Serializable]
        private class MaterialRecord
        {
            public string name;
            public string assetPath;
            public string baseTexturePath;
            public string normalTexturePath;
            public float[] color;
        }

        [Serializable]
        private class ValidationReport
        {
            public int prefabCount;
            public bool validated;
            public ValidationEntry[] prefabs;
        }

        [Serializable]
        private class ValidationEntry
        {
            public string name;
            public int subMeshes;
            public int materials;
        }

        [MenuItem("Blackveil Study/Rebuild Prefabs And Gallery")]
        public static void Rebuild()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
            if (json == null)
                throw new FileNotFoundException("Blackveil import manifest was not imported", ManifestPath);
            Manifest manifest = JsonUtility.FromJson<Manifest>(json.text);
            if (manifest == null || manifest.prefabs == null || manifest.prefabs.Length == 0)
                throw new InvalidDataException("Blackveil import manifest has no prefabs");

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("URP/Lit shader is required for study materials");

            int built = 0;
            foreach (PrefabRecord record in manifest.prefabs)
            {
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(record.meshPath);
                if (mesh == null)
                    mesh = AssetDatabase.LoadAllAssetsAtPath(record.meshPath).OfType<Mesh>().FirstOrDefault();
                if (mesh == null)
                    throw new InvalidDataException("Imported mesh is missing: " + record.meshPath);

                Material[] materials = record.materials.Select(item => BuildMaterial(item, shader)).ToArray();
                GameObject gameObject = new GameObject(record.name);
                try
                {
                    if (record.scale != null && record.scale.Length >= 3)
                        gameObject.transform.localScale = new Vector3(record.scale[0], record.scale[1], record.scale[2]);
                    if (record.rotation != null && record.rotation.Length >= 4)
                        gameObject.transform.localRotation = new Quaternion(
                            record.rotation[0], record.rotation[1], record.rotation[2], record.rotation[3]);
                    gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                    gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials;
                    BoxCollider collider = gameObject.AddComponent<BoxCollider>();
                    collider.center = mesh.bounds.center;
                    collider.size = mesh.bounds.size;

                    string path = Root + "/Prefabs/" + record.category + "/" + record.name + ".prefab";
                    EnsureDirectory(path);
                    PrefabUtility.SaveAsPrefabAsset(gameObject, path);
                    built++;
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(gameObject);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            CreateGallery(manifest.prefabs);
            Validate(manifest.prefabs);
            Debug.Log("Blackveil study import complete: " + built + " prefabs");
        }

        private static Material BuildMaterial(MaterialRecord record, Shader shader)
        {
            EnsureDirectory(record.assetPath);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(record.assetPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, record.assetPath);
            }
            material.shader = shader;
            material.name = Path.GetFileNameWithoutExtension(record.assetPath);
            if (record.color != null && record.color.Length >= 3)
                material.SetColor("_BaseColor", new Color(record.color[0], record.color[1], record.color[2], 1f));

            if (!string.IsNullOrEmpty(record.baseTexturePath))
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(record.baseTexturePath);
                if (texture == null)
                    throw new InvalidDataException("Base texture is missing: " + record.baseTexturePath);
                material.SetTexture("_BaseMap", texture);
            }
            if (!string.IsNullOrEmpty(record.normalTexturePath))
            {
                TextureImporter importer = AssetImporter.GetAtPath(record.normalTexturePath) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.SaveAndReimport();
                }
                Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(record.normalTexturePath);
                if (normal == null)
                    throw new InvalidDataException("Normal texture is missing: " + record.normalTexturePath);
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void CreateGallery(PrefabRecord[] records)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            for (int index = 0; index < records.Length; index++)
            {
                string path = Root + "/Prefabs/" + records[index].category + "/" + records[index].name + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    throw new InvalidDataException("Gallery prefab is missing: " + path);
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.position = new Vector3((index % 4) * 5f, 0f, (index / 4) * 5f);
            }

            GameObject lightObject = new GameObject("Study Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            GameObject cameraObject = new GameObject("Study Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.transform.position = new Vector3(8f, 14f, -18f);
            camera.transform.LookAt(new Vector3(7.5f, 0f, 2.5f));
            camera.clearFlags = CameraClearFlags.Skybox;

            string scenePath = Root + "/Scenes/PrefabGallery.unity";
            EnsureDirectory(scenePath);
            if (!EditorSceneManager.SaveScene(scene, scenePath))
                throw new IOException("Could not save prefab gallery scene");
        }

        private static void Validate(PrefabRecord[] records)
        {
            ValidationEntry[] entries = new ValidationEntry[records.Length];
            int index = 0;
            foreach (PrefabRecord record in records)
            {
                string path = Root + "/Prefabs/" + record.category + "/" + record.name + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || prefab.GetComponent<MeshFilter>()?.sharedMesh == null)
                    throw new InvalidDataException("Prefab mesh is missing: " + path);
                Mesh mesh = prefab.GetComponent<MeshFilter>().sharedMesh;
                MeshRenderer renderer = prefab.GetComponent<MeshRenderer>();
                if (renderer == null || renderer.sharedMaterials.Length != record.materials.Length ||
                    renderer.sharedMaterials.Any(item => item == null))
                    throw new InvalidDataException("Prefab material is missing: " + path);
                if (mesh.subMeshCount != renderer.sharedMaterials.Length)
                    throw new InvalidDataException("Prefab submesh/material count mismatch: " + path +
                        " (" + mesh.subMeshCount + " vs " + renderer.sharedMaterials.Length + ")");
                entries[index++] = new ValidationEntry
                {
                    name = record.name,
                    subMeshes = mesh.subMeshCount,
                    materials = renderer.sharedMaterials.Length
                };
            }

            ValidationReport report = new ValidationReport
            {
                prefabCount = records.Length,
                validated = true,
                prefabs = entries
            };
            string reportPath = Path.Combine(Application.dataPath,
                "_BlackveilStudy/Documentation/validation_result.json");
            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            AssetDatabase.ImportAsset(Root + "/Documentation/validation_result.json");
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
