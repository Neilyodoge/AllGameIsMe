// Surface math recovered from RogueRush/RR_MasterShader_Splatmap D3D11 programs
// 256/257 (sharedassets24.assets material 16). See Tools/inspect_original_shader.py.
Shader "Blackveil Study/Original Terrain Splatmap"
{
    Properties
    {
        _B_Atlas("Original albedo array", 2DArray) = "" {}
        _N_Atlas("Original normal array", 2DArray) = "" {}
        _P_Atlas("Original roughness/metal/AO/height array", 2DArray) = "" {}
        _SplatMap("Original blend mask", 2D) = "black" {}
        _Color("Source tint", Color) = (1,1,1,1)
        _UseVertexColour("Use vertex blend mask", Float) = 1
        _Tiling("World tiling", Float) = 20
        _TilingCliffs("Cliff world tiling", Float) = 22
        _UV_Rotate90("Rotate UV", Float) = 0
        _Roughness_Multiply("Roughness offset", Float) = 0
        _Metalness_Multiply("Metalness offset", Float) = 0
        _AO_Multiply("AO offset", Float) = 0
        _NormalStrength("Cliff normal strength", Float) = 1
        [HideInInspector] _BaseMap("Depth base", 2D) = "white" {}
        [HideInInspector] _BaseColor("Depth tint", Color) = (1,1,1,1)
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _Surface("Surface", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex TerrainVertex
            #pragma fragment TerrainFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D_ARRAY(_B_Atlas); SAMPLER(sampler_B_Atlas);
            TEXTURE2D_ARRAY(_N_Atlas); SAMPLER(sampler_N_Atlas);
            TEXTURE2D_ARRAY(_P_Atlas); SAMPLER(sampler_P_Atlas);
            TEXTURE2D(_SplatMap); SAMPLER(sampler_SplatMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _UseVertexColour, _Tiling, _TilingCliffs, _UV_Rotate90;
                float _Roughness_Multiply, _Metalness_Multiply, _AO_Multiply, _NormalStrength;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float3 color : TEXCOORD4;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 5);
                half4 fogAndVertexLight : TEXCOORD6;
                float4 shadowCoord : TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings TerrainVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                output.tangentWS = float4(normal.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = input.uv;
                output.color = input.color.rgb;
                OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, output.lightmapUV);
                OUTPUT_SH(normal.normalWS, output.vertexSH);
                output.fogAndVertexLight = half4(ComputeFogFactor(position.positionCS.z),
                    VertexLighting(position.positionWS, normal.normalWS));
                output.shadowCoord = GetShadowCoord(position);
                return output;
            }
            float SoftLight(float baseValue, float blend)
            {
                return blend < 0.5 ? (1 - 2 * blend) * baseValue * baseValue + 2 * blend * baseValue :
                    2 * baseValue * (1 - blend) + sqrt(max(0, baseValue)) * (2 * blend - 1);
            }
            float3 SourceNormal(float2 uv, float layer)
            {
                float4 packed = SAMPLE_TEXTURE2D_ARRAY(_N_Atlas, sampler_N_Atlas, uv, layer);
                packed.x *= packed.w;
                float2 xy = packed.xy * 2 - 1;
                return float3(xy, sqrt(1 - saturate(dot(xy, xy))));
            }
            float3 Whiteout(float3 a, float3 b)
            {
                return normalize(float3(a.xy + b.xy, a.z * b.z));
            }
            half4 TerrainFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 worldUV = _UV_Rotate90 != 0 ? input.positionWS.zx : input.positionWS.xz;
                float2 uv = worldUV / _Tiling;
                float2 cliffUV = worldUV / _TilingCliffs;
                float3 mask = _UseVertexColour != 0 ? input.color :
                    SAMPLE_TEXTURE2D(_SplatMap, sampler_SplatMap, input.uv).rgb;
                float4 p0 = SAMPLE_TEXTURE2D_ARRAY(_P_Atlas, sampler_P_Atlas, uv, 0);
                float4 p1 = SAMPLE_TEXTURE2D_ARRAY(_P_Atlas, sampler_P_Atlas, uv, 1);
                float4 p2 = SAMPLE_TEXTURE2D_ARRAY(_P_Atlas, sampler_P_Atlas, uv, 2);
                float4 p3 = SAMPLE_TEXTURE2D_ARRAY(_P_Atlas, sampler_P_Atlas, cliffUV, 3);
                float h0 = SoftLight(mask.r, p0.a);
                float h01 = saturate(max(h0, 0.5 - p1.a));
                float w1 = smoothstep(0.2, 0.7, h0 - (0.5 - p1.a));
                float h1 = SoftLight(mask.g, h01);
                float h012 = saturate(max(h1, 0.5 - p2.a));
                float w2 = smoothstep(0.45, 0.68, h1 - (0.5 - p2.a));
                float h2 = SoftLight(max(pow(max(0, input.color.b), 0.4545), mask.b), h012);
                float w3 = smoothstep(0.5, 1, h2 - (0.5 - p3.a));
                float3 b0 = SAMPLE_TEXTURE2D_ARRAY(_B_Atlas, sampler_B_Atlas, uv, 0).rgb;
                float3 b1 = SAMPLE_TEXTURE2D_ARRAY(_B_Atlas, sampler_B_Atlas, uv, 1).rgb;
                float3 b2 = SAMPLE_TEXTURE2D_ARRAY(_B_Atlas, sampler_B_Atlas, uv, 2).rgb;
                float3 b3 = SAMPLE_TEXTURE2D_ARRAY(_B_Atlas, sampler_B_Atlas, cliffUV, 3).rgb;
                float3 packed = lerp(lerp(lerp(p0.rgb, p1.rgb, w1), p2.rgb, w2), p3.rgb, w3);
                const float3 flat = float3(0,0,1);
                float3 n01 = Whiteout(lerp(SourceNormal(uv, 0), flat, w1),
                    lerp(flat, SourceNormal(uv, 1), w1));
                float3 n012 = Whiteout(n01, lerp(flat, SourceNormal(uv, 2), w2));
                float3 n3 = SourceNormal(cliffUV, 3);
                float strength = lerp(0.1, _NormalStrength, input.color.b);
                n3.xy *= strength;
                n3.z = lerp(1, n3.z, saturate(strength));
                float3 normalTS = Whiteout(n012, lerp(flat, n3, w3));
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(lerp(lerp(b0, b1, w1), b2, w2) * _Color.rgb, b3, w3);
                surface.metallic = saturate(packed.g + _Metalness_Multiply);
                surface.smoothness = 1 - saturate(packed.r + _Roughness_Multiply);
                surface.occlusion = saturate(packed.b + _AO_Multiply);
                surface.normalTS = normalTS;
                surface.alpha = 1;
                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                float3 bitangentWS = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
                lighting.normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS,
                    float3x3(input.tangentWS.xyz, bitangentWS, input.normalWS)));
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = input.shadowCoord;
                lighting.fogCoord = input.fogAndVertexLight.x;
                lighting.vertexLighting = input.fogAndVertexLight.yzw;
                lighting.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, lighting.normalWS);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = SAMPLE_SHADOWMASK(input.lightmapUV);
                half4 result = UniversalFragmentPBR(lighting, surface);
                result.rgb = MixFog(result.rgb, lighting.fogCoord);
                return result;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
