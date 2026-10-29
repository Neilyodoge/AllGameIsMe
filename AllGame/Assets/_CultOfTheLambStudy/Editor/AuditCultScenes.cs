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
                var skinNames = new System.Collections.Generic.List<string>();
                foreach (var skin in item.Skeleton.Data.Skins) skinNames.Add(skin.Name);
                var mesh = item.GetComponent<MeshFilter>().sharedMesh;
                report.WriteLine(item.name + " skin=" + item.initialSkinName + " available=" +
                    string.Join(",", skinNames) + " vertices=" + (mesh != null ? mesh.vertexCount : 0) +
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
            // The shipped home scene has 50 enabled SpriteRenderers with a null
            // source Sprite; scripts assign some of these only at runtime.
            int sourceNullSprites = label == "家园" ? 50 : 0;
            if (missingSprite != sourceNullSprites || missingMesh != 0 || magentaPixels > 64)
                throw new InvalidDataException(label + " 资源引用与原版静态状态不符");
        }
    }
}
