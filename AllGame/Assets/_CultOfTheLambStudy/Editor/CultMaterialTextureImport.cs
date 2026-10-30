using System.IO;
using UnityEditor;
using UnityEngine;

namespace CultOfTheLambStudy
{
    public sealed class CultMaterialTextureImport : AssetPostprocessor
    {
        private static CultRenderSource source;
        public static void ConfigureAll()
        {
            foreach (string folder in new[] { "CultMaterialTextures", "CultLightingTextures", "CultShapeTextures" })
            foreach (string path in Directory.GetFiles("Assets/_CultOfTheLambStudy/Resources/" + folder, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                bool lut = folder == "CultLightingTextures";
                bool matches = !importer.mipmapEnabled && !importer.alphaIsTransparency &&
                    importer.textureCompression == TextureImporterCompression.Uncompressed;
                if (lut) matches &= !importer.sRGBTexture && importer.wrapMode == TextureWrapMode.Clamp &&
                    importer.anisoLevel == 0;
                if (matches) continue;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                if (lut)
                {
                    importer.sRGBTexture = false;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.anisoLevel = 0;
                }
                importer.SaveAndReimport();
            }
        }
        private void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/_CultOfTheLambStudy/Resources/CultLightingTextures/"))
            {
                var lut = (TextureImporter)assetImporter;
                lut.sRGBTexture = false;
                lut.mipmapEnabled = false;
                lut.alphaIsTransparency = false;
                lut.textureCompression = TextureImporterCompression.Uncompressed;
                lut.filterMode = FilterMode.Bilinear;
                lut.wrapMode = TextureWrapMode.Clamp;
                lut.anisoLevel = 0;
                return;
            }
            if (!assetPath.StartsWith("Assets/_CultOfTheLambStudy/Resources/CultMaterialTextures/")) return;
            if (source == null)
                source = JsonUtility.FromJson<CultRenderSource>(File.ReadAllText(
                    "Assets/_CultOfTheLambStudy/Resources/CultRenderSource.json"));
            string key = Path.GetFileNameWithoutExtension(assetPath);
            var entry = System.Array.Find(source.textures, texture => texture.key == key);
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 8192;
            if (entry == null) return;
            importer.sRGBTexture = entry.colorSpace == 1;
            if (entry.settings == null) return;
            importer.filterMode = (FilterMode)entry.settings.m_FilterMode;
            importer.wrapModeU = (TextureWrapMode)entry.settings.m_WrapU;
            importer.wrapModeV = (TextureWrapMode)entry.settings.m_WrapV;
            importer.wrapModeW = (TextureWrapMode)entry.settings.m_WrapW;
            importer.anisoLevel = entry.settings.m_Aniso;
        }
    }
}
