using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GranblueStudy {
// Attached only to the Relink renderer; scene Volume controls whether it runs.
public sealed class RelinkAtmosphereFeature : ScriptableRendererFeature {
 public Shader sourceShader;
 Material material,toneMaterial;
 AtmospherePass pass,tonePass;
 public override void Create(){
  pass?.Dispose();tonePass?.Dispose();CoreUtils.Destroy(material);CoreUtils.Destroy(toneMaterial);
  if(!sourceShader)sourceShader=Shader.Find("Hidden/GranblueStudy/SourceAtmosphere");
  if(!sourceShader)return;
  material=CoreUtils.CreateEngineMaterial(sourceShader);
  toneMaterial=CoreUtils.CreateEngineMaterial(sourceShader);
  pass=new AtmospherePass(material,false){renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing};
  tonePass=new AtmospherePass(toneMaterial,true){renderPassEvent=RenderPassEvent.AfterRenderingPostProcessing};
 }
 public override void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData data){
  if(pass==null||data.cameraData.cameraType==CameraType.Preview)return;
  var settings=VolumeManager.instance.stack.GetComponent<RelinkAtmosphere>();
  if(settings==null||!settings.IsActive())return;
  pass.Configure(settings);renderer.EnqueuePass(pass);
  if(settings.sourceTonemap.value){tonePass.Configure(settings);renderer.EnqueuePass(tonePass);}
 }
 protected override void Dispose(bool disposing){pass?.Dispose();tonePass?.Dispose();CoreUtils.Destroy(material);CoreUtils.Destroy(toneMaterial);}
 sealed class AtmospherePass : ScriptableRenderPass {
  readonly Material material;
  readonly bool tonemap;
  RTHandle temporary;
  public AtmospherePass(Material material,bool tonemap){this.material=material;this.tonemap=tonemap;if(!tonemap)ConfigureInput(ScriptableRenderPassInput.Depth);}
  public void Configure(RelinkAtmosphere s){
   material.SetVector("_FogColor",s.fogColor.value);
   material.SetFloat("_FogIntensity",s.fogIntensity.value*s.lightUnitScale.value);
   // Source UI stores opacity as percent; tangents are already normalized offsets.
   material.SetVector("_FogNear",Key(s.keyNear.value));material.SetVector("_FogMiddle",Key(s.keyMiddle.value));material.SetVector("_FogFar",Key(s.keyFar.value));
   material.SetFloat("_ExposureScale",s.exposureScale.value);material.SetFloat("_SourceTonemap",tonemap?1:0);material.SetFloat("_ApplyFog",tonemap?0:1);
  }
  static Vector4 Key(Vector4 k){k.y*=.01f;return k;}
  public override void OnCameraSetup(CommandBuffer cmd,ref RenderingData data){
   var d=data.cameraData.cameraTargetDescriptor;d.depthBufferBits=0;d.msaaSamples=1;
   RenderingUtils.ReAllocateIfNeeded(ref temporary,d,FilterMode.Bilinear,TextureWrapMode.Clamp,name:"_RelinkAtmosphereCopy");
  }
  public override void Execute(ScriptableRenderContext context,ref RenderingData data){
   var target=data.cameraData.renderer.cameraColorTargetHandle;
   var cmd=CommandBufferPool.Get("Relink 原版雾与色调");
   try{Blitter.BlitCameraTexture(cmd,target,temporary,material,0);Blitter.BlitCameraTexture(cmd,temporary,target);context.ExecuteCommandBuffer(cmd);}
   finally{CommandBufferPool.Release(cmd);}
  }
  public void Dispose(){temporary?.Release();temporary=null;}
 }
}
}
