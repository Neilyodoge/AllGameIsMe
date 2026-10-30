Shader "Hidden/GranblueStudy/PostProcessing" {
SubShader {Tags {"RenderPipeline"="UniversalPipeline"}
Pass {ZTest Always ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 TEXTURE2D(_NearCurves);SAMPLER(sampler_NearCurves);
 TEXTURE2D(_FarCurves);SAMPLER(sampler_FarCurves);
 float _Mode,_Exposure,_SourceUnit,_Grading,_AffectSky;
 float4 _NearSettings,_FarSettings,_Distances;
 float3 Filmic(float3 x){x=max(x,0);return max(0,((x*(.15*x+.05)+.004)/(x*(.15*x+.5)+.06)-.066666667)*1.379064);}
 float3 InverseFilmic(float3 y){
  // Analytic inverse of the same rational curve; retain HDR until the final tone pass.
  y=min(max(y,0),1.28);float3 t=y/1.379064+.066666667;
  float3 a=.15*(t-1),b=.5*t-.05,c=.06*t-.004;
  return max(0,(-b-sqrt(max(0,b*b-4*a*c)))/(2*a));
 }
 float Curve(float x,int channel,bool nearField){
  // Source curve extends highlights beyond its last key rather than clamping them.
  if(x>=1)return x;
  float2 uv=float2(saturate(x)*(1023.0/1024.0)+.5/1024.0,.5);
  float4 value=nearField?SAMPLE_TEXTURE2D_LOD(_NearCurves,sampler_NearCurves,uv,0):SAMPLE_TEXTURE2D_LOD(_FarCurves,sampler_FarCurves,uv,0);
  return value[channel];
 }
 float3 Grade(float3 unityHdr,float4 settings,bool nearField){
  // color_correction_hdr.pso: HSV offset, logarithmic contrast, display-space curves.
  float exposureSource=_Exposure*_SourceUnit;
  float3 hsv=RgbToHsv(max(0,unityHdr/_SourceUnit));hsv.x=frac(hsv.x+settings.y);hsv.y=saturate(hsv.y+settings.z);hsv.z*=settings.w;
  float3 color=HsvToRgb(hsv)+.0001;
  float pivot=sqrt(exposureSource)-.5;
  color=exp2((log2(max(color,1e-8))-pivot)*settings.x+pivot+(1-settings.x)*.5);
  color=LinearToSRGB(Filmic(color*exposureSource));
  color=float3(Curve(color.r,0,nearField),Curve(color.g,1,nearField),Curve(color.b,2,nearField));
  color=float3(Curve(color.r,3,nearField),Curve(color.g,3,nearField),Curve(color.b,3,nearField));
  return InverseFilmic(SRGBToLinear(max(color,0)))/_Exposure;
 }
 half4 Frag(Varyings i):SV_Target {
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float4 color=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,i.texcoord);
  if(_Mode>.5){color.rgb=saturate(Filmic(color.rgb*_Exposure));return color;}
  float raw=SampleSceneDepth(i.texcoord);
  #if UNITY_REVERSED_Z
   bool sky=raw<=0;
  #else
   bool sky=raw>=1;
  #endif
  if(sky&&_AffectSky<.5)return color;
  float depth=LinearEyeDepth(raw,_ZBufferParams);
  bool nearField=depth<=_Distances.y;
  float t=nearField?saturate((depth-_Distances.x)/max(.001,_Distances.y-_Distances.x)):saturate((depth-_Distances.z)/max(.001,_Distances.w-_Distances.z));
  t=t*t*(3-2*t);float weight=(nearField?1-t:t)*_Grading;
  color.rgb=lerp(color.rgb,Grade(color.rgb,nearField?_NearSettings:_FarSettings,nearField),weight);
  return color;
 }
 ENDHLSL
}}
}
