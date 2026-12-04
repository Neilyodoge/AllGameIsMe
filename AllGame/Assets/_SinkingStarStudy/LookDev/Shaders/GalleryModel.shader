Shader "AllGame/SinkingStar/LookDev/Model" {
Properties {
 _Base("基础色",2D)="white"{} _N("法线",2D)="gray"{} _Mask("双色遮罩",2D)="white"{} _O("裁切",2D)="white"{}
 _CA("颜色 A",Vector)=(1,1,1,1) _CB("颜色 B",Vector)=(1,1,1,1) _Info("法线 双色 裁切 透明通道",Vector)=(0,0,0,0) _MC("染色通道",Float)=0
}
SubShader {Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass { Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
TEXTURE2D(_Base);TEXTURE2D(_N);TEXTURE2D(_Mask);TEXTURE2D(_O);SAMPLER(sampler_Base);
CBUFFER_START(UnityPerMaterial)
float4 _CA,_CB,_Info;float _MC;
CBUFFER_END
struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;float3 n:TEXCOORD2;float3 t:TEXCOORD3;float3 b:TEXCOORD4;};
V vert(float4 p:POSITION,float2 uv:TEXCOORD0,float3 n:NORMAL,float4 t:TANGENT){V o;o.w=TransformObjectToWorld(p.xyz);o.p=TransformWorldToHClip(o.w);o.uv=float2(uv.x,1-uv.y);o.n=TransformObjectToWorldNormal(n);o.t=TransformObjectToWorldDir(t.xyz);o.b=cross(o.n,o.t)*t.w;return o;}
#define S(T) SAMPLE_TEXTURE2D(T,sampler_Base,i.uv)
float4 dataRGB(float4 x){
#ifndef UNITY_COLORSPACE_GAMMA
x.rgb=LinearToSRGB(x.rgb);
#endif
return x;}
half4 frag(V i,FRONT_FACE_TYPE side:FRONT_FACE_SEMANTIC):SV_Target {
 if(_Info.z>.5)clip(dataRGB(S(_O))[(int)_Info.w]-.43);
 half4 a=S(_Base);float k=_Info.y*dataRGB(S(_Mask))[(int)_MC];float3 color=a.rgb*lerp(_CA.rgb,_CB.rgb,k);
 float2 xy=(dataRGB(S(_N)).rg*2-1)*_Info.x;float3 n=SafeNormalize(i.n*sqrt(saturate(1-dot(xy,xy)))+xy.x*i.t+xy.y*i.b);
 n*=IS_FRONT_VFACE(side,1,-1);float3 light=normalize(float3(-.5,.83,-.32)),h=SafeNormalize(light+GetWorldSpaceNormalizeViewDir(i.w));
 float3 sky=lerp(float3(.17,.18,.22),float3(.46,.50,.53),n.y*.5+.5);
 return half4(color*(sky+float3(1,.91,.76)*saturate(dot(n,light)))+.045*pow(saturate(dot(n,h)),lerp(80,9,a.a))*(1-a.a),1);
}
ENDHLSL
}}}

