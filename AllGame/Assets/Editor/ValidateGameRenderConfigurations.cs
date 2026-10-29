using System;
using System.IO;
using DuckovStudy;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ValidateGameRenderConfigurations
{
    // Batch entry point for the isolated Duckov validation project.
    public static void Run()
    {
        GameRenderConfigurationSwitcher.CreateMissingPresets();
        string root = "Assets/_RenderingProfiles/";
        var blackveil = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
            root + "Blackveil/Blackveil-URP.asset");
        var wayfinder = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
            root + "Wayfinder/Wayfinder-URP.asset");
        var duckov = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
            root + "Duckov/Duckov-URP.asset");
        Require(blackveil != null && wayfinder != null && duckov != null, "独立管线缺失");
        Require(blackveil != wayfinder && wayfinder != duckov && blackveil != duckov,
            "不同游戏共用了同一管线资产");
        var blackveilRenderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(
            root + "Blackveil/Blackveil-Renderer.asset");
        var wayfinderRenderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(
            root + "Wayfinder/Wayfinder-Renderer.asset");
        var duckovRenderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(
            root + "Duckov/Duckov-Renderer.asset");
        Require(blackveilRenderer != null && wayfinderRenderer != null && duckovRenderer != null &&
            blackveilRenderer != wayfinderRenderer && wayfinderRenderer != duckovRenderer &&
            blackveilRenderer != duckovRenderer, "Renderer 资产未完全隔离");
        GameRenderConfigurationSwitcher.SwitchBlackveil();
        CheckActive(blackveil);
        GameRenderConfigurationSwitcher.SwitchWayfinder();
        CheckActive(wayfinder);
        GameRenderConfigurationSwitcher.SwitchDuckov();
        CheckActive(duckov);
        RestoreDuckovRendering.ApplyToInitialScene();
        AuditDuckovInitialScene.CaptureAndAudit();
        var camera = Camera.main;
        Require(camera != null && Mathf.Abs(camera.fieldOfView - 20f) < 0.01f,
            "鸭科夫镜头未恢复原版 FOV");
        var volume = UnityEngine.Object.FindObjectsOfType<Volume>();
        Require(Array.Exists(volume, item => item.isGlobal && item.sharedProfile != null &&
            item.sharedProfile.name.Contains("鸭科夫")), "鸭科夫原版全局后期未绑定");
        VolumeProfile profile = GameRenderConfigurationSwitcher.EnsureDuckovVolume();
        Require(profile.TryGet(out ColorLookup lookup) && lookup.texture.value != null,
            "原版 LUT 未绑定");
        string project = Directory.GetParent(Application.dataPath).FullName;
        File.WriteAllText(Path.Combine(project, "Logs/DuckovBuild/render_validation.txt"),
            "三套独立管线与 Renderer 切换成功；全部质量档引用当前管线；鸭科夫镜头 FOV 20；原版 LUT 与后期已绑定。\n");
        Debug.Log("渲染配置静默验证完成");
    }

    private static void CheckActive(UniversalRenderPipelineAsset expected)
    {
        Require(GraphicsSettings.defaultRenderPipeline == expected, "Graphics 管线切换失败");
        int originalQuality = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            Require(QualitySettings.renderPipeline == expected,
                "质量档管线切换失败：" + i);
        }
        QualitySettings.SetQualityLevel(originalQuality, false);
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
}
