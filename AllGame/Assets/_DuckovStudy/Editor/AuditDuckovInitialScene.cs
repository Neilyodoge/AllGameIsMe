using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DuckovStudy
{
    public static class AuditDuckovInitialScene
    {
        private const string ScenePath = "Assets/_DuckovStudy/Scenes/逃离鸭科夫·教学关卡.unity";

        [Serializable]
        private sealed class Report
        {
            public string scene;
            public string graphicsDevice;
            public string renderPipeline;
            public int gameObjects;
            public int meshRenderers;
            public int visibleMeshRenderers;
            public int lights;
            public int colliders;
            public int terrains;
            public int terrainLayers;
            public int missingMeshes;
            public int missingMaterials;
            public string screenshot;
            public string screenshotError;
            public string[] cameraVisibleSamples;
            public string centerHit;
            public string[] issues;
        }

        [MenuItem("Duckov Study/验证初始教学关卡")]
        public static void CaptureAndAudit()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var roots = scene.GetRootGameObjects();
            var objects = roots.Where(root => root.name != "鸭科夫·角色与战斗").SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Select(transform => transform.gameObject).ToArray();
            var renderers = objects.SelectMany(go => go.GetComponents<MeshRenderer>()).ToArray();
            var terrains = objects.SelectMany(go => go.GetComponents<Terrain>()).ToArray();
            var issues = new System.Collections.Generic.List<string>();
            var report = new Report {
                scene = ScenePath,
                graphicsDevice = SystemInfo.graphicsDeviceType.ToString(),
                renderPipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ?
                    UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name : "<none>",
                gameObjects = objects.Length,
                meshRenderers = renderers.Length,
                visibleMeshRenderers = renderers.Count(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy),
                lights = objects.Sum(go => go.GetComponents<Light>().Length),
                colliders = objects.Sum(go => go.GetComponents<Collider>().Length),
                terrains = terrains.Length,
                terrainLayers = terrains.Sum(terrain => terrain.terrainData != null ? terrain.terrainData.terrainLayers.Length : 0),
                missingMeshes = renderers.Count(renderer => renderer.GetComponent<MeshFilter>() == null ||
                    renderer.GetComponent<MeshFilter>().sharedMesh == null),
                missingMaterials = renderers.Sum(renderer => renderer.sharedMaterials.Count(material => material == null)),
            };
            if (report.meshRenderers != 1948) issues.Add("网格渲染器与原版关卡数量不一致");
            if (report.lights != 27) issues.Add("原版灯光数量不一致");
            if (report.terrains != 1 || report.terrainLayers != 3) issues.Add("地形或地表图层缺失");
            if (report.missingMeshes != 0) issues.Add("网格引用缺失");
            if (report.missingMaterials != 0) issues.Add("原版 CloudShadow 的运行时材质尚未复原");
            Camera camera = Camera.main;
            if (camera == null) issues.Add("预览镜头缺失");
            else if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);
                report.cameraVisibleSamples = renderers
                    .Where(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy &&
                        GeometryUtility.TestPlanesAABB(planes, renderer.bounds))
                    .OrderBy(renderer => Vector3.Distance(renderer.bounds.center, camera.transform.position))
                    .Take(12)
                    .Select(renderer => renderer.name + " | " + renderer.bounds.center + " | " +
                        (renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "<null>"))
                    .ToArray();
                Ray ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
                if (Physics.Raycast(ray, out RaycastHit hit, 1000f))
                    report.centerHit = hit.collider.name + " | " + hit.point;
                string project = Directory.GetParent(Application.dataPath).FullName;
                string path = Path.Combine(project, "Logs/DuckovBuild/逃离鸭科夫教学关卡.png");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                RenderTexture previous = RenderTexture.active;
                RenderTexture target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
                try
                {
                    camera.targetTexture = target;
                    camera.Render();
                    RenderTexture.active = target;
                    var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    image.Apply();
                    File.WriteAllBytes(path, image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                    report.screenshot = "Logs/DuckovBuild/逃离鸭科夫教学关卡.png";
                }
                catch (Exception exception)
                {
                    report.screenshotError = exception.Message;
                    issues.Add("画面截图失败：" + exception.Message);
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(target);
                }
            }
            report.issues = issues.ToArray();
            string output = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                "Assets/_DuckovStudy/Documentation/scene_audit.json");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output, JsonUtility.ToJson(report, true));
            Debug.Log("Duckov 教学关卡审计：" + report.meshRenderers + " 个网格渲染器，" +
                report.terrains + " 块地形，" + issues.Count + " 个问题。");
        }
    }
}
