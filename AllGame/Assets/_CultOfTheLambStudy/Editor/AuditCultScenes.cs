using System;
using System.IO;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CultOfTheLambStudy
{
    public static class AuditCultScenes
    {
        [MenuItem("咩咩启示录研究/静默检查场景与截图")]
        public static void Run()
        {
            GameRenderConfigurationSwitcher.SwitchCult();
            CultMaterialTextureImport.ConfigureAll();
            if (PlayerSettings.colorSpace != ColorSpace.Gamma ||
                GraphicsSettings.defaultRenderPipeline != null)
                throw new InvalidDataException("咩咩启示录未切换到内置管线 / Gamma");
            int originalQuality = QualitySettings.GetQualityLevel();
            try
            {
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    if (QualitySettings.renderPipeline != null)
                        throw new InvalidDataException("质量档仍指向 URP：" + QualitySettings.names[i]);
                }
            }
            finally { QualitySettings.SetQualityLevel(originalQuality, false); }
            string project = Directory.GetParent(Application.dataPath).FullName;
            string folder = Path.Combine(project, "Logs/CultBuild");
            Directory.CreateDirectory(folder);
            using (var report = new StreamWriter(Path.Combine(folder, "scene_audit.txt"), false))
            {
                Capture("家园", "Assets/_CultOfTheLambStudy/Scenes/咩咩启示录·家园.unity", folder, report);
                Capture("黑暗森林战斗", "Assets/_CultOfTheLambStudy/Scenes/咩咩启示录·黑暗森林战斗.unity", folder, report);
            }
            Debug.Log("咩咩启示录场景静默检查完成");
        }

        private static void Capture(string label, string path, string folder, TextWriter report)
        {
            EditorSceneManager.OpenScene(path);
            var camera = Camera.main;
            if (camera == null) throw new InvalidDataException(label + " 主镜头缺失");
            var sprites = UnityEngine.Object.FindObjectsOfType<SpriteRenderer>(true);
            var meshes = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            var skeletons = UnityEngine.Object.FindObjectsOfType<SkeletonAnimation>(true);
            foreach (var shape in UnityEngine.Object.FindObjectsOfType<UnityEngine.U2D.SpriteShapeController>())
            {
                shape.RefreshSpriteShape();
                shape.BakeMesh().Complete();
            }
            var player = UnityEngine.Object.FindObjectOfType<CultStudyPlayer>();
            var hud = UnityEngine.Object.FindObjectOfType<CultStudyHud>();
            if (player == null || hud == null || hud.chineseFont == null)
                throw new InvalidDataException(label + " 操作或中文界面未接入");
            int missingSprite = 0, missingMesh = 0;
            foreach (var item in sprites)
                if (item.enabled && item.sprite == null) missingSprite++;
            foreach (var item in meshes)
                if (item.enabled && item.GetComponent<MeshFilter>() != null &&
                    item.GetComponent<MeshFilter>().sharedMesh == null) missingMesh++;
            foreach (var item in skeletons)
            {
                item.Initialize(true);
                item.GetComponentInParent<CultSpineOriginalMaterial>()?.Apply();
                if (item.skeletonDataAsset == null ||
                    item.skeletonDataAsset.GetSkeletonData(false) == null)
                    throw new InvalidDataException(label + " 骨骼数据缺失：" + item.name);
                item.Update(0);
                item.LateUpdate();
                var mesh = item.GetComponent<MeshFilter>().sharedMesh;
                report.WriteLine(item.transform.parent.name + " skin=" + item.initialSkinName +
                    " vertices=" + (mesh != null ? mesh.vertexCount : 0) +
                    " bounds=" + item.GetComponent<MeshRenderer>().bounds);
            }
            if (label == "黑暗森林战斗" && UnityEngine.Object.FindObjectOfType<CultStudyBoss>() == null)
                throw new InvalidDataException("首领战缺少森林蠕虫首领逻辑");
            var target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            int magentaPixels = 0;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                image.Apply();
                foreach (Color32 pixel in image.GetPixels32())
                    if (pixel.r >= 250 && pixel.g <= 5 && pixel.b >= 250) magentaPixels++;
                File.WriteAllBytes(Path.Combine(folder, "咩咩启示录·" + label + ".png"), image.EncodeToPNG());
                var baseline = image.GetPixels32();
                foreach (var actor in skeletons)
                {
                    var renderer = actor.GetComponent<MeshRenderer>();
                    bool enabled = renderer.enabled;
                    try
                    {
                        renderer.enabled = false;
                        camera.Render();
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                        image.Apply();
                        var without = image.GetPixels32();
                        int contributed = 0;
                        for (int i = 0; i < without.Length; i++)
                            if (Mathf.Abs(baseline[i].r - without[i].r) + Mathf.Abs(baseline[i].g - without[i].g) +
                                Mathf.Abs(baseline[i].b - without[i].b) > 12) contributed++;
                        report.WriteLine(actor.transform.parent.name + " visiblePixelContribution=" + contributed);
                        report.Flush();
                        if (contributed < 256) throw new InvalidDataException(label + " 角色未清晰出现在画面中：" + actor.transform.parent.name);
                    }
                    finally { renderer.enabled = enabled; }
                }
                if (label == "家园" && Array.IndexOf(Environment.GetCommandLineArgs(), "-cultDiagnostics") >= 0)
                {
                    var grading = camera.GetComponent<CultOriginalColorGrading>();
                    var stencil = camera.GetComponent<CultOriginalStencilLighting>();
                    foreach (string stage in new[] { "无调色", "无模板灯光" })
                    {
                        grading.enabled = false;
                        if (stage == "无模板灯光") stencil.enabled = false;
                        camera.Render();
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                        image.Apply();
                        File.WriteAllBytes(Path.Combine(folder, "诊断·" + stage + ".png"), image.EncodeToPNG());
                    }
                    stencil.enabled = true;
                    grading.enabled = true;
                    foreach (var renderer in UnityEngine.Object.FindObjectsOfType<Renderer>())
                    {
                        if (!renderer.enabled || (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0) continue;
                        var b = renderer.bounds;
                        Vector2 min = Vector2.one * 1000, max = Vector2.one * -1000;
                        for (int corner = 0; corner < 8; corner++)
                        {
                            var p = camera.WorldToViewportPoint(b.center + Vector3.Scale(b.extents,
                                new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
                            min = Vector2.Min(min,p); max = Vector2.Max(max,p);
                        }
                        if (min.x < .82f && max.x > .82f && min.y < .23f && max.y > .23f)
                            report.WriteLine("青色区域候选 " + renderer.name + " " + renderer.transform.position +
                                " material=" + renderer.sharedMaterial?.name + " shader=" + renderer.sharedMaterial?.shader.name);
                    }
                }
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
            report.WriteLine(label + ": SpriteRenderer=" + sprites.Length +
                             " MeshRenderer=" + meshes.Length +
                             " disabledMesh=" + Array.FindAll(meshes, item => !item.enabled).Length +
                             " Spine=" + skeletons.Length +
                             " missingSprite=" + missingSprite +
                             " missingMesh=" + missingMesh +
                             " magentaPixels=" + magentaPixels +
                             " cameraFov=" + camera.fieldOfView +
                             " font=" + hud.chineseFont.name);
            int sourceNullSprites = ExpectedNullSprites(label == "家园");
            if (missingSprite != sourceNullSprites || missingMesh != 0 || magentaPixels > 64)
                throw new InvalidDataException(label + " 资源引用与原版静态状态不符");
        }

        private static int ExpectedNullSprites(bool home)
        {
            int count = 0;
            foreach (var name in home ? new[] { "家园", "家园入口", "家园神殿扩展" } :
                new[] { "黑暗森林首领房", "黑暗森林首领房资源" })
            {
                var hierarchy = JsonUtility.FromJson<SourceHierarchy>(File.ReadAllText(
                    "Assets/_CultOfTheLambStudy/Documentation/Source/" + name + "_hierarchy.json"));
                foreach (var node in hierarchy.nodes)
                {
                    if (!node.normalActive || node.sprite == null || node.sprite.color == null) continue;
                    bool enabled = node.season != null && node.season.useRenderer ?
                        node.season.disableOnWinter : node.sprite.enabled;
                    if (enabled && string.IsNullOrEmpty(node.sprite.key)) count++;
                }
            }
            return count;
        }
    }
}
