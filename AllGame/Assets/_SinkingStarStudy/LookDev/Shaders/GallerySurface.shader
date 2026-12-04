Shader "AllGame/SinkingStar/LookDev/Surface" {
 Properties {
 _A("基础层",2D)="white" {} _B("第二层",2D)="white" {}
 _N("法线",2D)="gray" {} _NB("第二层法线",2D)="gray" {}
 _T("染色 A",2D)="white" {} _TB("染色 B",2D)="white" {} _O("不透明度",2D)="white" {}
 _M("混合遮罩",2D)="gray" {} _C("双实例色遮罩",2D)="white" {}
 _MR("混合区域",Vector)=(1,1,0,0) _CR("染色遮罩区域",Vector)=(1,1,0,0)
 _EA("实例颜色 A",Vector)=(1,1,1,1) _EB("实例颜色 B",Vector)=(1,1,1,1)
 _TintUV("区域取样中心和范围",Vector)=(.5,.5,1,1)
 _BlendInfo("遮罩通道 / 硬度 / 使用混合图",Vector)=(0,0,1,0)
 _HasColorMask("启用双色",Float)=0
 _VertexMix("地表顶点红通道",Float)=.43 _OnlyB("仅有 B 层",Float)=0
 _AR("基础色区域",Vector)=(1,1,0,0) _BR("第二层区域",Vector)=(1,1,0,0)
 _NR("法线区域",Vector)=(1,1,0,0) _NBR("第二层法线区域",Vector)=(1,1,0,0)
 _TR("染色区域",Vector)=(1,1,0,0) _TBR("第二染色区域",Vector)=(1,1,0,0) _OR("不透明度区域",Vector)=(1,1,0,0)
 _CA("原材质色 A",Vector)=(1,1,1,1) _CB("原材质色 B",Vector)=(1,1,1,1)
 _Flags("B / N / NB / 裁切",Vector)=(0,0,0,0) _Response("金属度 / 粗糙度最小和最大",Vector)=(0,0,1,0)
 }
 SubShader { Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"} Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 TEXTURE2D(_A);TEXTURE2D(_B);TEXTURE2D(_N);TEXTURE2D(_NB);TEXTURE2D(_T);TEXTURE2D(_TB);TEXTURE2D(_O);SAMPLER(sampler_linear_clamp);
 TEXTURE2D(_M);TEXTURE2D(_C);
 CBUFFER_START(UnityPerMaterial)
 float4 _AR,_BR,_NR,_NBR,_TR,_TBR,_OR,_CA,_CB,_Flags,_Response;
 float4 _MR,_CR,_EA,_EB,_TintUV,_BlendInfo;float _HasColorMask,_VertexMix,_OnlyB;
 CBUFFER_END
 struct D {float4 p:SV_POSITION;float2 uv:TEXCOORD0; float3 pos:TEXCOORD1; float3 right:TEXCOORD2;float3 up:TEXCOORD3;float3 forward:TEXCOORD4;};
 D vert(float4 p:POSITION,float2 uv:TEXCOORD0){D o;o.pos=TransformObjectToWorld(p.xyz);o.p=TransformWorldToHClip(o.pos);o.uv=uv;o.right=TransformObjectToWorldDir(float3(1,0,0));o.up=TransformObjectToWorldDir(float3(0,1,0));o.forward=TransformObjectToWorldDir(float3(0,0,1));return o;}
 #define TAP(tex,rect) SAMPLE_TEXTURE2D(tex,sampler_linear_clamp, i.uv*rect.xy+rect.zw)
 float3 unpackN(float3 d){
 #ifndef UNITY_COLORSPACE_GAMMA
 d=LinearToSRGB(d);
 #endif
 float2 xy=d.rg*2-1; return float3(xy,sqrt(saturate(1-dot(xy,xy))));}
 half4 frag(D i):SV_Target {
 float4 a=TAP(_A,_AR), b=TAP(_B,_BR); if(_Flags.w>.5)clip(TAP(_O,_OR).r-.20);
 float w=smoothstep(.35,.65,i.uv.x)*_Flags.x;
 float4 mk=TAP(_M,_MR),cm=TAP(_C,_CR);
 #ifndef UNITY_COLORSPACE_GAMMA
 mk.rgb=LinearToSRGB(mk.rgb);cm.rgb=LinearToSRGB(cm.rgb);
 #endif
 float mw=mk[(int)clamp(_BlendInfo.x,0,3)];
 if(_BlendInfo.w>.5)w=saturate(_VertexMix+_BlendInfo.z*(_VertexMix+mw-1))*_Flags.x;
 w=max(w,_OnlyB);
 float2 tu=frac(_TintUV.xy+(i.uv-.5)*_TintUV.zw);
 float3 ta=SAMPLE_TEXTURE2D(_T,sampler_linear_clamp,tu*_TR.xy+_TR.zw).rgb;
 float3 tb=SAMPLE_TEXTURE2D(_TB,sampler_linear_clamp,tu*_TBR.xy+_TBR.zw).rgb;
 float3 ca=_EA.rgb*_CA.rgb,cb=_EB.rgb*_CB.rgb;
 float3 alb=lerp(a.rgb*ta*lerp(ca,cb,_HasColorMask*cm[(int)clamp(_BlendInfo.y,0,3)]),b.rgb*tb*cb,w);
 float3 na=lerp(float3(0,0,1),unpackN(TAP(_N,_NR).rgb),_Flags.y),nb=lerp(float3(0,0,1),unpackN(TAP(_NB,_NBR).rgb),_Flags.z);
 float3 tn=normalize(lerp(na,nb,w));float3 n=normalize(tn.x*i.right+tn.y*i.forward+tn.z*i.up);
 float3 l=normalize(float3(-.46,.82,.34));float3 v=GetWorldSpaceNormalizeViewDir(i.pos);float3 h=normalize(l+v);
 float r=saturate(lerp(_Response.y,_Response.z,lerp(a.a,b.a,w)));float m=saturate(_Response.x);
 float gloss=pow(saturate(dot(n,h)),exp2(lerp(8.5,2,r)))*(1-r)*.75;
 float3 sky=float3(.31,.36,.44);float3 sun=float3(.89,.80,.66);
 return half4(alb*(sky+sun*saturate(dot(n,l)))*(1-.45*m)+lerp(.045.xxx,alb,m)*gloss,1);}
 ENDHLSL
 } } }
