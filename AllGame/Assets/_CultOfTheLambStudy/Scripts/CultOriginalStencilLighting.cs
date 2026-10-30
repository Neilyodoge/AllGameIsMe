using UnityEngine;
using UnityEngine.Rendering;

namespace CultOfTheLambStudy
{
    // Source: StencilBufferRender + StencilLighting_MaskEffect in the installed game.
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class CultOriginalStencilLighting : MonoBehaviour
    {
        private Camera view, maskCamera;
        private RenderTexture stencil, lightingMask;
        private CommandBuffer stencilCommands;
        private Material stencilMaterial;
        private Mesh quad;
        public RenderTexture LightingMask => lightingMask;
        private void OnEnable()
        {
            view = GetComponent<Camera>();
            view.depthTextureMode |= DepthTextureMode.Depth;
        }

        private void OnPreRender()
        {
            view = GetComponent<Camera>();
            if (stencil != null && stencil.width == view.pixelWidth && stencil.height == view.pixelHeight) return;
            Release();
            stencil = new RenderTexture(view.pixelWidth, view.pixelHeight, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                { name = "原版模板缓冲", filterMode = FilterMode.Point };
            stencil.Create();
            lightingMask = new RenderTexture(view.pixelWidth, view.pixelHeight, 16,
                RenderTextureFormat.ARGB32) { name = "原版灯光遮罩" };
            lightingMask.Create();
            Shader.SetGlobalTexture("_lightingRenderGlobalTexture", lightingMask);
            stencilMaterial = new Material(CultOriginalMaterials.FindOriginalShader("Hidden/StencilToRT"))
                { hideFlags = HideFlags.HideAndDontSave };
            quad = new Mesh { hideFlags = HideFlags.HideAndDontSave,
                vertices = new[] { new Vector3(-.5f,-.5f,0),new Vector3(.5f,.5f,0),
                    new Vector3(.5f,-.5f,0),new Vector3(-.5f,.5f,0) },
                uv = new[] {Vector2.zero,Vector2.one,Vector2.right,Vector2.up},
                triangles = new[] {0,1,2,1,0,3} };
            stencilCommands = new CommandBuffer { name = "咩咩启示录·原版模板缓冲" };
            stencilCommands.SetRenderTarget(stencil, BuiltinRenderTextureType.CameraTarget);
            stencilCommands.ClearRenderTarget(false, true, Color.black);
            stencilCommands.DrawMesh(quad, Matrix4x4.identity, stencilMaterial, 0, 0);
            stencilCommands.SetGlobalTexture("_StencilBufferGlobalTex", stencil);
            stencilCommands.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
            view.AddCommandBuffer(CameraEvent.AfterForwardOpaque, stencilCommands);
        }

        [ImageEffectOpaque]
        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (maskCamera == null)
            {
                var child = new GameObject("原版灯光遮罩镜头") { hideFlags = HideFlags.HideAndDontSave };
                child.transform.SetParent(transform, false);
                maskCamera = child.AddComponent<Camera>();
            }
            maskCamera.CopyFrom(view);
            maskCamera.enabled = false;
            maskCamera.cullingMask = 1 << 20;
            maskCamera.clearFlags = CameraClearFlags.Nothing;
            maskCamera.allowHDR = false;
            maskCamera.allowMSAA = false;
            maskCamera.targetTexture = lightingMask;
            var active = RenderTexture.active;
            RenderTexture.active = lightingMask;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = active;
            var light = GetComponent<CultOriginalLighting>().mainLight;
            var shadows = light != null ? light.shadows : LightShadows.None;
            try
            {
                if (light != null) light.shadows = LightShadows.None;
                maskCamera.SetTargetBuffers(lightingMask.colorBuffer, source.depthBuffer);
                maskCamera.Render();
            }
            finally { if (light != null) light.shadows = shadows; }
            Graphics.Blit(source, destination);
        }
        private void OnDisable() { Release(); }
        private void Release()
        {
            if (stencilCommands != null)
            {
                if (view != null) view.RemoveCommandBuffer(CameraEvent.AfterForwardOpaque, stencilCommands);
                stencilCommands.Dispose(); stencilCommands = null;
            }
            if (stencil != null) { stencil.Release(); DestroyImmediate(stencil); }
            if (lightingMask != null) { lightingMask.Release(); DestroyImmediate(lightingMask); }
            if (quad != null) DestroyImmediate(quad);
            if (stencilMaterial != null) DestroyImmediate(stencilMaterial);
            if (maskCamera != null) DestroyImmediate(maskCamera.gameObject);
        }
    }
}
