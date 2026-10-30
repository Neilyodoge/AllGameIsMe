Shader "Hidden/GranblueStudy/SourceAtmosphere" {
SubShader {
 Tags {"RenderPipeline"="UniversalPipeline"}
 Pass {
  ZTest Always ZWrite Off Cull Off
  HLSLPROGRAM
  #pragma vertex Vert
  #pragma fragment Frag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
  float4 _FogColor,_FogNear,_FogMiddle,_FogFar;
  float _FogIntensity,_ExposureScale,_SourceTonemap,_ApplyFog;
  float FogSegment(float depth,float4 a,float4 b){
   float t=saturate((depth-a.x)/max(.0001,b.x-a.x)),u=1-t;
   return u*u*u*a.y+3*u*u*t*(a.y+a.w)+3*u*t*t*(b.y+b.z)+t*t*t*b.y;
  }
  half4 Frag(Varyings i):SV_Target {
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   float4 color=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,i.texcoord);
   float rawDepth=SampleSceneDepth(i.texcoord);
   float depth=LinearEyeDepth(rawDepth,_ZBufferParams);
   float curve=depth<_FogMiddle.x?FogSegment(depth,_FogNear,_FogMiddle):FogSegment(depth,_FogMiddle,_FogFar);
   // filtershaderfog.pso writes intensity*color and the curve into alpha.
   // useOverlayBlend=false in pc00. The source emissive multiplier is 1 here.
   float amount=saturate(curve*_FogColor.a);
   #if UNITY_REVERSED_Z
    if(rawDepth<=0)amount=0;
   #else
    if(rawDepth>=1)amount=0;
   #endif
   color.rgb=lerp(color.rgb,_FogColor.rgb*_FogIntensity,amount*_ApplyFog);
   if(_SourceTonemap>.5){
    float3 x=max(0,color.rgb*_ExposureScale);
    // tonemap_hdrtoldr.pso. Unity performs the final linear-to-sRGB conversion.
    color.rgb=saturate(((x*(.15*x+.05)+.004)/(x*(.15*x+.5)+.06)-.066666667)*1.379064);
   }
   return color;
  }
  ENDHLSL
 }
}
}
