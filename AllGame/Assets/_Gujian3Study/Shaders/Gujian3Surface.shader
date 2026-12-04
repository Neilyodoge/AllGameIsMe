Shader "Gujian3/原版材质适配"
{
 Properties
 {
  [MainTexture] _BaseMap("原版颜色 d",2D)="white"{}
  [MainColor] _BaseColor("颜色",Color)=(1,1,1,1)
  [Normal] _BumpMap("原版法线 n",2D)="bump"{}
  _MaterialMap("原版材质数据 m",2D)="gray"{}
  _SpecMask("原版金属／皮肤反射 s",2D)="black"{}
  _IrisMap("原版虹膜",2D)="white"{}
  _ScleraMap("原版巩膜",2D)="white"{}
  _EyeAO("原版眼球遮蔽",2D)="white"{}
  _StrandMap("原版发丝细节",2D)="gray"{}
  _SurfaceKind("材质类型",Float)=0
  _Smoothness("缺少数据时的光泽",Range(0,1))=.2
  _BumpScale("法线强度",Range(0,2))=1
  _GlossScale("原版光泽系数",Range(0,5))=1
  _SpecularScale("原版皮肤反射系数",Range(0,3))=1
  _FuzzScale("原版布料绒光系数",Range(0,2))=1
  _SSSScale("皮肤散射",Range(0,1))=1
  _SubsurfaceColor("皮肤散射颜色",Color)=(1,.45,.3,1)
  _BaseColorPower("原版皮肤颜色指数",Range(.1,2))=1
  _HairBrightness("原版头发亮度",Range(0,4))=2
  _HairGloss("原版头发光泽",Range(0,1))=.65
  _HairSpecular("原版头发反射",Range(0,5))=1
  _HairBacklit("原版头发透光",Range(0,5))=3
  _HairScatter("原版头发散射",Range(0,2))=1
  _HairMipBias("原版头发 Mip 偏移",Range(-2,2))=-1
  _IrisRadius("原版虹膜半径",Range(.05,.3))=.125
  _PupilScale("原版瞳孔比例",Range(.5,1.5))=.9
  _IrisBrightness("原版虹膜亮度",Range(0,2))=1.1
  _LimbusScale("原版角膜边缘",Range(.5,1.5))=1.01
  _EyeHeight("原版眼球深度系数",Range(0,1))=.5
  _EyeAOScale("眼球遮蔽",Range(0,1))=1
  _Cutoff("原版透明裁剪",Range(0,1))=.05
  [Toggle] _AlphaClip("透明裁剪",Float)=0
  [HideInInspector] _HasNormal("",Float)=0
  [HideInInspector] _HasMaterial("",Float)=0
  [HideInInspector] _HasSpec("",Float)=0
  [HideInInspector] _HasEyeTextures("",Float)=0
  [HideInInspector] _SrcBlend("",Float)=1
  [HideInInspector] _DstBlend("",Float)=0
  [HideInInspector] _ZWrite("",Float)=1
  [HideInInspector] _Cull("",Float)=2
  [HideInInspector] _AlphaToMask("",Float)=0
 }
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Cull[_Cull]
  Pass
  {
   Name "Forward" Tags{"LightMode"="UniversalForwardOnly"}
   Blend[_SrcBlend][_DstBlend] ZWrite[_ZWrite] AlphaToMask[_AlphaToMask]
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex GujianVertex
   #pragma fragment GujianFragment
   #pragma multi_compile_instancing
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
   #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
   #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
   #pragma multi_compile _ _FORWARD_PLUS
   #define _SPECULAR_SETUP 1
   #include "Gujian3Lighting.hlsl"
   ENDHLSL
  }
  Pass
  {
   Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"}
   ZWrite On ZTest LEqual ColorMask 0
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex GujianShadowVertex
   #pragma fragment GujianDepth
   #pragma multi_compile_instancing
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Gujian3Lighting.hlsl"
   ENDHLSL
  }
  Pass
  {
   Name "DepthOnly" Tags{"LightMode"="DepthOnly"}
   ZWrite On ColorMask R
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex GujianVertex
   #pragma fragment GujianDepth
   #pragma multi_compile_instancing
   #include "Gujian3Lighting.hlsl"
   ENDHLSL
  }
  Pass
  {
   Name "DepthNormals" Tags{"LightMode"="DepthNormalsOnly"}
   ZWrite On
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex GujianVertex
   #pragma fragment GujianDepthNormals
   #pragma multi_compile_instancing
   #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
   #include "Gujian3Lighting.hlsl"
   ENDHLSL
  }
 }
 Fallback Off
}
