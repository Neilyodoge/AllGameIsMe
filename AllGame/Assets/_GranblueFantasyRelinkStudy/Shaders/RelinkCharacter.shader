Shader "GranblueStudy/Character" {
Properties {
_BaseMap("原版颜色",2D)="white"{} _BaseColor("颜色",Color)=(1,1,1,1)
_BumpMap("原版法线",2D)="bump"{} _BumpScale("法线强度",Float)=1
_MaskMap("原版遮罩",2D)="white"{} _Cutoff("透明裁切",Range(0,1))=0.02
_ShadowFloor("原版阴影下限",Range(0,1))=0.4 _Cull("剔除",Float)=0
}
SubShader {
Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
Pass {
Name "ForwardLit" Tags {"LightMode"="UniversalForward"} Cull [_Cull]
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "RelinkLocalIbl.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST,_BaseColor; float _BumpScale,_Cutoff,_ShadowFloor,_Cull;
CBUFFER_END
struct A{float4 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;};
struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 t:TEXCOORD2;float2 uv:TEXCOORD3;float fog:TEXCOORD4;};
V vert(A a){V o;VertexPositionInputs p=GetVertexPositionInputs(a.p.xyz);o.p=p.positionCS;o.w=p.positionWS;VertexNormalInputs n=GetVertexNormalInputs(a.n,a.t);o.n=n.normalWS;o.t=float4(n.tangentWS,a.t.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(a.uv,_BaseMap);o.fog=ComputeFogFactor(o.p.z);return o;}
half4 frag(V i):SV_Target {
half4 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor;clip(albedo.a-_Cutoff);
half3 nt=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_BumpScale);
half3 n=normalize(i.n);half3 t=normalize(i.t.xyz);half3 b=cross(n,t)*i.t.w;n=normalize(t*nt.x+b*nt.y+n*nt.z);
Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));half nl=saturate(dot(n,sun.direction)*0.5+0.5);half ramp=lerp(_ShadowFloor,1,smoothstep(0.35,0.65,nl)*sun.shadowAttenuation);
half3 ambient=max(SampleSH(n),half3(0.08,0.09,0.12));half3 c=albedo.rgb*(sun.color*ramp+ambient*0.65);
half3 localDiffuse,localSpecular;
if(RelinkEvaluateIbl(i.w,n,reflect(-GetWorldSpaceNormalizeViewDir(i.w),n),1,localDiffuse,localSpecular))
 c=albedo.rgb*(sun.color*ramp*.318310+localDiffuse*.6);
c=MixFog(c,i.fog);return half4(c,1);
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
UsePass "Universal Render Pipeline/Lit/DepthNormals"
}
}
