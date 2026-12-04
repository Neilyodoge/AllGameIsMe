Shader "DuckovStudy/CharacterShowBack"
{
    Properties { [HDR]_BaseColor("原版遮挡轮廓颜色",Color)=(0,2.35769,5.34031,.22) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite Off ZTest Greater Cull Back Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _BaseColor;
            struct V {float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;};
            V vert(float4 p:POSITION,float3 n:NORMAL) {V o;o.w=TransformObjectToWorld(p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(n);return o;}
            half4 frag(V i):SV_Target {float rim=pow(1-saturate(dot(normalize(i.n),GetWorldSpaceNormalizeViewDir(i.w))),3);return half4(_BaseColor.rgb, _BaseColor.a*(.25+rim*.75));}
            ENDHLSL
        }
    }
}
