Shader "GranblueStudy/SourceEnvironment" {
Properties {
 _BaseMap("原版底层颜色",2D)="white"{} _BumpMap("原版底层法线",2D)="bump"{} _SourceMask("原版底层 MROH",2D)="white"{}
 _LayerMap("原版第二层颜色",2D)="white"{} _LayerNormal("原版第二层法线",2D)="bump"{} _LayerMask("原版第二层 MROH",2D)="white"{}
 _BaseColor("底层覆盖颜色",Color)=(1,1,1,1) _LayerColor("第二层覆盖颜色",Color)=(1,1,1,1)
 _Uv0("底层 UV 缩放／角度／世界坐标",Vector)=(1,1,0,0) _Uv1("第二层 UV 缩放／角度／世界坐标",Vector)=(1,1,0,0)
 _WorldUV("原版世界 UV 缩放",Vector)=(1,1,1,1) _Scroll("原版 UV 滚动",Vector)=(0,0,0,0)
 _MapScale("底层颜色／法线／遮罩频率",Vector)=(1,1,1,0)
 _BaseOverrides("底层颜色／金属／粗糙度／法线开关",Vector)=(0,0,0,1) _LayerOverrides("第二层覆盖开关",Vector)=(0,0,0,1)
 _MaterialValues("覆盖金属与粗糙度",Vector)=(0,1,0,1)
 _BlendParams("顶点通道／AO 混合／AO 次方／高度混合范围",Vector)=(0,0,0,1)
 _UpBlend("上表面混合／次方／强制法线／强度",Vector)=(0,1,0,.5)
 _WetParams("原版湿润开关／顶点通道／颜色倍率／粗糙度倍率",Vector)=(0,3,1,1) _WetNormal("原版湿润法线",Float)=1
 _UseUV2("原版第二套 UV",Float)=0 _UseVertexOcclusion("原版顶点 AO",Float)=0 _Layered("原版双层材质",Float)=0
 _Cutoff("原版裁切阈值",Float)=0 _AlphaClip("原版透明裁切",Float)=0 _Cull("原版剔除",Float)=2 _FlipBackNormal("反转背面法线",Float)=0
}
SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);TEXTURE2D(_SourceMask);SAMPLER(sampler_SourceMask);
  TEXTURE2D(_LayerMap);SAMPLER(sampler_LayerMap);TEXTURE2D(_LayerNormal);SAMPLER(sampler_LayerNormal);TEXTURE2D(_LayerMask);SAMPLER(sampler_LayerMask);
  CBUFFER_START(UnityPerMaterial)
  float4 _BaseMap_ST,_BaseColor,_LayerColor,_Uv0,_Uv1,_WorldUV,_Scroll,_MapScale,_BaseOverrides,_LayerOverrides,_MaterialValues,_BlendParams,_UpBlend,_WetParams;
  float _UseUV2,_UseVertexOcclusion,_Layered,_Cutoff,_AlphaClip,_Cull,_FlipBackNormal,_WetNormal;
  CBUFFER_END
  struct A{float4 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;float2 uv2:TEXCOORD1;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
  struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 t:TEXCOORD2;float2 uv:TEXCOORD3;float4 color:TEXCOORD4;float fog:TEXCOORD5;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
  V vert(A a){V o=(V)0;UNITY_SETUP_INSTANCE_ID(a);UNITY_TRANSFER_INSTANCE_ID(a,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);VertexPositionInputs p=GetVertexPositionInputs(a.p.xyz);VertexNormalInputs n=GetVertexNormalInputs(a.n,a.t);o.p=p.positionCS;o.w=p.positionWS;o.n=n.normalWS;o.t=float4(n.tangentWS,a.t.w*GetOddNegativeScale());o.uv=lerp(a.uv,a.uv2,_UseUV2);o.color=a.color;o.fog=ComputeFogFactor(o.p.z);return o;}
  float2 sourceUV(float2 uv,float3 world,float4 config,float2 tile,float2 scroll){float angle=-radians(config.z);float s=sin(angle),c=cos(angle);uv-=.5;uv=float2(c*uv.x-s*uv.y,s*uv.x+c*uv.y)+.5;uv=uv*config.xy+float2(scroll.x,-scroll.y)*_Time.y;return config.w>.5?float2(-world.x,world.z)*tile*.25:uv;}
  SurfaceData sourceSurface(V i,FRONT_FACE_TYPE facing,out half3 n) {
   UNITY_SETUP_INSTANCE_ID(i);
   float2 uv0=sourceUV(i.uv,i.w,_Uv0,_WorldUV.xy,_Scroll.xy);
   half4 a0=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv0*_MapScale.x);
   if(_AlphaClip>.5)clip(a0.a-_Cutoff);
   half4 m0=SAMPLE_TEXTURE2D(_SourceMask,sampler_SourceMask,uv0*_MapScale.z);
   half3 n0=_BaseOverrides.w>.5?UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,uv0*_MapScale.y)):half3(0,0,1);
   a0.rgb=lerp(a0.rgb,_BaseColor.rgb,_BaseOverrides.x);
   m0.x=lerp(m0.x,_MaterialValues.x,_BaseOverrides.y);m0.y=lerp(m0.y,_MaterialValues.y,_BaseOverrides.z);
   half3 albedo=a0.rgb;half3 nt=n0;half metallic=m0.x,roughness=m0.y,occlusion=m0.z;
   if(_Layered>.5){
    float2 uv1=sourceUV(i.uv,i.w,_Uv1,_WorldUV.zw,_Scroll.zw);
    half3 a1=SAMPLE_TEXTURE2D(_LayerMap,sampler_LayerMap,uv1).rgb;
    half4 m1=SAMPLE_TEXTURE2D(_LayerMask,sampler_LayerMask,uv1);
    half3 n1=_LayerOverrides.w>.5?UnpackNormal(SAMPLE_TEXTURE2D(_LayerNormal,sampler_LayerNormal,uv1)):half3(0,0,1);
    a1=lerp(a1,_LayerColor.rgb,_LayerOverrides.x);m1.x=lerp(m1.x,_MaterialValues.z,_LayerOverrides.y);m1.y=lerp(m1.y,_MaterialValues.w,_LayerOverrides.z);
    float w=i.color[(int)clamp(_BlendParams.x,0,3)];
    float up=saturate((normalize(i.n).y*.5+.5-_UpBlend.y)/max(1e-5,1-_UpBlend.y));up=pow(smoothstep(0,1,up),_UpBlend.y)*_UpBlend.x;
    w=saturate(max(w,up)*pow(abs(m0.z),_BlendParams.z)+(1-m0.z)*_BlendParams.y);
    float h0=(1-w)*(1+m0.w),h1=w*(1+m1.w),threshold=max(h0,h1)-_BlendParams.w;
    h0=max(0,h0-threshold);h1=max(0,h1-threshold);w=h1/max(1e-5,h0+h1);
    albedo=lerp(a0.rgb,a1,w);metallic=lerp(m0.x,m1.x,w);roughness=lerp(m0.y,m1.y,w);occlusion=lerp(m0.z,m1.z,w);
    float normalWeight=lerp(w,_UpBlend.w,_UpBlend.z);
    nt=normalize(float3(lerp(n0.xy/max(1e-5,n0.z),n1.xy/max(1e-5,n1.z),normalWeight),1));
   }
   if(_WetParams.x>.5){
    float wet=saturate(i.color[(int)clamp(_WetParams.y,0,3)]);
    albedo*=lerp(1,_WetParams.z,wet);roughness*=lerp(1,_WetParams.w,wet);
    nt=normalize(lerp(nt,lerp(half3(0,0,1),nt,_WetNormal),wet));occlusion=lerp(occlusion,lerp(1,occlusion,_WetNormal),wet);
   }
   occlusion*=lerp(1,i.color.a,_UseVertexOcclusion);
   n=normalize(i.n);if(_FlipBackNormal>.5)n*=IS_FRONT_VFACE(facing,1,-1);
   half3 t=normalize(i.t.xyz),b=cross(n,t)*i.t.w;n=normalize(t*nt.x+b*nt.y+n*nt.z);
   SurfaceData surface=(SurfaceData)0;surface.albedo=albedo;surface.metallic=saturate(metallic);surface.smoothness=saturate(1-roughness);surface.normalTS=nt;surface.occlusion=saturate(occlusion);surface.alpha=1;
   return surface;
  }
  half4 sourceDepth(V i):SV_Target {
   UNITY_SETUP_INSTANCE_ID(i);
   float2 uv=sourceUV(i.uv,i.w,_Uv0,_WorldUV.xy,_Scroll.xy);
   if(_AlphaClip>.5)clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv*_MapScale.x).a-_Cutoff);
   return 0;
  }
 ENDHLSL
 Pass {
  Name "ForwardLit" Tags {"LightMode"="UniversalForward"} Cull [_Cull]
  HLSLPROGRAM
  #pragma target 4.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
  #pragma multi_compile_fragment _ _SHADOWS_SOFT
  #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
  #pragma multi_compile_fog
  #pragma multi_compile_instancing
  #include "RelinkLocalIbl.hlsl"
  half4 frag(V i,FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target {
   half3 n;SurfaceData surface=sourceSurface(i,facing,n);
   InputData input=(InputData)0;input.positionWS=i.w;input.normalWS=n;input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.w);input.shadowCoord=TransformWorldToShadowCoord(i.w);input.bakedGI=SampleSH(n);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.p);input.shadowMask=half4(1,1,1,1);
   half4 result;
   half3 diffuseIbl,specularIbl;
   if(RelinkEvaluateIbl(i.w,n,reflect(-input.viewDirectionWS,n),1-surface.smoothness,diffuseIbl,specularIbl)){
    Light sun=GetMainLight(input.shadowCoord);float nl=saturate(dot(n,sun.direction));float roughness=max(.04,1-surface.smoothness);
    half3 h=SafeNormalize(input.viewDirectionWS+sun.direction);float nh=saturate(dot(n,h)),lh=saturate(dot(sun.direction,h));
    float r4=Pow4(roughness),denom=nh*nh*(r4-1)+1;
    float specular=r4/max(.00001,12.566371*(roughness+.5)*lh*lh*denom*denom);
    half3 direct=surface.albedo*sun.color*nl*sun.shadowAttenuation*((1-surface.metallic)*.318310+surface.metallic*specular);
    AmbientOcclusionFactor screenAo=GetScreenSpaceAmbientOcclusion(input.normalizedScreenSpaceUV);
    direct*=screenAo.directAmbientOcclusion;
    half3 indirect=RelinkEnvironmentBrdf(surface.albedo,surface.metallic,roughness,dot(n,input.viewDirectionWS),diffuseIbl,specularIbl)*min(surface.occlusion,screenAo.indirectAmbientOcclusion);
    result=half4(direct+indirect,1);
   }else result=UniversalFragmentPBR(input,surface);
   result.rgb=MixFog(result.rgb,i.fog);return result;
  }
  ENDHLSL
 }
 Pass {
  Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} Cull [_Cull] ZWrite On ZTest LEqual ColorMask 0
  HLSLPROGRAM
  #pragma target 3.5
  #pragma vertex shadowVert
  #pragma fragment sourceDepth
  #pragma multi_compile_instancing
  #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
  float3 _LightDirection;
  float3 _LightPosition;
  V shadowVert(A a){
   V o=vert(a);
   #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 lightDirection=normalize(_LightPosition-o.w);
   #else
    float3 lightDirection=_LightDirection;
   #endif
   o.p=TransformWorldToHClip(ApplyShadowBias(o.w,normalize(o.n),lightDirection));
   #if UNITY_REVERSED_Z
    o.p.z=min(o.p.z,UNITY_NEAR_CLIP_VALUE*o.p.w);
   #else
    o.p.z=max(o.p.z,UNITY_NEAR_CLIP_VALUE*o.p.w);
   #endif
   return o;
  }
  ENDHLSL
 }
 Pass {
  Name "DepthOnly" Tags {"LightMode"="DepthOnly"} Cull [_Cull] ZWrite On ColorMask R
  HLSLPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment sourceDepth
  #pragma multi_compile_instancing
  ENDHLSL
 }
 Pass {
  Name "DepthNormals" Tags {"LightMode"="DepthNormals"} Cull [_Cull] ZWrite On
  HLSLPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment depthNormals
  #pragma multi_compile_instancing
  #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
  half4 depthNormals(V i,FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target {
   half3 n;sourceSurface(i,facing,n);
   #if defined(_GBUFFER_NORMALS_OCT)
    float2 oct=PackNormalOctQuadEncode(n);return half4(PackFloat2To888(saturate(oct*.5+.5)),0);
   #else
    return half4(n,0);
   #endif
  }
  ENDHLSL
 }
}
}
