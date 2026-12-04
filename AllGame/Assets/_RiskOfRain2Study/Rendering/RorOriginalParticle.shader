Shader "RiskOfRainStudy/OriginalParticleAdapter"
{
    Properties
    {
        _MainTex("原版主贴图",2D)="white" {}
        _RemapTex("原版颜色渐变",2D)="white" {}
        _Cloud1Tex("原版噪声",2D)="white" {}
        _TintColor("颜色",Color)=(1,1,1,1)
        _Boost("亮度",Float)=1
        _AlphaBoost("透明度强度",Float)=1
        _AlphaBias("透明度偏移",Float)=0
        _UseRemap("颜色渐变",Float)=0
        _CloudsOn("噪声调制",Float)=0
        _CutoffScroll("滚动",Vector)=(0,0,0,0)
        _SrcBlend("源混合",Float)=5
        _DstBlend("目标混合",Float)=10
        _ZWrite("深度写入",Float)=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_RemapTex); SAMPLER(sampler_RemapTex);
            TEXTURE2D(_Cloud1Tex); SAMPLER(sampler_Cloud1Tex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST,_TintColor,_CutoffScroll;
            float _Boost,_AlphaBoost,_AlphaBias,_UseRemap,_CloudsOn;
            CBUFFER_END
            struct A {float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct V {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            V vert(A v) {V o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=TRANSFORM_TEX(v.uv,_MainTex);o.color=v.color;return o;}
            half4 frag(V i):SV_Target
            {
                half4 t=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                half noise=SAMPLE_TEXTURE2D(_Cloud1Tex,sampler_Cloud1Tex,i.uv+_CutoffScroll.xy*_Time.y).r;
                half value=saturate(t.r*lerp(1,noise,_CloudsOn)+_AlphaBias);
                half4 ramp=SAMPLE_TEXTURE2D(_RemapTex,sampler_RemapTex,float2(value,.5));
                half alpha=saturate(t.a*value*_AlphaBoost)*i.color.a*_TintColor.a;
                half3 rgb=lerp(t.rgb,ramp.rgb,_UseRemap)*i.color.rgb*_TintColor.rgb*_Boost;
                return half4(rgb,alpha);
            }
            ENDHLSL
        }
    }
}
