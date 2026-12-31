using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PlanetStudy.Editor
{
    public static class PlanetCaptureTool
    {
        private const string ScenePath = "Assets/_PlanetStudy/Scenes/星布谷地·当前帧还原.unity";
        private const string OutputPath = "D:/other/Fork/AllGameIsMe/AllGame/Assets/_PlanetStudy/planet_rebuild_capture.png";

        [MenuItem("Planet Study/截取当前还原画面")]
        public static void CaptureScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var camGo = GameObject.FindWithTag("MainCamera");
            if (camGo == null)
            {
                Debug.LogError("未找到 MainCamera");
                return;
            }

            var cam = camGo.GetComponent<Camera>();

            int width = 1280;
            int height = 720;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var prevRT = cam.targetTexture;
            var prevActive = RenderTexture.active;

            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(OutputPath, bytes);

            cam.targetTexture = prevRT;
            RenderTexture.active = prevActive;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);

            Debug.Log($"[PlanetCaptureTool] 渲染截图已保存至: {OutputPath}");
        }
    }
}
