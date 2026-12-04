using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RiskOfRainStudy
{
    /// <summary>URP adaptation of the source RampFog parameters; original shader bytecode is not reused.</summary>
    public sealed class RorFogFeature : ScriptableRendererFeature
    {
        public Shader shader;
        Material material;
        FogPass pass;
        public override void Create()
        {
            if (shader == null) shader = Shader.Find("Hidden/RiskOfRainStudy/RampFog");
            if (shader == null) return;
            CoreUtils.Destroy(material); material = CoreUtils.CreateEngineMaterial(shader);
            pass = new FogPass(material) { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
        }
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        { if (pass != null && data.cameraData.cameraType != CameraType.Preview && data.cameraData.cameraType != CameraType.Reflection) renderer.EnqueuePass(pass); }
        protected override void Dispose(bool disposing) { pass?.Dispose(); CoreUtils.Destroy(material); }
        sealed class FogPass : ScriptableRenderPass
        {
            readonly Material mat;
            RTHandle temp;
            public FogPass(Material material) { mat = material; ConfigureInput(ScriptableRenderPassInput.Depth); }
            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData data)
            { var d = data.cameraData.cameraTargetDescriptor; d.depthBufferBits = 0; d.msaaSamples = 1; RenderingUtils.ReAllocateIfNeeded(ref temp, d, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "RorFogTemp"); }
            public override void Execute(ScriptableRenderContext context, ref RenderingData data)
            {
                var cmd = CommandBufferPool.Get("雨中冒险2 原关卡雾");
                var color = data.cameraData.renderer.cameraColorTargetHandle;
                Blitter.BlitCameraTexture(cmd, color, temp, mat, 0); Blitter.BlitCameraTexture(cmd, temp, color);
                context.ExecuteCommandBuffer(cmd); CommandBufferPool.Release(cmd);
            }
            public void Dispose() => temp?.Release();
        }
    }
}
