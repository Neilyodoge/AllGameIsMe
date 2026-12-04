Shader "AllGame/SinkingStar/Ocean"{
 Properties{_WaterBase("表层原色",Vector)=(0,.10,.22,1) _WaterDeep("深水原色",Vector)=(0,.23,.46,1) _Wave("原版水纹",2D)="gray"{} _Caustic("原版焦散序列",2D)="white"{} _Fresnel("菲涅尔指数",Float)=1.5}
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent"} Pass{Name "Water" Tags{"LightMode"="UniversalForward"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 TEXTURE2D(_Wave);SAMPLER(sampler_Wave);TEXTURE2D(_Caustic);SAMPLER(sampler_Caustic);float4 _WaterBase,_WaterDeep;float _Fresnel;
 struct A{float4 p:POSITION;};struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float fog:TEXCOORD1;};
 V vert(A a){V o;o.w=TransformObjectToWorld(a.p.xyz);o.pos=TransformWorldToHClip(o.w);o.fog=ComputeFogFactor(o.pos.z);return o;}
 half4 frag(V i):SV_Target{float2 p=i.w.xz;float t=_Time.y;float wave=SAMPLE_TEXTURE2D(_Wave,sampler_Wave,p*.24+float2(t*.018,-t*.012)).r;float b=SAMPLE_TEXTURE2D(_Wave,sampler_Wave,p.yx*.36+float2(-t*.014,t*.009)).r;
 float3 n=normalize(float3((wave-.5)*.22,1,(b-.5)*.17));float fres=pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.w))),max(.5,_Fresnel));float scene=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)),_ZBufferParams);float thickness=max(0,scene+TransformWorldToView(i.w).z);
 float k=smoothstep(.08,2.5,thickness);float3 shallow=max(_WaterDeep.rgb,float3(.018,.20,.33)),deep=max(_WaterBase.rgb,float3(.044,.105,.205));float frame=fmod(floor(t*8),16);
 float ca=SAMPLE_TEXTURE2D(_Caustic,sampler_Caustic,(frac(p*.32+wave*.04)+float2(fmod(frame,4),floor(frame/4)))/4).r;
 float3 col=lerp(shallow,deep,k)+ca*.10*(1-k)+wave*.036;col=lerp(col,float3(.36,.52,.69),fres*.62);float edge=(1-smoothstep(.01,.17,thickness))*(.45+.55*wave);col+=edge*.22;
 return half4(MixFog(col,i.fog),lerp(.32,.95,k)+.04*fres);}
 ENDHLSL}}}
