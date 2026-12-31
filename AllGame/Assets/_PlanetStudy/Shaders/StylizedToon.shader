Shader "AllGame/Planet/StylizedToon"
{
    Properties
    {
        _BaseMap ("Base Map (Albedo)", 2D) = "white" {}
        _BaseColor ("Base Color Tint", Color) = (1, 1, 1, 1)
        _ShadowColor ("Shadow Color Tint", Color) = (0.7, 0.78, 0.85, 1)
        _ShadowThreshold ("Shadow Threshold", Range(0, 1)) = 0.5
        _ShadowSmoothness ("Shadow Smoothness", Range(0.001, 0.5)) = 0.05
        
        [Header(Outline)]
        _OutlineColor ("Outline Color", Color) = (0.2, 0.15, 0.18, 1)
        _OutlineWidth ("Outline Width", Range(0, 10)) = 1.8
        
        [Header(Curved World)]
        _Curvature ("Planet Curvature (k)", Float) = 0.0012
        _CurveStartDist ("Curve Start Distance", Float) = 5.0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        half4 _BaseColor;
        half4 _ShadowColor;
        half _ShadowThreshold;
        half _ShadowSmoothness;
        half4 _OutlineColor;
        float _OutlineWidth;
        float _Curvature;
        float _CurveStartDist;
    CBUFFER_END

    TEXTURE2D(_BaseMap);
    SAMPLER(sampler_BaseMap);

    // Curved World Vertex Displacement
    float3 ApplyPlanetCurve(float3 worldPos)
    {
        float3 camPos = _WorldSpaceCameraPos.xyz;
        float dist = distance(worldPos.xz, camPos.xz);
        float d = max(0.0, dist - _CurveStartDist);
        worldPos.y -= _Curvature * d * d;
        return worldPos;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        // Forward Pass (Toon Shading)
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                posWS = ApplyPlanetCurve(posWS);
                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                float3 normal = normalize(input.normalWS);

                // Main directional light
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float NdotL = dot(normal, mainLight.direction);
                
                // 2-band Stylized Cel Shading
                float halfLambert = NdotL * 0.5 + 0.5;
                float shadowTerm = mainLight.shadowAttenuation;
                float litFactor = halfLambert * shadowTerm;
                
                float toonRamp = smoothstep(_ShadowThreshold - _ShadowSmoothness, _ShadowThreshold + _ShadowSmoothness, litFactor);
                half3 litColor = lerp(_ShadowColor.rgb * albedo.rgb, albedo.rgb, toonRamp);

                half3 finalColor = litColor * (mainLight.color + unity_AmbientSky.rgb);
                return half4(finalColor, albedo.a);
            }
            ENDHLSL
        }

        // Outline Pass (Normal Extrusion in Object/View space)
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vertOutline(Attributes input)
            {
                Varyings output;
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                posWS = ApplyPlanetCurve(posWS);

                // View-distance independent extrusion
                float dist = distance(_WorldSpaceCameraPos.xyz, posWS);
                float extrusion = _OutlineWidth * 0.0015 * saturate(dist * 0.1);
                posWS += normalWS * extrusion;

                output.positionCS = TransformWorldToHClip(posWS);
                return output;
            }

            half4 fragOutline(Varyings input) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
