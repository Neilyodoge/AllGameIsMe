Shader "AllGame/SinkingStar/LookDev/Raw" {
 Properties { _Page("原始贴图页",2D)="white" {} _Sign("铭牌",Float)=0 _SourceUV("原尺寸坐标",Vector)=(1,1,0,0) _SourceKind("原图 BC4 或 BC5",Float)=0 }
 SubShader { Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"} Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 TEXTURE2D(_Page); SAMPLER(sampler_Page); float _SSLookdevCh; float _Sign,_SourceKind; float4 _SourceUV;
 struct D {float4 p:SV_POSITION; float2 uv:TEXCOORD0;};
 D vert(float4 p:POSITION,float2 uv:TEXCOORD0){D o;o.p=TransformObjectToHClip(p.xyz);o.uv=uv;return o;}
 half4 frag(D i):SV_Target {half4 v=SAMPLE_TEXTURE2D(_Page,sampler_Page,i.uv*_SourceUV.xy+_SourceUV.zw);
 if(_SourceKind>.5){half2 xy=v.rg*2-1;v.rgb=(_SourceKind<1.5)?v.rrr:half3(v.rg,sqrt(saturate(1-dot(xy,xy)))*.5+.5);v.a=1;
 #ifndef UNITY_COLORSPACE_GAMMA
 v.rgb=SRGBToLinear(v.rgb);
 #endif
 }
 if (_SSLookdevCh<.5||_Sign>.5) return half4(v.rgb,1);
 half c=_SSLookdevCh<1.5?v.r:_SSLookdevCh<2.5?v.g:_SSLookdevCh<3.5?v.b:v.a;
 #ifndef UNITY_COLORSPACE_GAMMA
 if(_SSLookdevCh>3.5)c=SRGBToLinear(c);
 #endif
 return half4(c,c,c,1);}
 ENDHLSL
 } } }
