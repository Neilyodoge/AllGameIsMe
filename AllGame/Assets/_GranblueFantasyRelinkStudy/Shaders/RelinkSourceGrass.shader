Shader "GranblueStudy/SourceGrass" {
Properties {
 _GrassColor("原版逐株颜色",Color)=(.3,.4,.15,1)
 _PaintColor("原版逐株绘制颜色",Color)=(.3,.4,.15,1)
 _RootColor("原版根部颜色",Color)=(.19,.25,.147,1)
 _FarColor("原版远景颜色",Color)=(.722,.8,.48,.99)
 _WaveColor("原版风浪颜色",Color)=(.53,.55,.57,2)
 _WindTexture("原版风场",2D)="gray"{}
 _WindParams("静摆速度／静摆强度／波浪强度／波浪速度",Vector)=(.6,20.488,2,1.2)
 _WindEnabled("风摆开关",Float)=1
}
SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 TEXTURE2D(_WindTexture);SAMPLER(sampler_WindTexture);
 CBUFFER_START(UnityPerMaterial)
 float4 _RootColor,_FarColor,_WaveColor,_WindParams;
 float _WindEnabled;
 CBUFFER_END
 UNITY_INSTANCING_BUFFER_START(GrassInstances)
 UNITY_DEFINE_INSTANCED_PROP(float4,_GrassColor)
 UNITY_DEFINE_INSTANCED_PROP(float4,_PaintColor)
 UNITY_INSTANCING_BUFFER_END(GrassInstances)
 struct A {float4 position:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float2 uv2:TEXCOORD1;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 position:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv2:TEXCOORD2;float4 color:COLOR;float wave:TEXCOORD3;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a){
  V o=(V)0;UNITY_SETUP_INSTANCE_ID(a);UNITY_TRANSFER_INSTANCE_ID(a,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
  float3 world=TransformObjectToWorld(a.position.xyz);
  // Source wind texture and authored vertex weights; the full source bend solver remains separate.
  float2 sourceXZ=float2(-world.x,world.z);
  float2 field=SAMPLE_TEXTURE2D_LOD(_WindTexture,sampler_WindTexture,sourceXZ*(-.125)+_Time.y*_WindParams.x*(-.125),0).rg;
  float weight=saturate(a.uv2.y)*a.color.b;
  float2 sway=(field-.5)*_WindParams.y*.003+sin(_Time.y*_WindParams.w+sourceXZ*.2)*_WindParams.z*.01;
  world.xz+=sway*weight*_WindEnabled;
  o.world=world;o.position=TransformWorldToHClip(world);o.normal=TransformObjectToWorldNormal(a.normal);o.uv2=a.uv2;o.color=a.color;o.wave=saturate(field.r*_WindParams.z*.1)*_WindEnabled;return o;
 }
 ENDHLSL
 Pass {Name "ForwardLit" Tags {"LightMode"="UniversalForward"} Cull Off ZWrite On
  HLSLPROGRAM
  #pragma target 4.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_instancing
  #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
  #pragma multi_compile_fragment _ _SHADOWS_SOFT
  #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
  #include "RelinkLocalIbl.hlsl"
  half4 frag(V i):SV_Target {
   UNITY_SETUP_INSTANCE_ID(i);
   float4 plant=UNITY_ACCESS_INSTANCED_PROP(GrassInstances,_GrassColor);
   float4 paint=UNITY_ACCESS_INSTANCED_PROP(GrassInstances,_PaintColor);
   float height=saturate(i.uv2.y),start=.8-.3*i.color.g;
   float gradient=saturate((height-start)/max(.001,1-start));
   float3 color=lerp(plant.rgb,paint.rgb,gradient);
   color=lerp(color,_RootColor.rgb,saturate(1-height/max(.001,i.color.r)));
   float3 view=_WorldSpaceCameraPos-i.world;float distance=length(view);
   float farWeight=saturate(smoothstep(16,50,distance)-plant.a)*(1-saturate(view.y/max(distance,.001)));
   color=lerp(color,_FarColor.rgb*_FarColor.a,farWeight);
   color=lerp(color,color*_WaveColor.rgb*_WaveColor.a,i.wave);
   float3 albedo=SRGBToLinear(max(0,color));
   half3 n=normalize(i.normal),diffuse,specular;
   Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
   if(!RelinkEvaluateIbl(i.world,n,reflect(-normalize(view),n),1,diffuse,specular))diffuse=SampleSH(n);
   AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.position));
   float3 direct=sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation*.318310;
   return half4(albedo*(direct*ao.directAmbientOcclusion+diffuse*ao.indirectAmbientOcclusion),1);
  }
  ENDHLSL
 }
 Pass {Name "DepthOnly" Tags {"LightMode"="DepthOnly"} Cull Off ZWrite On ColorMask R
  HLSLPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment fragDepth
  #pragma multi_compile_instancing
  half4 fragDepth(V i):SV_Target{return 0;}
  ENDHLSL
 }
 Pass {Name "DepthNormals" Tags {"LightMode"="DepthNormals"} Cull Off ZWrite On
  HLSLPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment fragNormal
  #pragma multi_compile_instancing
  #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
  half4 fragNormal(V i):SV_Target{
   half3 n=normalize(i.normal);
   #if defined(_GBUFFER_NORMALS_OCT)
    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n)*.5+.5)),0);
   #else
    return half4(n,0);
   #endif
  }
  ENDHLSL
 }
}
}
