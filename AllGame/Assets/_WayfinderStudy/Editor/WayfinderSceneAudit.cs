using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WayfinderStudy;

namespace WayfinderStudy.Editor
{
    /// <summary>Checks generated scene references and captures a GPU preview in batch Editor.</summary>
    public static class WayfinderSceneAudit
    {
        private const string ScenePath = "Assets/_WayfinderStudy/Scenes/寻路者·初期高地.unity";

        [Serializable]
        private sealed class Report
        {
            public string scene;
            public int enabledRenderers;
            public int terrainRenderers;
            public int characterSkins;
            public int foliageGroups;
            public int foliageInstances;
            public string terrainBounds;
            public float wingraveIdleSeconds;
            public float nissIdleSeconds;
            public float maxIdlePoseDeltaDegrees;
            public string screenshot;
            public string[] lights;
            public string[] centerRayRenderers;
            public string[] errors;
        }

        [Serializable]
        private sealed class RecoveredAnimationReport
        {
            public string[] names;
            public float[] seconds;
            public float maxPoseDeltaDegrees;
            public string[] bindings;
            public string sourceBindings;
            public string[] errors;
        }

        [MenuItem("Wayfinder Study/验证补齐的三段原版动作")]
        public static void ValidateRecoveredAnimations()
        {
            EditorSceneManager.OpenScene(ScenePath);
            GameObject target = GameObject.Find("温格瑞夫");
            if (target == null) throw new InvalidOperationException("温格瑞夫角色 prefab 未实例化。");
            string[] names = { "2HScy/M_2HScy_Atk_HollowPulse_Montage", "UA/M_UA_E_Dance_05_Montage",
                "UA/M_UA_E_Dance_05_Start" };
            var errors = new System.Collections.Generic.List<string>();
            var report = new RecoveredAnimationReport { names = names, seconds = new float[names.Length],
                bindings = new string[names.Length] };
            AnimationClip source = AssetDatabase.LoadAllAssetsAtPath(
                "Assets/_WayfinderStudy/Art/Atlas/Content/Characters/Wayfinders/Wingrave/Animations/Cr_NC_Idle.fbx")
                .OfType<AnimationClip>().FirstOrDefault(asset => !asset.name.StartsWith("__preview__"));
            report.sourceBindings = source == null ? "missing" : string.Join(" | ",
                AnimationUtility.GetCurveBindings(source).Take(6)
                    .Select(binding => binding.path + ":" + binding.propertyName));
            for (int i = 0; i < names.Length; i++)
            {
                string path = "Assets/_WayfinderStudy/Art/Atlas/Content/Characters/Player_Male/Animations/" +
                    names[i] + ".fbx";
                AnimationClip imported = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .FirstOrDefault(asset => !asset.name.StartsWith("__preview__"));
                report.bindings[i] = imported == null ? "missing" : string.Join(" | ",
                    AnimationUtility.GetCurveBindings(imported).Take(6)
                        .Select(binding => binding.path + ":" + binding.propertyName));
                report.seconds[i] = CheckIdle(target, path, errors, ref report.maxPoseDeltaDegrees);
            }
            report.errors = errors.ToArray();
            string root = Directory.GetParent(Application.dataPath).FullName;
            string pathReport = Path.Combine(root,
                "Assets/_WayfinderStudy/Documentation/Source/psa_import_validation.json");
            File.WriteAllText(pathReport, JsonUtility.ToJson(report, true), Encoding.UTF8);
            Debug.Log($"Wayfinder 补齐动作验证：{names.Length} 段，{errors.Count} 个错误。");
        }

