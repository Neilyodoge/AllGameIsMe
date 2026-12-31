using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>Switch each study game's source rendering family and project settings.</summary>
[InitializeOnLoad]
public static class GameRenderConfigurationSwitcher
{
    private const string Root = "Assets/_RenderingProfiles";
    private const string SourcePipeline = "Assets/Settings/URP-HighFidelity.asset";
    private const string SourceRenderer = "Assets/Settings/URP-HighFidelity-Renderer.asset";
    private const string DuckovVolume = "Assets/_DuckovStudy/Rendering/鸭科夫·原版全局后期.asset";
    private const string DuckovLut = "Assets/_DuckovStudy/Art/OriginalScenes/Textures/sharedassets0.assets/36.png";

    private struct Game
    {
        public string key, label, scene;
        public Game(string key, string label, string scene)
        { this.key = key; this.label = label; this.scene = scene; }
    }

    private static readonly Game[] Games = {
        new Game("Blackveil", "黑纱掠袭", "Assets/_BlackveilStudy/Scenes/黑纱掠袭demo.unity"),
        new Game("Wayfinder", "寻路者", "Assets/_WayfinderStudy/Scenes/寻路者·初期高地.unity"),
        new Game("Duckov", "逃离鸭科夫", "Assets/_DuckovStudy/Scenes/逃离鸭科夫·教学关卡.unity"),
        new Game("Cult", "咩咩启示录", "Assets/_CultOfTheLambStudy/Scenes/咩咩启示录·家园.unity"),
        new Game("Relink", "碧蓝幻想Relink", "Assets/_GranblueFantasyRelinkStudy/Scenes/碧蓝幻想Relink·弗尔卡主城.unity"),
        new Game("RiskOfRain2", "雨中冒险2", "Assets/_RiskOfRain2Study/Scenes/雨中冒险2·地图随机与小怪展示.unity"),
        new Game("DiscoElysium", "极乐迪斯科", "Assets/_DiscoElysiumStudy/Scenes/极乐迪斯科·褴褛飞旋客房.unity"),
        new Game("SinkingStar","沉星之序","Assets/_SinkingStarStudy/Scenes/沉星之序·世界地图城门.unity"),
        new Game("Direland", "Direland 木屋", "Assets/_DirelandStudy/Scenes/荒境·林间木屋.unity"),
        new Game("LegoHorizon", "乐高地平线大冒险", "Assets/_LegoHorizonStudy/Scenes/乐高地平线大冒险·序章森林.unity"),
        new Game("Gujian3", "古剑奇谭三", "Assets/_Gujian3Study/Scenes/古剑奇谭三·遗迹与北洛.unity"),
        new Game("Planet", "星布谷地", "Assets/_PlanetStudy/Scenes/星布谷地·当前帧还原.unity")
    };

    static GameRenderConfigurationSwitcher()
    {
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.delayCall += () =>
        {
            if (!Application.isBatchMode) EnsureSceneConfiguration(SceneManager.GetActiveScene());
        };
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (mode == OpenSceneMode.Single) EnsureSceneConfiguration(scene);
    }

