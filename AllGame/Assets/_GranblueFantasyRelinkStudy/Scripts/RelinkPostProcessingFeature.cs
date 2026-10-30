using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GranblueStudy {
// Only installed in Relink-Renderer. The independent scene Volume owns all values.
public sealed class RelinkPostProcessingFeature : ScriptableRendererFeature {
 public Shader sourceShader;
 Material gradeMaterial,toneMaterial;
 PostPass gradePass,tonePass;
 public override void Create(){
  Release();if(!sourceShader)sourceShader=Shader.Find("Hidden/GranblueStudy/PostProcessing");if(!sourceShader)return;
  gradeMaterial=CoreUtils.CreateEngineMaterial(sourceShader);toneMaterial=CoreUtils.CreateEngineMaterial(sourceShader);
  gradePass=new PostPass(gradeMaterial,0){renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing};
  tonePass=new PostPass(toneMaterial,1){renderPassEvent=RenderPassEvent.AfterRenderingPostProcessing};
 }
 public override void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData data){
  if(gradePass==null||data.cameraData.cameraType==CameraType.Preview||!data.cameraData.postProcessEnabled)return;
  var s=VolumeManager.instance.stack.GetComponent<RelinkPostProcessing>();if(s==null||!s.IsActive())return;
  if(s.grading.value>0&&s.nearCurves.value&&s.farCurves.value){gradePass.Configure(s);renderer.EnqueuePass(gradePass);}
  if(s.tonemap.value){tonePass.Configure(s);renderer.EnqueuePass(tonePass);}
 }
 void Release(){gradePass?.Dispose();tonePass?.Dispose();CoreUtils.Destroy(gradeMaterial);CoreUtils.Destroy(toneMaterial);}
 protected override void Dispose(bool disposing){Release();}
 sealed class PostPass:ScriptableRenderPass {
  readonly Material material;readonly int mode;RTHandle temporary;
  public PostPass(Material m,int mode){material=m;this.mode=mode;if(mode==0)ConfigureInput(ScriptableRenderPassInput.Depth);}
  public void Configure(RelinkPostProcessing s){
   material.SetFloat("_Mode",mode);material.SetFloat("_Exposure",s.exposure.value);material.SetFloat("_SourceUnit",s.sourceUnit.value);
   material.SetFloat("_Grading",s.grading.value);material.SetFloat("_AffectSky",s.affectSky.value?1:0);
   material.SetVector("_NearSettings",s.nearSettings.value);material.SetVector("_FarSettings",s.farSettings.value);material.SetVector("_Distances",s.distances.value);
   material.SetTexture("_NearCurves",s.nearCurves.value);material.SetTexture("_FarCurves",s.farCurves.value);
  }
  public override void OnCameraSetup(CommandBuffer cmd,ref RenderingData data){
   var d=data.cameraData.cameraTargetDescriptor;d.depthBufferBits=0;d.msaaSamples=1;
   RenderingUtils.ReAllocateIfNeeded(ref temporary,d,FilterMode.Bilinear,TextureWrapMode.Clamp,name:"_RelinkIndependentPost");
  }
  public override void Execute(ScriptableRenderContext context,ref RenderingData data){
   var target=data.cameraData.renderer.cameraColorTargetHandle;var cmd=CommandBufferPool.Get(mode==0?"弗尔卡·近远景调色":"弗尔卡·独立色调映射");
   try{Blitter.BlitCameraTexture(cmd,target,temporary,material,0);Blitter.BlitCameraTexture(cmd,temporary,target);context.ExecuteCommandBuffer(cmd);}
   finally{CommandBufferPool.Release(cmd);}
  }
  public void Dispose(){temporary?.Release();temporary=null;}
 }
}
}
