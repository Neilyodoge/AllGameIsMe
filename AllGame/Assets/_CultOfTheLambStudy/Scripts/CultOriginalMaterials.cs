using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CultOfTheLambStudy
{
    [Serializable] public sealed class CultRenderSource
    {
        public CultSourceMaterial[] materials;
        public CultShaderBundle[] bundles;
        public CultSpineMaterials[] spine;
        public CultTextureSource[] textures;
    }
    [Serializable] public sealed class CultTextureSource
    {
        public string key, resourcePath;
        public int width, height, colorSpace;
        public CultTextureSettings settings;
    }
    [Serializable] public sealed class CultTextureSettings
    {
        public int m_FilterMode, m_WrapU, m_WrapV, m_WrapW, m_Aniso;
        public float m_MipBias;
    }
    [Serializable] public sealed class CultShaderBundle { public string name, internalName; }
    [Serializable] public sealed class CultSpineMaterials { public string group; public string[] materialKeys; }
    [Serializable] public sealed class CultSourceMaterial
    {
        public string key, name, shaderName, shaderBundle;
        public int queue;
        public string[] keywords, disabledPasses;
        public CultFloatProperty[] floats;
        public CultColorProperty[] colors;
        public CultTextureProperty[] textures;
    }
    [Serializable] public sealed class CultFloatProperty { public string name; public float value; }
    [Serializable] public sealed class CultColorProperty { public string name; public float r, g, b, a; }
    [Serializable] public sealed class CultTextureProperty
    {
        public string name, key, resourcePath;
        public float[] scale, offset;
    }

    /// <summary>Uses original Windows shader bytecode and serialized material values.</summary>
    public static class CultOriginalMaterials
    {
        private static CultRenderSource source;
        private static readonly Dictionary<string, CultSourceMaterial> Records = new Dictionary<string, CultSourceMaterial>();
        private static readonly Dictionary<string, Shader> Shaders = new Dictionary<string, Shader>();
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly List<AssetBundle> Bundles = new List<AssetBundle>();

        public static CultRenderSource Source { get { EnsureLoaded(); return source; } }

        public static Shader FindOriginalShader(string name)
        {
            EnsureLoaded();
            foreach (var shader in Shaders.Values)
                if (shader.name == name && shader.isSupported) return shader;
            throw new InvalidDataException("原版 Shader 不可用：" + name);
        }

        private static void EnsureLoaded()
        {
            if (source != null) return;
            var json = Resources.Load<TextAsset>("CultRenderSource");
            if (json == null) throw new FileNotFoundException("原版渲染清单尚未导入：CultRenderSource.json");
            var data = JsonUtility.FromJson<CultRenderSource>(json.text);
            foreach (var entry in data.bundles)
            {
                AssetBundle bundle = null;
                foreach (var loaded in AssetBundle.GetAllLoadedAssetBundles())
                    if (loaded.name == entry.internalName) { bundle = loaded; break; }
                if (bundle == null)
                    bundle = AssetBundle.LoadFromFile(Path.Combine(Application.streamingAssetsPath,
                        "CultOfTheLamb/Shaders/" + entry.name));
                if (bundle == null) throw new InvalidDataException("原版 Shader 包加载失败：" + entry.name);
                Bundles.Add(bundle);
                foreach (var shader in bundle.LoadAllAssets<Shader>()) Shaders[entry.name + ":" + shader.name] = shader;
            }
            foreach (var entry in data.materials) Records[entry.key] = entry;
            source = data;
        }

        public static Material Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            EnsureLoaded();
            if (Materials.TryGetValue(key, out var material)) return material;
            if (!Records.TryGetValue(key, out var entry))
                throw new InvalidDataException("原版材质清单缺少 " + key);
            Shaders.TryGetValue(entry.shaderBundle + ":" + entry.shaderName, out var shader);
            // Unity built-ins are referenced by name by the shipped materials.
            // Their bundle copies can contain only the player's stripped variants.
            if (entry.shaderName == "Sprites/Default" || entry.shaderName == "Standard" ||
                entry.shaderName == "Unlit/Color" || entry.shaderName == "Mobile/Particles/Additive" ||
                entry.shaderName == "Particles/Standard Unlit" || entry.shaderName == "UI/Unlit/Transparent")
                shader = Shader.Find(entry.shaderName);
            if (shader == null || !shader.isSupported)
                throw new InvalidDataException("原版 Shader 不可用：" + entry.shaderName);
            material = new Material(shader) { name = "原版·" + entry.name, hideFlags = HideFlags.HideAndDontSave };
            material.renderQueue = entry.queue;
            material.shaderKeywords = entry.keywords ?? Array.Empty<string>();
            foreach (var value in entry.floats)
                if (material.HasProperty(value.name)) material.SetFloat(value.name, value.value);
            foreach (var value in entry.colors)
                if (material.HasProperty(value.name)) material.SetColor(value.name, new Color(value.r, value.g, value.b, value.a));
            foreach (var value in entry.textures)
            {
                if (!material.HasProperty(value.name) || string.IsNullOrEmpty(value.resourcePath)) continue;
                var texture = Resources.Load<Texture2D>(value.resourcePath);
                if (texture == null) throw new FileNotFoundException("原版材质贴图缺失：" + value.resourcePath);
                material.SetTexture(value.name, texture);
                material.SetTextureScale(value.name, new Vector2(value.scale[0], value.scale[1]));
                material.SetTextureOffset(value.name, new Vector2(value.offset[0], value.offset[1]));
            }
            foreach (string pass in entry.disabledPasses ?? Array.Empty<string>()) material.SetShaderPassEnabled(pass, false);
            Materials[key] = material;
            return material;
        }

        public static Material GetSpine(string group)
        {
            EnsureLoaded();
            foreach (var entry in source.spine)
                if (entry.group == group) return Get(entry.materialKeys[0]);
            throw new InvalidDataException("原版骨骼材质缺失：" + group);
        }

        public static void ValidateAll()
        {
            EnsureLoaded();
            var errors = new List<string>();
            foreach (var entry in source.materials)
                try { Get(entry.key); }
                catch (Exception error) { errors.Add(entry.name + ": " + error.Message); }
            if (errors.Count > 0) throw new InvalidDataException(string.Join("\n", errors));
        }

        public static void SetSourceGlobals()
        {
            // GameManager.SetGlobalShaders in the installed source build.
            Shader.SetGlobalColor("_TimeOfDayColor", Color.white);
            Shader.SetGlobalColor("_ItemInWoodsColor", new Color(0.0741f, 0, 0.129f, 1));
            Shader.SetGlobalVector("_WindDiection", new Vector4(1, 0.2f, 0, 0));
            Shader.SetGlobalFloat("_WindSpeed", 3);
            Shader.SetGlobalFloat("_WindDensity", 0.1f);
            Shader.SetGlobalFloat("_VerticalFog_ZOffset", 0.1f);
            Shader.SetGlobalFloat("_VerticalFog_GradientSpread", 1);
            Shader.SetGlobalFloat("_CloudDensity", 1);
            Shader.SetGlobalFloat("_CloudAlpha", 0.1f);
            Shader.SetGlobalFloat("_GlobablOcclusionEnabled", 1);
            Shader.SetGlobalFloat("_GlobalDitherIntensity", 1); // SettingsData.AccessibilitySettings default.
            float effectTime = Application.isPlaying ? Time.unscaledTime : 2f;
            Shader.SetGlobalFloat("_GlobalTimeUnscaled", effectTime);
            Shader.SetGlobalFloat("_GlobalTimeUnscaled1", effectTime);
            Shader.SetGlobalInt("_GlobalResourceHighlight", 1);
        }
    }
}