    private static void EnsureSceneConfiguration(Scene scene)
    {
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.path)) return;
        foreach (Game game in Games)
        {
            if (!string.Equals(scene.path, game.scene, StringComparison.OrdinalIgnoreCase) &&
                !(game.key == "Relink" && scene.path.StartsWith("Assets/_GranblueFantasyRelinkStudy/Scenes/", StringComparison.OrdinalIgnoreCase)) &&
                !(game.key == "RiskOfRain2" && scene.path.StartsWith("Assets/_RiskOfRain2Study/Scenes/", StringComparison.OrdinalIgnoreCase)) &&
                !(game.key == "SinkingStar" && scene.path == "Assets/_SinkingStarStudy/Scenes/沉星之序·材质展厅.unity") &&
                !(game.key == "Blackveil" && scene.path == "Assets/_BlackveilStudy/Scenes/黑纱掠袭·小怪展示.unity")) continue;
            RenderPipelineAsset expected = game.key == "Cult" ? null :
                AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath(game));
            ColorSpace colorSpace = (game.key == "Cult" || game.key == "DiscoElysium") ? ColorSpace.Gamma : ColorSpace.Linear;
            if ((game.key != "Cult" && expected == null) ||
                GraphicsSettings.defaultRenderPipeline != expected ||
                QualitySettings.renderPipeline != expected ||
                PlayerSettings.colorSpace != colorSpace)
                Switch(game.key, false);
            else
                EditorPrefs.SetString("AllGameIsMe.LastRenderGame", game.key);
            return;
        }
    }

    [MenuItem("游戏渲染/打开切换窗口")]
    private static void OpenWindow() => EditorWindow.GetWindow<RenderConfigurationWindow>("游戏渲染配置");

    [MenuItem("游戏渲染/切换/黑纱掠袭")]
    public static void SwitchBlackveil() => Switch("Blackveil", false);

    [MenuItem("游戏渲染/切换/寻路者")]
    public static void SwitchWayfinder() => Switch("Wayfinder", false);

    [MenuItem("游戏渲染/切换/逃离鸭科夫")]
    public static void SwitchDuckov() => Switch("Duckov", false);

    [MenuItem("游戏渲染/切换/咩咩启示录")]
    public static void SwitchCult() => Switch("Cult", false);
    [MenuItem("游戏渲染/切换/碧蓝幻想Relink")]
    public static void SwitchRelink() => Switch("Relink", false);
    [MenuItem("游戏渲染/切换/雨中冒险2")]
    public static void SwitchRiskOfRain2() => Switch("RiskOfRain2", false);
    [MenuItem("游戏渲染/切换/极乐迪斯科")]
    public static void SwitchDisco() => Switch("DiscoElysium", false);
    [MenuItem("游戏渲染/切换/沉星之序")]
    public static void SwitchSinkingStar() => Switch("SinkingStar", false);
    [MenuItem("游戏渲染/切换/Direland 木屋")]
    public static void SwitchDireland() => Switch("Direland", false);
    [MenuItem("游戏渲染/切换/乐高地平线大冒险")]
    public static void SwitchLegoHorizon() => Switch("LegoHorizon", false);
    [MenuItem("游戏渲染/切换/古剑奇谭三")]
    public static void SwitchGujian3() => Switch("Gujian3", false);
    [MenuItem("游戏渲染/切换/星布谷地")]
    public static void SwitchPlanet() => Switch("Planet", false);

    [MenuItem("游戏渲染/生成缺失的独立配置")]
    public static void CreateMissingPresets()
    {
        foreach (Game game in Games)
            if (game.key != "Cult") EnsurePipeline(game);
        EnsureDuckovVolume();
        AssetDatabase.SaveAssets();
        Debug.Log("三个游戏的独立 URP 与咩咩启示录内置管线切换已就绪。 ");
    }

    public static void SwitchAndOpen(string key) => Switch(key, true);

    public static string CurrentName
    {
        get
        {
            var active = GraphicsSettings.defaultRenderPipeline;
            if (active == null && EditorPrefs.GetString("AllGameIsMe.LastRenderGame") == "Cult")
                return "咩咩启示录";
            foreach (Game game in Games)
                if (game.key != "Cult" && active ==
                    AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath(game)))
                    return game.label;
            return "工程默认配置";
        }
    }

    private static void Switch(string key, bool openScene)
    {
        Game game = Array.Find(Games, entry => entry.key == key);
        if (game.key == null) throw new ArgumentException("未知的游戏渲染配置：" + key);
        RenderPipelineAsset pipeline = key == "Cult" ? null : EnsurePipeline(game);
        if (key == "Duckov") EnsureDuckovVolume();
        // Quality overrides take precedence over the Graphics default. Keep every tier in sync.
        int originalQuality = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = pipeline;
        }
        QualitySettings.SetQualityLevel(originalQuality, false);
        GraphicsSettings.defaultRenderPipeline = pipeline;
        PlayerSettings.colorSpace = (key == "Cult" || key == "DiscoElysium") ? ColorSpace.Gamma : ColorSpace.Linear;
        EditorPrefs.SetString("AllGameIsMe.LastRenderGame", key);
        AssetDatabase.SaveAssets();
        if (openScene && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(game.scene);
        SceneView.RepaintAll();
        Debug.Log("已切换渲染配置：" + game.label + "（" +
                  (pipeline == null ? "原版内置管线 / Gamma" : pipeline.name) + "）");
    }

    private static string PipelinePath(Game game) => Root + "/" + game.key + "/" + game.key + "-URP.asset";

    private static UniversalRenderPipelineAsset EnsurePipeline(Game game)
    {
        string folder = Root + "/" + game.key;
        Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath).FullName, folder));
        string pipelinePath = PipelinePath(game);
        string rendererPath = folder + "/" + game.key + "-Renderer.asset";
        bool newRenderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendererPath) == null;
        if (newRenderer && !AssetDatabase.CopyAsset(SourceRenderer, rendererPath))
            throw new IOException("无法创建独立 Renderer：" + rendererPath);
        bool newPipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath) == null;
        if (newPipeline && !AssetDatabase.CopyAsset(SourcePipeline, pipelinePath))
            throw new IOException("无法创建独立 URP：" + pipelinePath);
        var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendererPath);
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
        if (renderer == null || pipeline == null) throw new IOException("渲染资产导入失败：" + game.key);
        if (newRenderer)
        {
            var serialized = new SerializedObject(renderer);
            if (game.key == "Duckov") SetInt(serialized, "m_RenderingMode", 1); // source uses Deferred
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
            if (game.key == "Direland")
                foreach (var feature in renderer.rendererFeatures)
                    if (feature && feature.name == "SSAO" && AssetDatabase.GetAssetPath(feature) == rendererPath)
                    {
                        var settings = new SerializedObject(feature);
                        SetFloat(settings, "m_Settings.Intensity", .58f);
                        SetFloat(settings, "m_Settings.Radius", .19f);
                        settings.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(feature);
                    }
        }
        if (game.key == "Duckov") TuneDuckovOcclusion(renderer);
        if (newPipeline)
        {
            var serialized = new SerializedObject(pipeline);
            var renderers = serialized.FindProperty("m_RendererDataList");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            SetInt(serialized, "m_DefaultRendererIndex", 0);
            if (game.key == "Direland")
            {
                SetFloat(serialized, "m_ShadowDistance", 38f);
                SetInt(serialized, "m_ShadowCascadeCount", 2);
                SetInt(serialized, "m_MainLightShadowmapResolution", 2048);
                SetInt(serialized, "m_AdditionalLightsPerObjectLimit", 6);
                SetBool(serialized, "m_RequireDepthTexture", true);
                SetInt(serialized, "m_MSAA", 4);
            }
            if (game.key == "Duckov")
            {
                // globalgamemanagers.assets / UniversalRenderPipelineAsset path_id 5150.
                SetBool(serialized, "m_RequireDepthTexture", true);
                SetBool(serialized, "m_RequireOpaqueTexture", true);
                SetBool(serialized, "m_SupportsTerrainHoles", false);
                SetInt(serialized, "m_MSAA", 1);
                SetFloat(serialized, "m_RenderScale", 1f);
                SetInt(serialized, "m_AdditionalLightsPerObjectLimit", 6);
                SetFloat(serialized, "m_ShadowDistance", 90f);
                SetInt(serialized, "m_ShadowCascadeCount", 1);
                SetFloat(serialized, "m_ShadowDepthBias", 0.8f);
                SetFloat(serialized, "m_ShadowNormalBias", 0.01f);
                SetInt(serialized, "m_AdditionalLightsCookieResolution", 1024);
                SetInt(serialized, "m_ColorGradingLutSize", 32);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
        }
        return pipeline;
    }

    private static void TuneDuckovOcclusion(ScriptableRendererData renderer)
    {
        // The source uses HBAO (intensity 1.2, radius 2). URP SSAO is the
        // available fallback; only migrate the untouched template values.
        foreach (ScriptableRendererFeature feature in renderer.rendererFeatures)
        {
            if (feature == null || feature.name != "SSAO") continue;
            var serialized = new SerializedObject(feature);
            var intensity = serialized.FindProperty("m_Settings.Intensity");
            var radius = serialized.FindProperty("m_Settings.Radius");
            if (intensity == null || radius == null ||
                !Mathf.Approximately(intensity.floatValue, 0.5f) ||
                !Mathf.Approximately(radius.floatValue, 0.25f)) continue;
            intensity.floatValue = 1.2f;
            radius.floatValue = 2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(feature);
        }
    }

    private static void SetBool(SerializedObject obj, string property, bool value)
    { var field = obj.FindProperty(property); if (field != null) field.boolValue = value; }
    private static void SetInt(SerializedObject obj, string property, int value)
    { var field = obj.FindProperty(property); if (field != null) field.intValue = value; }
    private static void SetFloat(SerializedObject obj, string property, float value)
    { var field = obj.FindProperty(property); if (field != null) field.floatValue = value; }

    public static VolumeProfile EnsureDuckovVolume()
    {
        var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DuckovVolume);
        if (existing != null)
        {
            if (existing.TryGet(out MotionBlur savedMotion))
            {
                savedMotion.mode.Override(MotionBlurMode.CameraAndObjects);
                savedMotion.quality.Override(MotionBlurQuality.High);
                EditorUtility.SetDirty(savedMotion);
            }
            BindDuckovLut(existing);
            return existing;
        }
        Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath).FullName,
            "Assets/_DuckovStudy/Rendering"));
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "鸭科夫·原版全局后期";
        AssetDatabase.CreateAsset(profile, DuckovVolume);
        // sharedassets0.assets / DuckovGlobalVolumeProfile path_id 178.
        var tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.2f);
        bloom.intensity.Override(1f);
        bloom.scatter.Override(0.7f);
        var lift = profile.Add<LiftGammaGain>(true);
        lift.lift.Override(new Vector4(0.9314483f, 0.94649035f, 1f, 0f));
        lift.gamma.Override(new Vector4(1f, 0.9697585f, 0.95002216f, 0f));
        lift.gain.Override(new Vector4(1f, 0.9884018f, 0.9455655f, 0f));
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.23f);
        vignette.smoothness.Override(0.621f);
        var color = profile.Add<ColorAdjustments>(true);
        color.contrast.Override(10f);
        var shadows = profile.Add<ShadowsMidtonesHighlights>(true);
        shadows.shadows.Override(new Vector4(0.8971265f, 0.9436495f, 1f, 0f));
        shadows.midtones.Override(new Vector4(1f, 0.9730033f, 0.9710306f, 0f));
        shadows.highlights.Override(new Vector4(1f, 0.9345417f, 0.861944f, 0f));
        var dof = profile.Add<DepthOfField>(true);
        dof.mode.Override(DepthOfFieldMode.Bokeh);
        dof.focusDistance.Override(2.69f);
        dof.aperture.Override(1.42f);
        dof.focalLength.Override(287.7f);
        var grain = profile.Add<FilmGrain>(true);
        grain.intensity.Override(0.2f);
        grain.response.Override(0.3f);
        var motion = profile.Add<MotionBlur>(true);
        motion.mode.Override(MotionBlurMode.CameraAndObjects);
        motion.quality.Override(MotionBlurQuality.High);
        motion.intensity.Override(1f);
        motion.clamp.Override(0.2f);
        BindDuckovLut(profile);
        foreach (VolumeComponent component in profile.components)
            if (!AssetDatabase.Contains(component)) AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    private static void BindDuckovLut(VolumeProfile profile)
    {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(DuckovLut);
        if (texture == null) return;
        if (!profile.TryGet(out ColorLookup lookup)) lookup = profile.Add<ColorLookup>(true);
        lookup.texture.Override(texture);
        lookup.contribution.Override(0.5f);
        if (!AssetDatabase.Contains(lookup)) AssetDatabase.AddObjectToAsset(lookup, profile);
        EditorUtility.SetDirty(lookup);
        EditorUtility.SetDirty(profile);
    }

    private sealed class RenderConfigurationWindow : EditorWindow
    {
        private void OnGUI()
        {
            EditorGUILayout.LabelField("当前配置：" + CurrentName, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("切换管线与全部质量档。场景内后期保存在各自场景中。", MessageType.Info);
            foreach (Game game in Games)
            {
                EditorGUILayout.Space(6);
                if (GUILayout.Button("切换 " + game.label, GUILayout.Height(30))) Switch(game.key, false);
                if (GUILayout.Button("切换并打开 " + game.label + " 场景")) Switch(game.key, true);
                if (game.key == "Relink" && GUILayout.Button("打开弗尔卡独立调色与后处理")) GranblueStudy.RelinkPostProcessingWindow.Open();
            }
        }
    }
}

