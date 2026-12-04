Shader "Direland/剖面地基" {
Properties{_Top("截面上缘",Color)=(.29,.185,.19,1) _Foot("底部",Color)=(.016,.009,.012,1)}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass{Tags{"LightMode"="UniversalForwardOnly"} HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
CBUFFER_START(UnityPerMaterial)
half4 _Top,_Foot;
CBUFFER_END
struct V{float4 clip:SV_POSITION;float3 local:TEXCOORD0;}; V vert(float3 p:POSITION){V o;o.clip=TransformObjectToHClip(p);o.local=p;return o;}
half4 frag(V i):SV_Target{float t=saturate(1+i.local.y/4.55);float diag=(i.local.x+i.local.z*.7-i.local.y*.85)*3.15;
float stripe=smoothstep(.12,.48,frac(diag))*(1.0-smoothstep(.59,.98,frac(diag)));float k=pow(t,1.12)*(.88+.12*stripe);
return half4(lerp(_Foot.rgb,_Top.rgb,k),1);}
ENDHLSL}}}
