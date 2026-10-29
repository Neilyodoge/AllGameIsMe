using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BlackveilStudy
{
    public static class ValidateReaComparison
    {
        [Serializable] private sealed class Report
        {
            public bool passed;
            public string checkedAtUtc;
            public string graphicsDevice;
            public bool controlsValidated;
            public bool cameraValidated;
            public bool sceneViewsValidated;
            public string[] errors;
        }

        // Editor assets only; this entry point never builds a player.
        public static void RestoreAndValidate()
        {
            var errors = new List<string>();
            var report = new Report {
                checkedAtUtc = DateTime.UtcNow.ToString("O"),
                graphicsDevice = SystemInfo.graphicsDeviceType.ToString()
            };
            Application.LogCallback capture = (message, stack, type) => {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errors.Add(message);
            };
            Application.logMessageReceived += capture;
            try
            {
                BuildOriginalScenes.RestoreRendering();
                ValidateRaidControls.Run();
                report.controlsValidated = true;
                ValidateRaidCamera.Run();
                report.cameraValidated = true;
                AuditOriginalSceneViews.RunAll();
                report.sceneViewsValidated = true;
                Shader terrain = Shader.Find("Blackveil Study/Original Terrain Splatmap");
                if (terrain == null || !terrain.isSupported || ShaderUtil.ShaderHasError(terrain))
                    throw new InvalidOperationException("Terrain shader failed after rendering its scene variants");
                if (errors.Count > 0)
                    throw new InvalidOperationException("Editor validation emitted errors; see report");
                AssetDatabase.SaveAssets();
                report.passed = true;
                Debug.Log("REA comparison Editor restoration and validation completed.");
            }
            catch (Exception error)
            {
                errors.Add(error.ToString());
                throw;
            }
            finally
            {
                Application.logMessageReceived -= capture;
                report.errors = errors.ToArray();
                const string path = "Assets/_BlackveilStudy/Documentation/rea_editor_validation.json";
                File.WriteAllText(path, JsonUtility.ToJson(report, true));
                AssetDatabase.ImportAsset(path);
            }
        }
    }
}
