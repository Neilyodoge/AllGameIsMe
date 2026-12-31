Shader "AllGame/Planet/StylizedGrass"
{
    Properties
    {
        _TopColor ("Grass Top Color (Sunny)", Color) = (0.55, 0.82, 0.35, 1)
        _BottomColor ("Grass Base Color (Cool Mint)", Color) = (0.35, 0.65, 0.45, 1)
        _ShadowColor ("Shadow Color", Color) = (0.28, 0.48, 0.40, 1)
        
        [Header(Curved World)]
        _Curvature ("Planet Curvature (k)", Float) = 0.0012
        _CurveStartDist ("Curve Start Distance", Float) = 5.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _BottomColor;
                half4 _ShadowColor;
                float _Curvature;
                float _CurveStartDist;
            CBUFFER_END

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

            float3 ApplyPlanetCurve(float3 worldPos)
            {
                float3 camPos = _WorldSpaceCameraPos.xyz;
                float dist = distance(worldPos.xz, camPos.xz);
                float d = max(0.0, dist - _CurveStartDist);
                worldPos.y -= _Curvature * d * d;
                return worldPos;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                posWS = ApplyPlanetCurve(posWS);
                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float NdotL = dot(normal, mainLight.direction);
                float halfLambert = saturate(NdotL * 0.5 + 0.5);

                float shadow = mainLight.shadowAttenuation;
                float litFactor = halfLambert * shadow;

                half3 baseGrass = lerp(_BottomColor.rgb, _TopColor.rgb, saturate(normal.y));
                half3 finalColor = lerp(_ShadowColor.rgb, baseGrass * (mainLight.color + unity_AmbientSky.rgb), litFactor);

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}
