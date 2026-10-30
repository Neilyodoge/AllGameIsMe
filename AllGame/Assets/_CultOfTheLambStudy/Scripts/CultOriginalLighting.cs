using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CultOfTheLambStudy
{
    [Serializable] public sealed class CultLightingCatalog { public CultLightingEntry[] settings; }
    [Serializable] public sealed class CultLightingEntry
    {
        public string kind, sourceKey, m_LutTexture_Shadow, m_LutTexture_Lit;
        public CultLightingValues source;
    }
    [Serializable] public sealed class CultLightingValues
    {
        public Color m_ambientColour, m_directionalLightColor, m_globalHighlightColor,
            m_globalShadowColor, m_fogColor, m_godRayColor;
        public Vector2 m_fogDist;
        public Vector3 m_lightRotation;
        public float m_directionalLightIntensity, m_ShadowStrength, m_StencilInfluence,
            m_exposure, m_fogHeight, m_fogSpread;
    }

    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class CultOriginalLighting : MonoBehaviour
    {
        public string kind = "home";
        public Light mainLight;
        private CultLightingEntry entry;
        public CultLightingEntry Entry
        {
            get
            {
                if (entry == null || entry.kind != kind)
                {
                    var json = Resources.Load<TextAsset>("CultLightingSource");
                    var catalog = JsonUtility.FromJson<CultLightingCatalog>(json.text);
                    entry = Array.Find(catalog.settings, value => value.kind == kind);
                }
                return entry;
            }
        }
        private void OnEnable() { Apply(); }
        private void OnPreCull() { Apply(); }
        public void Apply()
        {
            var s = Entry.source;
            CultOriginalMaterials.SetSourceGlobals();
            var follow = GetComponent<CultStudyCamera>();
            if (follow != null && follow.target != null)
            {
                Shader.SetGlobalVector("_PlayerPosition", follow.target.position);
                Shader.SetGlobalVector("_GlobalFirstPlayerPos", follow.target.position);
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = s.m_ambientColour;
            Shader.SetGlobalColor("_TimeOfDayColor", s.m_godRayColor);
            Shader.SetGlobalColor("_ItemInWoodsColor", s.m_fogColor);
            Shader.SetGlobalVector("_GlobalFogDist", s.m_fogDist);
            Shader.SetGlobalFloat("_VerticalFog_ZOffset", s.m_fogHeight);
            Shader.SetGlobalFloat("_VerticalFog_GradientSpread", s.m_fogSpread);
            Shader.SetGlobalColor("_GlobalHCol", s.m_globalHighlightColor);
            Shader.SetGlobalColor("_GlobalSCol", s.m_globalShadowColor);
            Shader.SetGlobalFloat("_StencilInfluence", s.m_StencilInfluence);
            Shader.SetGlobalFloat("_GlobalExposure", s.m_exposure);
            GetComponent<Camera>().backgroundColor = s.m_fogColor;
            if (mainLight == null) return;
            mainLight.color = s.m_directionalLightColor;
            mainLight.intensity = s.m_directionalLightIntensity;
            mainLight.shadowStrength = s.m_ShadowStrength;
            // LightingManager.GetLightRotation: morning phase midpoint. Boss preset overrides rotation.
            mainLight.transform.rotation = Quaternion.Euler(kind == "home" ?
                new Vector3(-45, -15, 0) : s.m_lightRotation);
        }
    }
}