        [MenuItem("Wayfinder Study/验证初期高地画面")]
        public static void ValidateAndCapture()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var report = new Report { scene = ScenePath };
            var errors = new System.Collections.Generic.List<string>();
            // Unity names the saved prefab instance after the prefab file.
            GameObject map = GameObject.Find("Highlands_OL01");
            GameObject wingrave = GameObject.Find("温格瑞夫");
            GameObject niss = GameObject.Find("妮丝");
            if (map == null) errors.Add("地图 prefab 未实例化");
            if (wingrave == null) errors.Add("温格瑞夫 prefab 未实例化");
            if (niss == null) errors.Add("妮丝 prefab 未实例化");
            if (map != null)
            {
                Renderer[] renderers = map.GetComponentsInChildren<Renderer>(true);
                report.enabledRenderers = renderers.Count(renderer => renderer.enabled);
                var terrain = renderers.Where(renderer => renderer.name.StartsWith("LandscapeComponent_", StringComparison.Ordinal)).ToArray();
                report.terrainRenderers = terrain.Length;
                if (terrain.Length > 0)
                {
                    Bounds bounds = terrain[0].bounds;
                    foreach (Renderer renderer in terrain.Skip(1)) bounds.Encapsulate(renderer.bounds);
                    report.terrainBounds = bounds.ToString();
                }
                WayfinderFoliageRenderer foliage = map.GetComponentInChildren<WayfinderFoliageRenderer>();
                if (foliage == null) errors.Add("原版植被渲染器未实例化");
                else
                {
                    report.foliageGroups = foliage.groups.Length;
                    report.foliageInstances = foliage.groups.Sum(group => group.count);
                    if (report.foliageInstances != 145061) errors.Add("植被实例数量不符");
                }
            }
            report.characterSkins = (wingrave != null ? wingrave.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length : 0) +
                                    (niss != null ? niss.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length : 0);
            if (report.characterSkins != 11) errors.Add("角色网格数量不符");
            if (wingrave != null)
                report.wingraveIdleSeconds = CheckIdle(wingrave,
                    "Assets/_WayfinderStudy/Art/Atlas/Content/Characters/Wayfinders/Wingrave/Animations/Cr_NC_Idle.fbx",
                    errors, ref report.maxIdlePoseDeltaDegrees);
            if (niss != null)
                report.nissIdleSeconds = CheckIdle(niss,
                    "Assets/_WayfinderStudy/Art/Atlas/Content/Characters/Wayfinders/Niss/Animations/Niss_NC_Idle.fbx",
                    errors, ref report.maxIdlePoseDeltaDegrees);
            Camera camera = Camera.main;
            if (camera == null) errors.Add("预览镜头未实例化");
            report.lights = map == null ? Array.Empty<string>() : map.GetComponentsInChildren<Light>(true)
                .Select(light => $"{light.name}: {light.type} intensity={light.intensity} enabled={light.enabled}")
                .Take(100).ToArray();
            if (camera != null && map != null)
            {
                Ray ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
                report.centerRayRenderers = map.GetComponentsInChildren<Renderer>(true)
                    .Select(renderer => new { renderer, hit = renderer.bounds.IntersectRay(ray, out float distance), distance })
                    .Where(item => item.hit && item.renderer.enabled)
                    .OrderBy(item => item.distance).Take(30)
                    .Select(item => $"{item.renderer.name}: {item.distance:F2}m, material={item.renderer.sharedMaterial?.name}")
                    .ToArray();
            }
            string project = Directory.GetParent(Application.dataPath).FullName;
            string outputDir = Path.Combine(project, "Logs/WayfinderAudit");
            Directory.CreateDirectory(outputDir);
            if (camera != null && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var texture = new RenderTexture(1280, 720, 24);
                var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                RenderTexture previous = RenderTexture.active;
                try
                {
                    camera.targetTexture = texture;
                    camera.Render();
                    RenderTexture.active = texture;
                    image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    image.Apply();
                    report.screenshot = Path.Combine(outputDir, "寻路者初期高地.png");
                    File.WriteAllBytes(report.screenshot, image.EncodeToPNG());
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.active = previous;
                    UnityEngine.Object.DestroyImmediate(texture);
                    UnityEngine.Object.DestroyImmediate(image);
                }
            }
            report.errors = errors.ToArray();
            File.WriteAllText(Path.Combine(outputDir, "scene_audit.json"), JsonUtility.ToJson(report, true), Encoding.UTF8);
            Debug.Log($"Wayfinder 场景验证：{report.enabledRenderers} 个可见渲染器、{report.foliageInstances} 个植被实例、{errors.Count} 个结构错误。");
        }

        private static float CheckIdle(GameObject character, string path,
            System.Collections.Generic.List<string> errors, ref float maxDelta)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(asset => !asset.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase));
            if (clip == null || clip.length <= 0)
            {
                errors.Add(character.name + " 待机动作未导入关键帧");
                return 0;
            }
            Transform[] bones = character.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform.name.StartsWith("Bone_X_", StringComparison.Ordinal)).ToArray();
            if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode();
            float localDelta = 0;
            try
            {
                AnimationMode.SampleAnimationClip(character, clip, 0);
                Quaternion[] first = bones.Select(bone => bone.localRotation).ToArray();
                AnimationMode.SampleAnimationClip(character, clip, clip.length * 0.5f);
                for (int i = 0; i < bones.Length; i++)
                    localDelta = Mathf.Max(localDelta, Quaternion.Angle(first[i], bones[i].localRotation));
            }
            finally
            {
                AnimationMode.StopAnimationMode();
            }
            maxDelta = Mathf.Max(maxDelta, localDelta);
            if (localDelta < 0.1f) errors.Add(character.name + " 待机动作未驱动骨架");
            return clip.length;
        }
    }
}
