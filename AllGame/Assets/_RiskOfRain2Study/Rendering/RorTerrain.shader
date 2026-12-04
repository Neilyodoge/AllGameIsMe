Shader "RiskOfRainStudy/Terrain"
{
    Properties
    {
        _BaseColor("Color",Color)=(1,1,1,1)
        _RedChannelTopTex("Original Top",2D)="white"{}
        _RedChannelSideTex("Original Side",2D)="white"{}
        _GreenChannelTex("Original Green",2D)="white"{}
        _BlueChannelTex("Original Blue",2D)="white"{}
        _TextureFactor("World UV scale",Float)=.04
        _BlendPower("Projection exponent",Float)=19.1
        _RedChannelBias("Red weight",Float)=1
        _GreenChannelBias("Green weight",Float)=1.87
        _BlueChannelBias("Blue weight",Float)=.74
        _Cull("Cull",Float)=2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull [_Cull]
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_RedChannelTopTex); SAMPLER(sampler_RedChannelTopTex);
            TEXTURE2D(_RedChannelSideTex); SAMPLER(sampler_RedChannelSideTex);
            TEXTURE2D(_GreenChannelTex); SAMPLER(sampler_GreenChannelTex);
            TEXTURE2D(_BlueChannelTex); SAMPLER(sampler_BlueChannelTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _RedChannelTopTex_ST, _RedChannelSideTex_ST, _GreenChannelTex_ST, _BlueChannelTex_ST;
            float _TextureFactor, _BlendPower, _RedChannelBias, _GreenChannelBias, _BlueChannelBias, _Cull;
            CBUFFER_END
            struct A { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float4 color:COLOR; };
            V vert(A i) { V o; o.world=TransformObjectToWorld(i.vertex.xyz); o.pos=TransformWorldToHClip(o.world); o.normal=TransformObjectToWorldNormal(i.normal);o.color=i.color;return o; }
            float3 tri(TEXTURE2D_PARAM(tex,smp),float3 p,float3 w,float4 st)
            {return SAMPLE_TEXTURE2D(tex,smp,p.zy*st.xy+st.zw).rgb*w.x+SAMPLE_TEXTURE2D(tex,smp,p.xz*st.xy+st.zw).rgb*w.y+SAMPLE_TEXTURE2D(tex,smp,p.xy*st.xy+st.zw).rgb*w.z;}
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.normal),w=pow(abs(n),max(1,_BlendPower));w/=max(.0001,w.x+w.y+w.z);
                float3 p=i.world*_TextureFactor;
                float3 side=tri(TEXTURE2D_ARGS(_RedChannelSideTex,sampler_RedChannelSideTex),p,w,_RedChannelSideTex_ST);
                float3 top=SAMPLE_TEXTURE2D(_RedChannelTopTex,sampler_RedChannelTopTex,p.xz*_RedChannelTopTex_ST.xy+_RedChannelTopTex_ST.zw).rgb;
                float3 green=tri(TEXTURE2D_ARGS(_GreenChannelTex,sampler_GreenChannelTex),p,w,_GreenChannelTex_ST);
                float3 blue=tri(TEXTURE2D_ARGS(_BlueChannelTex,sampler_BlueChannelTex),p,w,_BlueChannelTex_ST);
                float3 blend=max(i.color.rgb*float3(_RedChannelBias,_GreenChannelBias,_BlueChannelBias),0);
                if(dot(blend,1)<.001)blend=float3(1,0,0);blend/=max(.001,blend.x+blend.y+blend.z);
                float3 albedo=(lerp(side,top,w.y)*blend.x+green*blend.y+blue*blend.z)*_BaseColor.rgb;
                Light light=GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 lighting=SampleSH(n)+light.color*saturate(dot(n,light.direction))*light.shadowAttenuation;
                return half4(albedo*lighting,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
