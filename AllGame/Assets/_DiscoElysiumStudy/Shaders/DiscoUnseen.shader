Shader "DiscoStudy/开局未探索区域"
{
 Properties {
  _PackedHeight("原画高度 RG",2D)="black"{}
  _Zone("二楼开局遮罩",2D)="black"{}
  _Density("遮蔽强度",Range(0,1))=.98
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+499" "RenderType"="Transparent" }
  Pass {
   Name "UnseenRooms" Tags {"LightMode"="SRPDefaultUnlit"}
   Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_PackedHeight);SAMPLER(sampler_PackedHeight);
   TEXTURE2D(_Zone);SAMPLER(sampler_Zone);
   CBUFFER_START(UnityPerMaterial)
   float _Density;
   CBUFFER_END
   struct Input{float4 position:POSITION;float2 uv:TEXCOORD0;};
   struct Varying{float4 position:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
   Varying Vert(Input i){Varying o;o.world=TransformObjectToWorld(i.position.xyz);o.position=TransformWorldToHClip(o.world);o.uv=i.uv;return o;}
   half4 Frag(Varying i):SV_Target{
    float2 rg=SAMPLE_TEXTURE2D(_PackedHeight,sampler_PackedHeight,i.uv).rg;
    float y=(frac(rg.x/256+rg.y+.1)-.1)*100;
    float3 dir=GetViewForwardDir();
    float2 worldXZ=i.world.xz+dir.xz*((y-i.world.y)/min(dir.y,-.0001));
    float2 zoneUV=(worldXZ+24)/64;
    if(any(zoneUV<0)||any(zoneUV>1))discard;
    half alpha=SAMPLE_TEXTURE2D(_Zone,sampler_Zone,zoneUV).r*_Density;
    return half4(.008,.009,.012,alpha);
   }
   ENDHLSL
  }
 }
}