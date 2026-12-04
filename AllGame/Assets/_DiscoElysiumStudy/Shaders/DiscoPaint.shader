Shader "DiscoStudy/原画底层"
{
 Properties{
  [MainTexture]_BaseMap("原版底色",2D)="black"{}
  _PackedHeight("原版虚拟高度 RG",2D)="black"{}
  _Occlusion("原版虚拟纹理 O",2D)="white"{}
  _Field("室内烘焙光场",2D)="gray"{}
  _Gradient("原版晨光色带",2D)="white"{}
  _Lift("暗部保留",Range(0,1))=.35
 }
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry-450"}
 Pass{
 Name "PaintDepth" Tags{"LightMode"="SRPDefaultUnlit"}
 Cull Off ZWrite On ZTest LEqual
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_PackedHeight);SAMPLER(sampler_PackedHeight);
 TEXTURE2D(_Occlusion);SAMPLER(sampler_Occlusion);TEXTURE2D(_Field);SAMPLER(sampler_Field);TEXTURE2D(_Gradient);SAMPLER(sampler_Gradient);
 CBUFFER_START(UnityPerMaterial)
 float _Lift;
 CBUFFER_END
 struct I{float4 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
 V Vert(I i){V o;o.world=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.world);o.uv=i.uv;return o;}
 struct Output{half4 color:SV_Target;float depth:SV_Depth;};
 Output Frag(V i){
  Output o;
  float2 rg=SAMPLE_TEXTURE2D(_PackedHeight,sampler_PackedHeight,i.uv).rg;
  // FO/FO-BG: _OLDHEIGHTMAP_ON. Reconstruct a world point along the ortho ray.
  float h=(frac(dot(rg,float2(1.0/256,1))+.1)-.1)*100;
  float3 ray=GetViewForwardDir();float3 wp=i.world+ray*((h-i.world.y)/min(ray.y,-.0001));
  float4 cp=TransformWorldToHClip(wp);o.depth=cp.z/cp.w;
  #if defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES3)
   o.depth=o.depth*.5+.5;
  #endif
  half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
  float3 field=SAMPLE_TEXTURE2D(_Field,sampler_Field,i.uv).rgb;float2 normalXZ=field.xz*2-1;
  float atten=saturate(saturate((dot(normalXZ*rsqrt(max(1e-6,dot(normalXZ,normalXZ))),normalize(float2(.9853,.0072)))+.12)*.5+.5)+field.y);
  float loc=SAMPLE_TEXTURE2D(_Occlusion,sampler_Occlusion,i.uv).r;
  float u=atten*max(.25,min(1,tan(min(.999,loc)*1.5707)));
  half3 tint=SAMPLE_TEXTURE2D(_Gradient,sampler_Gradient,float2(u,.5)).rgb;
  o.color=half4(base*lerp(tint,1,_Lift)*1.51,1);return o;
 }
 ENDHLSL
 }}
}