Shader "Hidden/RiskOfRainStudy/RampFog"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            half4 Frag(Varyings i):SV_Target
            {
                half4 col=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,i.texcoord);
                float depth=Linear01Depth(SampleSceneDepth(i.texcoord),_ZBufferParams);
                // ppSceneBlackbeach: fogZero=-.01, fogOne=.169, intensity=.945.
                float t=saturate((depth+.01)/.179);
                float3 first=float3(.2226,.36249837,.6),mid=float3(.23487006,.37286302,.5471698),last=float3(.45056072,.5683462,.70754719);
                float3 fog=t<.5?lerp(first,mid,t*2):lerp(mid,last,t*2-1);
                float alpha=t<.5?lerp(0,.5529412,t*2):lerp(.5529412,1,t*2-1);
                float strength=alpha*.945;
                if(depth>.9999)strength*=1-.713;
                return half4(lerp(col.rgb,fog,strength),col.a);
            }
            ENDHLSL
        }
    }
}
