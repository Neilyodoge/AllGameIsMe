using System;
using System.IO;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlackveilStudy
{
    /// <summary>Captures repeatable camera views for manual source comparison.</summary>
    [InitializeOnLoad]
    public static class CaptureOriginalScenePreview
    {
        private const string StageKey = "BlackveilStudy.OriginalScenePreview.Stage";
        private const string ScenePath = "Assets/_BlackveilStudy/Scenes/黑纱掠袭demo.unity";

        static CaptureOriginalScenePreview()
        {
            EditorApplication.update += OnEditorUpdate;
        }

        [MenuItem("Blackveil Study/Original Scenes/Capture Scene Previews")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before capturing previews");
            EditorSceneManager.OpenScene(ScenePath);
            SessionState.SetInt(StageKey, 1);
            EditorApplication.isPlaying = true;
        }

        private static void OnEditorUpdate()
        {
            int stage = SessionState.GetInt(StageKey, 0);
            if (stage == 0) return;
            if (stage == 1 && EditorApplication.isPlaying)
            {
                RaidCampaign campaign = UnityEngine.Object.FindObjectOfType<RaidCampaign>();
                if (campaign == null || campaign.Profile == null) return;
                SessionState.SetInt(StageKey, 2);
                try
                {
                    SaveView("lobby_level10", campaign);
                    campaign.ChooseChampion(RaidChampion.Blaze);
                    SaveView("first_room", campaign);
                    Debug.Log("Captured two original scene comparison views");
                }
                catch (Exception error)
                {
                    Debug.LogError("Original scene preview failed: " + error);
                    SessionState.SetInt(StageKey, 3);
                }
                EditorApplication.isPlaying = false;
            }
            else if (stage >= 2 && !EditorApplication.isPlaying)
            {
                int exitCode = stage == 3 ? 1 : 0;
                SessionState.SetInt(StageKey, 0);
                if (Application.isBatchMode) EditorApplication.Exit(exitCode);
            }
        }

        private static void SaveView(string label, RaidCampaign campaign)
        {
            RaidOriginalSceneSwitcher scenes =
                campaign.GetComponent<RaidOriginalSceneSwitcher>();
            if (scenes == null || scenes.CurrentScene == null)
                throw new InvalidOperationException("Original scene is not loaded");
            if (label == "lobby_level10")
            {
                int bindings = scenes.CurrentScene.GetComponentsInChildren<OriginalLightmapBinding>(true).Length;
                int maps = LightmapSettings.lightmaps.Length;
                if (maps != 5 || bindings < 120)
                    throw new InvalidOperationException("Lobby baked lighting is incomplete: " +
                        maps + " maps, " + bindings + " bindings");
                Debug.Log("Lobby baked lighting: " + maps + " maps, " + bindings +
                    " source renderer bindings");
            }
            Camera camera = Camera.main;
            if (camera == null)
                throw new InvalidOperationException("Campaign camera is missing");
            RaidCamera follow = camera.GetComponent<RaidCamera>();
            if (follow != null) follow.SnapToTarget();
            RenderTexture target = new RenderTexture(1280, 720, 24);
            RenderTexture previous = RenderTexture.active;
            camera.targetTexture = target;
            try
            {
                camera.Render();
                RenderTexture.active = target;
                Texture2D image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                try
                {
                    image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    image.Apply();
                    string root = Path.GetDirectoryName(Application.dataPath);
                    string directory = Path.Combine(root, "Logs/OriginalScenePreviews");
                    Directory.CreateDirectory(directory);
                    string path = Path.Combine(directory, label + ".png");
                    File.WriteAllBytes(path, image.EncodeToPNG());
                    Debug.Log("Original scene preview level" +
                        scenes.CurrentScene.BuildIndex + ": " + path);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(image);
                }
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
