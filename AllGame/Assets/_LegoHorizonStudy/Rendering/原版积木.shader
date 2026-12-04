Shader "LegoHorizon/原版积木" {
Properties{
 _BrickPalette("原版实例改色",2D)="black"{}
 _ColorRow("覆盖表行",Float)=0
 _BaseMap("印花",2D)="white"{}
 _Surface("原版表面粗糙度",2D)="gray"{}
 _Gloss("塑料光泽",Range(0,1))=.66
 _Metal("金属度",Range(0,1))=0
 _Decal("使用印花",Range(0,1))=0
 _Glow("自发光",Range(0,2))=0
}
SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass{
 Name "乐高积木" Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BrickPalette);TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_Surface);SAMPLER(sampler_Surface);
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST;half _Gloss,_Metal,_Decal,_Glow;float _ColorRow;
 CBUFFER_END
 struct In{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float2 brick:TEXCOORD1;half4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V{float4 clip:SV_POSITION;float3 pos:TEXCOORD0;half3 n:TEXCOORD1;float2 uv:TEXCOORD2;half4 col:COLOR;half fog:TEXCOORD3;};
 V vert(In i){UNITY_SETUP_INSTANCE_ID(i);V o;VertexPositionInputs p=GetVertexPositionInputs(i.p.xyz);o.clip=p.positionCS;o.pos=p.positionWS;o.n=TransformObjectToWorldNormal(i.n);o.uv=i.uv;o.col=i.c;if(_ColorRow>0){uint cw,ch;_BrickPalette.GetDimensions(cw,ch);if(i.brick.x<cw){half4 over=LOAD_TEXTURE2D(_BrickPalette,int2(round(i.brick.x),round(_ColorRow)));o.col.rgb=lerp(i.c.rgb,over.rgb,over.a);}}o.fog=ComputeFogFactor(p.positionCS.z);return o;}
 half4 frag(V i):SV_Target{
 half3 n=normalize(i.n),v=SafeNormalize(GetWorldSpaceViewDir(i.pos));
 half3 base=SRGBToLinear(i.col.rgb);half4 d=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
 base=lerp(base,d.rgb,_Decal*d.a);
 half rough=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,i.uv).r;
 InputData id=(InputData)0;id.positionWS=i.pos;id.normalWS=n;id.viewDirectionWS=v;id.shadowCoord=TransformWorldToShadowCoord(i.pos);id.bakedGI=max(SampleSH(n),0);id.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);id.shadowMask=1;
 SurfaceData sd=(SurfaceData)0;sd.albedo=base;sd.alpha=1;sd.metallic=_Metal;sd.smoothness=saturate(_Gloss+(.5-rough)*.17);sd.occlusion=1;sd.emission=base*_Glow;sd.normalTS=half3(0,0,1);
 half4 c=UniversalFragmentPBR(id,sd);c.rgb=MixFog(c.rgb,i.fog);return c;}
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
}
}