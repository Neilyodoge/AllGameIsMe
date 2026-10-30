Shader "GranblueStudy/SourceSky" {
Properties { _Tex("原版 BC6H 天空",Cube)=""{} _Exposure("曝光换算",Float)=0.2 _SourceEuler("原版旋转（度）",Vector)=(180,42.535,180,0) }
SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"} Cull Off ZWrite Off
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURECUBE(_Tex);SAMPLER(sampler_Tex);
CBUFFER_START(UnityPerMaterial)
float _Exposure;float4 _SourceEuler;
CBUFFER_END
struct A {float4 vertex:POSITION;};struct V {float4 vertex:SV_POSITION;float3 direction:TEXCOORD0;};
V vert(A v){V o;o.vertex=TransformObjectToHClip(v.vertex.xyz);o.direction=v.vertex.xyz;return o;}
float3 rotateSource(float3 d){
 float3 a=-radians(_SourceEuler.xyz);float3 s=sin(a),c=cos(a);
 d=float3(c.z*d.x-s.z*d.y,s.z*d.x+c.z*d.y,d.z);
 d=float3(c.y*d.x+s.y*d.z,d.y,-s.y*d.x+c.y*d.z);
 return float3(d.x,c.x*d.y-s.x*d.z,s.x*d.y+c.x*d.z);
}
half4 frag(V i):SV_Target {float3 sourceDirection=float3(-i.direction.x,i.direction.y,i.direction.z);return half4(SAMPLE_TEXTURECUBE(_Tex,sampler_Tex,rotateSource(sourceDirection)).rgb*_Exposure,1);}
ENDHLSL
}
}
}
