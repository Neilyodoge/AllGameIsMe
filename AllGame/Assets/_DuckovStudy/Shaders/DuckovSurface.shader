Shader "DuckovStudy/SodaSurface"
{
    Properties
    {
        _BaseMap("原版基础贴图",2D)="white"{}
        _BaseColor("基础颜色",Color)=(1,1,1,1)
        _Tint("原版染色",Color)=(1,1,1,1)
        _BumpMap("原版法线",2D)="bump"{}
        _BumpScale("法线强度",Float)=1
        _MetallicGlossMap("原版金属光滑度",2D)="white"{}
        _Metallic("金属度",Range(0,1))=0
        _Smoothness("光滑度",Range(0,1))=0.1
        _OcclusionMap("原版遮蔽",2D)="white"{}
        _OcclusionStrength("遮蔽强度",Range(0,1))=1
        _EmissionMap("原版自发光",2D)="white"{}
        _EmissionColor("自发光",Color)=(0,0,0,1)
        _HurtValue("受击",Range(0,1))=0
        _Cutoff("裁切",Range(0,1))=0.5
        _Cull("剔除",Float)=2
        [HideInInspector]_Surface("Surface",Float)=0
        [HideInInspector]_AlphaClip("AlphaClip",Float)=0
        [HideInInspector]_SpecColor("Spec",Color)=(.2,.2,.2,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile_fog
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "DuckovOriginalLights.hlsl"
            float4 _Tint;
            float _HurtValue;
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float4 tangentOS:TANGENT; float2 uv:TEXCOORD0; float2 uv2:TEXCOORD1; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 positionWS:TEXCOORD1; half3 normalWS:TEXCOORD2; half4 tangentWS:TEXCOORD3; DECLARE_LIGHTMAP_OR_SH(lightmapUV,vertexSH,4); half fog:TEXCOORD5; };
            V Vert(A a)
            {
                V o=(V)0; VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz); VertexNormalInputs n=GetVertexNormalInputs(a.normalOS,a.tangentOS);
                o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=n.normalWS;o.tangentWS=half4(n.tangentWS,a.tangentOS.w*GetOddNegativeScale());
                o.uv=TRANSFORM_TEX(a.uv,_BaseMap);OUTPUT_LIGHTMAP_UV(a.uv2,unity_LightmapST,o.lightmapUV);OUTPUT_SH(o.normalWS,o.vertexSH);o.fog=ComputeFogFactor(p.positionCS.z);return o;
            }
            half4 Frag(V i):SV_Target
            {
                SurfaceData s;InitializeStandardLitSurfaceData(i.uv,s);s.albedo*=_Tint.rgb;
                s.emission+=saturate(_HurtValue)*half3(1.5,.45,.25);
                InputData d=(InputData)0;d.positionWS=i.positionWS;
                half3 bitangent=cross(i.normalWS,i.tangentWS.xyz)*i.tangentWS.w;
                d.normalWS=NormalizeNormalPerPixel(TransformTangentToWorld(s.normalTS,half3x3(i.tangentWS.xyz,bitangent,i.normalWS)));
                d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);d.shadowCoord=TransformWorldToShadowCoord(i.positionWS);
                d.bakedGI=SAMPLE_GI(i.lightmapUV,i.vertexSH,d.normalWS);d.vertexLighting=VertexLighting(i.positionWS,d.normalWS);
                d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);d.shadowMask=SAMPLE_SHADOWMASK(i.lightmapUV);
                half4 c=UniversalFragmentPBR(d,s);
                c.rgb+=DuckovOriginalLightContribution(i.positionWS,d.normalWS,s.albedo,lerp(.04,1,s.metallic));
                c.rgb=MixFog(c.rgb,i.fog);return c;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
