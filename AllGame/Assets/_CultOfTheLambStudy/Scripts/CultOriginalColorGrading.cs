using UnityEngine;
using UnityEngine.Rendering;

namespace CultOfTheLambStudy
{
    // AmplifyPostEffectRenderer's non-blending dual-LUT path, using the original shader.
    [ExecuteAlways, RequireComponent(typeof(CultOriginalStencilLighting))]
    public sealed class CultOriginalColorGrading : MonoBehaviour
    {
        private Material material;
        private Mesh triangle;
        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = new Material(CultOriginalMaterials.FindOriginalShader(
                "Hidden/Amplify Color/PPE_MaskDual")) { hideFlags = HideFlags.HideAndDontSave };
            if (triangle == null) triangle = new Mesh { hideFlags = HideFlags.HideAndDontSave,
                vertices = new[] {new Vector3(-1,-1,0),new Vector3(-1,3,0),new Vector3(3,-1,0)},
                triangles = new[] {0,1,2} };
            var entry = GetComponent<CultOriginalLighting>().Entry;
            material.SetVector("_ScreenDims", new Vector2(source.width, source.height));
            material.SetVector("_StereoScale", new Vector4(1,1,0,0));
            material.SetFloat("_Exposure", entry.source.m_exposure);
            material.SetFloat("_LerpAmount", 0);
            material.SetTexture("_MainTex", source);
            material.SetVector("_MainTex_TexelSize", new Vector4(1f/source.width, 1f/source.height, source.width, source.height));
            material.SetTexture("_MaskTex", GetComponent<CultOriginalStencilLighting>().LightingMask);
            material.SetTexture("_RgbTex", Resources.Load<Texture2D>(entry.m_LutTexture_Shadow));
            material.SetTexture("_HighlightTex", Resources.Load<Texture2D>(entry.m_LutTexture_Lit));
            var command = new CommandBuffer { name = "咩咩启示录·原版双 LUT 调色" };
            try
            {
                command.SetGlobalTexture("_MainTex", source);
                command.SetRenderTarget(destination != null ? new RenderTargetIdentifier(destination) :
                    new RenderTargetIdentifier(BuiltinRenderTextureType.CameraTarget));
                command.DrawMesh(triangle, Matrix4x4.identity, material, 0, 0);
                Graphics.ExecuteCommandBuffer(command);
            }
            finally { command.Dispose(); }
        }
        private void OnDisable()
        {
            if (material != null) DestroyImmediate(material);
            if (triangle != null) DestroyImmediate(triangle);
        }
    }
}
