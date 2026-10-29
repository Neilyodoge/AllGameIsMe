using System;
using System.Collections.Generic;
using System.IO;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlackveilStudy
{
    /// <summary>Renders fixed source-spawn views to inspect restored room geometry.</summary>
    public static class AuditOriginalSceneViews
    {
        [Serializable] private sealed class Catalog { public SceneEntry[] scenes; }
        [Serializable] private sealed class SceneEntry
        {
            public int index;
            public string name;
        }
        [Serializable] private sealed class Result
        {
            public int index;
            public string scene;
            public int lightmaps;
            public int lightmapBindings;
            public int renderers;
            public bool playerSpawnFound;
            public float cameraFov;
            public float cameraNearClip;
            public float cameraFarClip;
            public Vector3 cameraEulerAngles;
            public Vector3 cameraPosition;
            public float meanBrightness;
            public float darkPixelFraction;
            public string error;
        }
        [Serializable] private sealed class Report { public Result[] scenes; }

        [MenuItem("Blackveil Study/Original Scenes/Audit Sample Views")]
        public static void RunSample() => Run(new[] { 6, 10, 22, 25, 47 });

        [MenuItem("Blackveil Study/Original Scenes/Audit All Views")]
        public static void RunAll() => Run(null);

        [MenuItem("Blackveil Study/Original Scenes/Diagnose Harvest Camera Occlusion")]
        public static void DiagnoseHarvestCameraOcclusion()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_BlackveilStudy/OriginalScenes/Resources/OriginalScenes/level25.prefab");
            GameObject room = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                Vector3 focus = Vector3.zero;
                foreach (Transform item in room.GetComponentsInChildren<Transform>(true))
                    if (item.name == "PlayerSpawnPoint0" && item.parent != null &&
                        item.parent.name == "PlayerSpawnPoints")
                    {
                        focus = item.position;
                        break;
                    }
                Vector3 cameraPosition = focus + RaidCamera.SourceOffset;
                Ray ray = new Ray(cameraPosition, (focus - cameraPosition).normalized);
                float focusDistance = Vector3.Distance(cameraPosition, focus);
                var candidates = new List<KeyValuePair<float, MeshRenderer>>();
                foreach (MeshRenderer renderer in room.GetComponentsInChildren<MeshRenderer>(true))
                    if (renderer.enabled && renderer.gameObject.activeInHierarchy &&
                        renderer.bounds.IntersectRay(ray, out float distance) &&
                        distance < focusDistance)
                        candidates.Add(new KeyValuePair<float, MeshRenderer>(distance, renderer));
                candidates.Sort((a, b) => a.Key.CompareTo(b.Key));
                Debug.Log("Harvest camera to spawn: " + focusDistance +
                    "; renderer bound candidates: " + candidates.Count);
                for (int i = 0; i < Mathf.Min(35, candidates.Count); i++)
                {
                    MeshRenderer renderer = candidates[i].Value;
                    Material material = renderer.sharedMaterial;
                    Debug.Log("Occlusion candidate " + i + ": distance " +
                        candidates[i].Key.ToString("F2") + " name " + renderer.name +
                        " material " + (material != null ? material.name : "<none>") +
                        " queue " + (material != null ? material.renderQueue.ToString() : "-") +
                        " layer " + renderer.gameObject.layer +
                        " bounds " + renderer.bounds.size);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(room);
            }
        }

        private static void Run(int[] selection)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException(
                    "Scene view audit requires GPU rendering; use -force-d3d11 instead of -nographics");
            string project = Path.GetDirectoryName(Application.dataPath);
            string catalogPath = Path.Combine(project,
                "Assets/_BlackveilStudy/OriginalScenes/Manifests/catalog.json");
            Catalog catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(catalogPath));
            if (catalog == null || catalog.scenes == null)
                throw new InvalidDataException("Original scene catalog is unavailable");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string output = Path.Combine(project, "Logs/OriginalSceneAudit");
            Directory.CreateDirectory(output);
            var cameraObject = new GameObject("Original Scene Audit Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
            camera.cullingMask = -1;
            var results = new List<Result>();
            try
            {
                foreach (SceneEntry entry in catalog.scenes)
                {
                    if (selection != null && Array.IndexOf(selection, entry.index) < 0)
                        continue;
                    var result = new Result { index = entry.index, scene = entry.name };
                    results.Add(result);
                    GameObject instance = null;
                    try
                    {
                        string path = "Assets/_BlackveilStudy/OriginalScenes/Resources/" +
                            "OriginalScenes/level" + entry.index + ".prefab";
                        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        if (prefab == null)
                            throw new FileNotFoundException("Restored scene prefab is missing", path);
                        instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                        OriginalSceneLighting lighting = instance.GetComponent<OriginalSceneLighting>();
                        if (lighting == null)
                            throw new InvalidDataException("Source scene lighting is missing");
                        lighting.Apply();
                        result.lightmaps = LightmapSettings.lightmaps.Length;
                        result.lightmapBindings = instance.GetComponentsInChildren<OriginalLightmapBinding>(true).Length;
                        result.renderers = instance.GetComponentsInChildren<MeshRenderer>(true).Length;
                        Vector3 focus = Vector3.zero;
                        foreach (Transform item in instance.GetComponentsInChildren<Transform>(true))
                            if (item.name == "PlayerSpawnPoint0" && item.parent != null &&
                                item.parent.name == "PlayerSpawnPoints")
                            {
                                focus = item.position;
                                result.playerSpawnFound = true;
                                break;
                            }
                        RaidCamera.ConfigurePreview(camera, focus, entry.index);
                        result.cameraFov = camera.fieldOfView;
                        result.cameraNearClip = camera.nearClipPlane;
                        result.cameraFarClip = camera.farClipPlane;
                        result.cameraEulerAngles = camera.transform.eulerAngles;
                        result.cameraPosition = camera.transform.position;
                        Capture(camera, Path.Combine(output,
                            "level" + entry.index.ToString("00") + "_" + entry.name + ".png"),
                            result);
                        Debug.Log("Audited original scene level" + entry.index + ": " +
                            result.renderers + " renderers, " + result.lightmaps +
                            " lightmaps, brightness " + result.meanBrightness.ToString("F3"));
                    }
                    catch (Exception error)
                    {
                        result.error = error.ToString();
                        Debug.LogError("Scene audit level" + entry.index + ": " + error);
                    }
                    finally
                    {
                        if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cameraObject);
                LightmapSettings.lightmaps = Array.Empty<LightmapData>();
            }
            File.WriteAllText(Path.Combine(output, "report.json"),
                JsonUtility.ToJson(new Report { scenes = results.ToArray() }, true));
            if (results.Exists(item => !string.IsNullOrEmpty(item.error)))
                throw new InvalidOperationException("One or more original scene views failed; see audit report");
            Debug.Log("Audited " + results.Count + " original scene views");
        }

        private static void Capture(Camera camera, string path, Result result)
        {
            var target = new RenderTexture(960, 540, 24);
            RenderTexture previous = RenderTexture.active;
            camera.targetTexture = target;
            try
            {
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
                try
                {
                    image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                    image.Apply();
                    Color32[] pixels = image.GetPixels32();
                    double brightness = 0;
                    int dark = 0;
                    for (int i = 0; i < pixels.Length; i += 16)
                    {
                        Color32 pixel = pixels[i];
                        float value = (0.2126f * pixel.r + 0.7152f * pixel.g +
                            0.0722f * pixel.b) / 255f;
                        brightness += value;
                        if (value < 0.05f) dark++;
                    }
                    int samples = (pixels.Length + 15) / 16;
                    result.meanBrightness = (float)(brightness / samples);
                    result.darkPixelFraction = (float)dark / samples;
                    File.WriteAllBytes(path, image.EncodeToPNG());
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(image);
                }
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
