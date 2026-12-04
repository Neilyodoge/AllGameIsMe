#ifndef GUJIAN3_LIGHTING_INCLUDED
#define GUJIAN3_LIGHTING_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_MaterialMap); SAMPLER(sampler_MaterialMap);
TEXTURE2D(_SpecMask); SAMPLER(sampler_SpecMask);
TEXTURE2D(_IrisMap); SAMPLER(sampler_IrisMap);
TEXTURE2D(_ScleraMap); SAMPLER(sampler_ScleraMap);
TEXTURE2D(_EyeAO); SAMPLER(sampler_EyeAO);
TEXTURE2D(_StrandMap); SAMPLER(sampler_StrandMap);
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;
half4 _BaseColor, _SubsurfaceColor;
half _SurfaceKind, _HasNormal, _HasMaterial, _HasSpec, _HasEyeTextures;
half _Smoothness, _SpecularScale, _BumpScale, _Cutoff, _AlphaClip;
half _FuzzScale, _SSSScale, _GlossScale, _BaseColorPower;
half _HairBrightness, _HairBacklit, _HairScatter, _HairGloss, _HairSpecular, _HairMipBias;
half _IrisRadius, _PupilScale, _IrisBrightness, _LimbusScale, _EyeHeight, _EyeAOScale;
half _SrcBlend, _DstBlend, _ZWrite, _Cull, _AlphaToMask;
CBUFFER_END
struct Attributes
{
 float4 positionOS:POSITION; float3 normalOS:NORMAL; float4 tangentOS:TANGENT; float2 uv:TEXCOORD0;
 UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Varyings
{
 float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1;
 half4 tangentWS:TEXCOORD2; float2 uv:TEXCOORD3; float4 shadowCoord:TEXCOORD4; half fog:TEXCOORD5;
 UNITY_VERTEX_INPUT_INSTANCE_ID
 UNITY_VERTEX_OUTPUT_STEREO
};
Varyings GujianVertex(Attributes v)
{
 Varyings o=(Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);VertexNormalInputs n=GetVertexNormalInputs(v.normalOS,v.tangentOS);
 o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=n.normalWS;
 o.tangentWS=half4(n.tangentWS,v.tangentOS.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(v.uv,_BaseMap);
 o.shadowCoord=GetShadowCoord(p);o.fog=ComputeFogFactor(p.positionCS.z);return o;
}
half4 GujianBase(float2 uv)
{
 half4 b=SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,uv,_SurfaceKind==3?_HairMipBias:0)*_BaseColor;
 if(_AlphaClip>.5)clip(b.a-_Cutoff);return b;
}
half3 GujianNormal(Varyings i,half face)
{
 half3 n=normalize(i.normalWS)*face;
 if(_HasNormal>.5)
 {
  half3 t=normalize(i.tangentWS.xyz);half3 b=normalize(cross(normalize(i.normalWS),t))*i.tangentWS.w;
  half3 nt=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,_SurfaceKind==4?(i.uv-.5)*.5+.5:i.uv),_BumpScale);
  n=normalize(t*nt.x+b*nt.y+n*nt.z);
 }
 return n;
}
half3 GujianExtraLight(Light light,half3 n,half3 v,half3 strand,half3 base,half4 mask,half smoothness,half thickness)
{
 half attenuation=light.distanceAttenuation*light.shadowAttenuation;
 half nl=saturate(dot(n,light.direction));half3 h=SafeNormalize(light.direction+v);
 if(_SurfaceKind==1)
 {
  // Source Cloth MRT: gloss=mask.g, cloth lobe weight=1-mask.r, mask.b.
  half rough=max(.08h,1-smoothness);half invR=rcp(rough);half sinTheta=sqrt(saturate(1-dot(n,h)*dot(n,h)));
  half distribution=(2+invR)*pow(max(.001h,sinTheta),invR)/(2*PI);
  half visibility=rcp(max(.2h,4*(nl+saturate(dot(n,v))-nl*saturate(dot(n,v)))));
  return light.color*attenuation*nl*base*distribution*visibility*(1-mask.r)*mask.b*_FuzzScale;
 }
 if(_SurfaceKind==2)
 {
  // Forward approximation of the source SkinSSS material; no screen-space diffusion claim.
  half3 wrap=saturate((dot(n,light.direction)+half3(.32,.18,.10))/(1+half3(.32,.18,.10)));
  half3 scattering=.28h*max(0,wrap-nl)*base*_SubsurfaceColor.rgb;
  half back=pow(saturate(dot(v,-light.direction)),3)*saturate(-dot(n,light.direction));
  return light.color*attenuation*(scattering+base*_SubsurfaceColor.rgb*back*.15)*thickness*_SSSScale;
 }
 if(_SurfaceKind==3)
 {
  // Source cache 071b12b7: shifted fiber axis from mask.b and separate transmission.
  half th=dot(strand,h);half sinH=sqrt(saturate(1-th*th));half exponent=lerp(16,160,_HairGloss);
  half lobe=pow(max(.001h,sinH),exponent)*smoothstep(-1,0,th);
  half shifted=dot(SafeNormalize(strand+n*.16),h);half secondary=pow(max(.001h,sqrt(saturate(1-shifted*shifted))),exponent*.35);
  half facing=saturate(dot(n,v));half back=saturate(dot(-light.direction,n))*pow(saturate(dot(v,-light.direction)),3);
  half3 spec=lerp(half3(.046521,.046521,.046521),base,.45)*(lobe+secondary*.35)*_HairSpecular;
  half3 transmission=base*back*_HairBacklit*_HairScatter*(.25+.75*mask.g);
  return light.color*attenuation*(spec*max(.15h,nl)+transmission)*(0.5+0.5*facing);
 }
 return 0;
}
half4 GujianFragment(Varyings i,FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target
{
 UNITY_SETUP_INSTANCE_ID(i);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 half face=IS_FRONT_VFACE(facing,1,-1);half4 base=GujianBase(i.uv);
 half3 n=GujianNormal(i,face);half3 v=GetWorldSpaceNormalizeViewDir(i.positionWS);
 half4 mask=_HasMaterial>.5?SAMPLE_TEXTURE2D(_MaterialMap,sampler_MaterialMap,i.uv):half4(.7,.3,1,1);
 half specMask=_HasSpec>.5?SAMPLE_TEXTURE2D(_SpecMask,sampler_SpecMask,i.uv).r:0;
 half metallic=specMask;half smoothness=_Smoothness;half3 specular=.04;half thickness=base.a;
 if(_SurfaceKind==0 || _SurfaceKind==6)
 {
  // GeometryShading_12106 writes R to microfacet.x. LightingShading_104872 computes roughness = max(1 - microfacet.x, .1).
  smoothness=_HasMaterial>.5?mask.r:_Smoothness;
  specular=lerp(half3(.04,.04,.04),base.rgb,metallic);
 }
 else if(_SurfaceKind==1)
 {
  smoothness=saturate(mask.g*_GlossScale);specular=lerp(half3(.04,.04,.04),base.rgb,metallic);
 }
 else if(_SurfaceKind==2)
 {
  base.rgb=pow(max(base.rgb,.00001),_BaseColorPower);
  // Widen the single URP GGX lobe in lieu of the original deferred skin response.
  smoothness=min(.69h,saturate(mask.g*_GlossScale)*.82h);specular=(_HasSpec>.5?specMask:.5)*.08*_SpecularScale;
 }
 else if(_SurfaceKind==3)
 {
  base.rgb*=_HairBrightness;smoothness=.15;specular=0;
 }
 else if(_SurfaceKind==4)
 {
  if(_HasEyeTextures>.5)
  {
   float2 center=i.uv-.5;float radial=length(center);
   half3 t=normalize(i.tangentWS.xyz),b=normalize(cross(i.normalWS,t))*i.tangentWS.w;
   float2 parallax=float2(dot(v,t),dot(v,b))*_EyeHeight*.012*saturate(1-radial/max(_IrisRadius,.001));
   float2 irisUV=(center+parallax)/max(.001,2*_IrisRadius)+.5;
   irisUV=(irisUV-.5)/max(.1,_PupilScale)+.5;
   half3 iris=SAMPLE_TEXTURE2D(_IrisMap,sampler_IrisMap,irisUV).rgb*_IrisBrightness;
   half3 sclera=SAMPLE_TEXTURE2D(_ScleraMap,sampler_ScleraMap,i.uv).rgb;
   half irisMask=1-smoothstep(_IrisRadius-.025,_IrisRadius,radial);
   half limbus=lerp(1,.35,smoothstep(_IrisRadius-.025,_IrisRadius-.005,radial))*_LimbusScale;
   base.rgb=lerp(sclera,iris*limbus,irisMask);
   half ao=SAMPLE_TEXTURE2D(_EyeAO,sampler_EyeAO,i.uv).r;base.rgb*=lerp(1,ao,_EyeAOScale*.5);
  }
  smoothness=.96;specular=.08;
 }
 else if(_SurfaceKind==5) {smoothness=.9;specular=.04;}
 // Pre-filter sharp highlights when normal-map detail is smaller than a pixel.
 float3 dx=ddx((float3)n),dy=ddy((float3)n);
 float variance=min(.12,.25*(dot(dx,dx)+dot(dy,dy)));
 smoothness=1-sqrt(saturate((1-smoothness)*(1-smoothness)+variance));
 SurfaceData surface=(SurfaceData)0;surface.albedo=base.rgb;surface.specular=specular;surface.smoothness=clamp(smoothness,.02,.97);
 surface.metallic=0;surface.normalTS=half3(0,0,1);surface.occlusion=1;surface.alpha=1;
 InputData inputData=(InputData)0;inputData.positionWS=i.positionWS;inputData.normalWS=n;inputData.viewDirectionWS=v;
 #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
 inputData.shadowCoord=i.shadowCoord;
 #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
 inputData.shadowCoord=TransformWorldToShadowCoord(i.positionWS);
 #endif
 inputData.bakedGI=SampleSH(n);inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);inputData.shadowMask=half4(1,1,1,1);
 #ifdef _DBUFFER
 if(_SurfaceKind!=5) ApplyDecalToSurfaceData(i.positionCS,surface,inputData);
 #endif
 half3 color=UniversalFragmentPBR(inputData,surface).rgb;
 half3 bitangent=normalize(cross(normalize(i.normalWS),normalize(i.tangentWS.xyz)))*i.tangentWS.w;
 half3 strand=normalize(bitangent+(.3-.6*mask.b)*n);
 if(_SurfaceKind==3)mask.g*=.5+.5*SAMPLE_TEXTURE2D(_StrandMap,sampler_StrandMap,i.uv*float2(5,1)).r;
 Light main=GetMainLight(inputData.shadowCoord,i.positionWS,inputData.shadowMask);
 color+=GujianExtraLight(main,n,v,strand,base.rgb,mask,smoothness,thickness);
 #if defined(_ADDITIONAL_LIGHTS)
 uint pixelLightCount=GetAdditionalLightsCount();
 LIGHT_LOOP_BEGIN(pixelLightCount)
 Light additional=GetAdditionalLight(lightIndex,i.positionWS,inputData.shadowMask);
 color+=GujianExtraLight(additional,n,v,strand,base.rgb,mask,smoothness,thickness);
 LIGHT_LOOP_END
 #endif
 color=MixFog(color,i.fog);
 return half4(max(color,0),(_SurfaceKind==3 || _SurfaceKind==5)?base.a:1);
}
half4 GujianDepth(Varyings i):SV_Target {UNITY_SETUP_INSTANCE_ID(i);GujianBase(i.uv);return 0;}
half4 GujianDepthNormals(Varyings i,FRONT_FACE_TYPE facing:FRONT_FACE_SEMANTIC):SV_Target
{
 UNITY_SETUP_INSTANCE_ID(i);GujianBase(i.uv);half3 n=GujianNormal(i,IS_FRONT_VFACE(facing,1,-1));
 #if defined(_GBUFFER_NORMALS_OCT)
 float2 oct=PackNormalOctQuadEncode(n);return half4(PackFloat2To888(saturate(oct*.5+.5)),0);
 #else
 return half4(n,0);
 #endif
}
float3 _LightDirection;float3 _LightPosition;
Varyings GujianShadowVertex(Attributes v)
{
 Varyings o=GujianVertex(v);float3 direction=_LightDirection;
 #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
 direction=normalize(_LightPosition-o.positionWS);
 #endif
 o.positionCS=TransformWorldToHClip(ApplyShadowBias(o.positionWS,o.normalWS,direction));
 #if UNITY_REVERSED_Z
 o.positionCS.z=min(o.positionCS.z,UNITY_NEAR_CLIP_VALUE*o.positionCS.w);
 #else
 o.positionCS.z=max(o.positionCS.z,UNITY_NEAR_CLIP_VALUE*o.positionCS.w);
 #endif
 return o;
}
#endif
