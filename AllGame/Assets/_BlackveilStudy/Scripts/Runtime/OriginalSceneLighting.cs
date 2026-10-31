using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlackveilStudy.Gameplay
{
    [Serializable]
    public sealed class OriginalLightmapSource
    {
        public Texture2D color;
        public Texture2D direction;
        public TextAsset colorRaw;
        public TextAsset directionRaw;
        public int width;
        public int height;
        public int colorFormat;
        public int directionFormat;
    }

    /// <summary>Applies the source level's baked lighting and environment when loaded.</summary>
    public sealed class OriginalSceneLighting : MonoBehaviour
    {
        [SerializeField] private OriginalLightmapSource[] sourceLightmaps;
        [SerializeField] private int ambientMode;
        [SerializeField] private Color skyColor;
        [SerializeField] private Color equatorColor;
        [SerializeField] private Color groundColor;
        [SerializeField] private float[] ambientProbe;
        [SerializeField] private bool fog;
        [SerializeField] private Color fogColor;
        [SerializeField] private float fogDensity;
        [SerializeField] private int fogMode;
        [SerializeField] private float fogStart;
        [SerializeField] private float fogEnd;
        private readonly List<Texture2D> runtimeMaps = new List<Texture2D>();

        public void SetSource(OriginalLightmapSource[] lightmaps,
            int mode, Color sky, Color equator, Color ground, float[] probe,
            bool fogEnabled, Color sourceFogColor, float sourceFogDensity,
            int sourceFogMode, float sourceFogStart, float sourceFogEnd)
        {
            sourceLightmaps = lightmaps;
            ambientMode = mode;
            skyColor = sky;
            equatorColor = equator;
            groundColor = ground;
            ambientProbe = probe;
            fog = fogEnabled;
            fogColor = sourceFogColor;
            fogDensity = sourceFogDensity;
            fogMode = sourceFogMode;
            fogStart = sourceFogStart;
            fogEnd = sourceFogEnd;
        }

        public void Apply()
        {
            ReleaseRuntimeMaps();
            int count = sourceLightmaps != null ? sourceLightmaps.Length : 0;
            var maps = new LightmapData[count];
            bool directional = count > 0;
            for (int i = 0; i < count; i++)
            {
                OriginalLightmapSource source = sourceLightmaps[i];
                maps[i] = new LightmapData {
                    lightmapColor = Restore(source.color, source.colorRaw,
                        source.width, source.height, source.colorFormat),
                    lightmapDir = Restore(source.direction, source.directionRaw,
                        source.width, source.height, source.directionFormat),
                };
                if (maps[i].lightmapDir == null) directional = false;
            }
            LightmapSettings.lightmapsMode = directional ?
                LightmapsMode.CombinedDirectional : LightmapsMode.NonDirectional;
            LightmapSettings.lightmaps = maps;
            foreach (OriginalLightmapBinding binding in
                GetComponentsInChildren<OriginalLightmapBinding>(true))
                binding.Apply();

            RenderSettings.ambientSkyColor = skyColor;
            RenderSettings.ambientEquatorColor = equatorColor;
            RenderSettings.ambientGroundColor = groundColor;
            if (ambientMode == 3)
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = skyColor;
            }
            else if (ambientMode == 1)
                RenderSettings.ambientMode = AmbientMode.Trilight;
            else if (ambientProbe != null && ambientProbe.Length == 27)
            {
                RenderSettings.ambientMode = AmbientMode.Custom;
                var harmonics = new SphericalHarmonicsL2();
                for (int channel = 0; channel < 3; channel++)
                    for (int coefficient = 0; coefficient < 9; coefficient++)
                        harmonics[channel, coefficient] = ambientProbe[channel * 9 + coefficient];
                RenderSettings.ambientProbe = harmonics;
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = skyColor;
            }
            RenderSettings.fog = fog;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogMode = (FogMode)Mathf.Clamp(fogMode, 1, 3);
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
        }

        private Texture2D Restore(Texture2D imported, TextAsset raw,
            int width, int height, int sourceFormat)
        {
            if (raw == null) return imported;
            if (width < 1 || height < 1 ||
                (sourceFormat != 24 && sourceFormat != 25))
                throw new InvalidOperationException("Invalid original lightmap metadata");
            TextureFormat format = sourceFormat == 24 ?
                TextureFormat.BC6H : TextureFormat.BC7;
            var texture = new Texture2D(width, height, format, false, true) {
                name = raw.name + " Restored" };
            texture.LoadRawTextureData(raw.bytes);
            texture.Apply(false, true);
            runtimeMaps.Add(texture);
            return texture;
        }

        private void OnDestroy()
        {
            ReleaseRuntimeMaps();
        }

        private void ReleaseRuntimeMaps()
        {
            foreach (Texture2D texture in runtimeMaps)
            {
                if (texture == null) continue;
                if (!Application.isPlaying || (Application.isEditor && Application.isBatchMode))
                    DestroyImmediate(texture);
                else Destroy(texture);
            }
            runtimeMaps.Clear();
        }
    }

}
