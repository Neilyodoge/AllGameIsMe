Shader "AllGame/Planet/StylizedSkybox"
{
    Properties
    {
        _SkyTopColor ("Sky Top (Warm Emerald)", Color) = (0.24, 0.48, 0.42, 1)
        _SkyHorizonColor ("Sky Horizon (Mint Teal)", Color) = (0.62, 0.85, 0.78, 1)
        _GroundColor ("Ground Fog/Ambient Color", Color) = (0.50, 0.72, 0.62, 1)
        _HorizonExponent ("Horizon Exponent", Range(0.1, 10.0)) = 2.5
        _StarColor ("Star Particle Color", Color) = (1.0, 0.95, 0.6, 1)
        _StarDensity ("Star Density", Range(1, 100)) = 40.0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyTopColor;
                half4 _SkyHorizonColor;
                half4 _GroundColor;
                float _HorizonExponent;
                half4 _StarColor;
                float _StarDensity;
            CBUFFER_END

            float PseudoRandom(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.viewDirWS = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.viewDirWS);
                float y = dir.y;

                // Sky Gradient
                half3 col;
                if (y > 0.0)
                {
                    float factor = pow(saturate(y), 1.0 / _HorizonExponent);
                    col = lerp(_SkyHorizonColor.rgb, _SkyTopColor.rgb, factor);

                    // Stylized fairy stars
                    float2 uv = dir.xz / (dir.y + 0.3) * _StarDensity;
                    float2 id = floor(uv);
                    float rnd = PseudoRandom(id);
                    if (rnd > 0.96)
                    {
                        float2 f = frac(uv) - 0.5;
                        // 4-pointed cross star mask
                        float d = (abs(f.x) * abs(f.y)) * 10.0;
                        float star = saturate(1.0 - length(f) * 4.0) + saturate(0.1 - d);
                        col += _StarColor.rgb * star * saturate(y * 2.0);
                    }
                }
                else
                {
                    col = lerp(_SkyHorizonColor.rgb, _GroundColor.rgb, saturate(-y * 3.0));
                }

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
