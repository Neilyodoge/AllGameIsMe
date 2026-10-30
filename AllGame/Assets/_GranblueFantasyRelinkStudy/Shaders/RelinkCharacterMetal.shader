Shader "GranblueStudy/SourceCharacterMetal" {
Properties {
 _BaseMap("原版颜色",2D)="white"{} _BumpMap("原版法线",2D)="bump"{}
 _MaskMap("原版粗糙度／金属／AO／阴影线",2D)="white"{} _Mask2("原版颜色变体遮罩",2D)="black"{}
 _SpecularLut("原版高光颜色表",2D)="white"{} _EmissionMap("原版自发光",2D)="black"{}
 _HatchingColor("原版阴影线颜色",Color)=(0,0,0,1)
 _Variation0("原版颜色变体／粗糙度",Vector)=(1,1,1,1) _Variation1("原版颜色变体 2",Vector)=(1,1,1,1)
 _SourceFlags("变体／阴影线／高光颜色／平面法线",Vector)=(0,0,0,0)
 _RimEmission("轮廓光开关／强度／自发光开关／强度",Vector)=(0,1,0,1)
 _Cull("原版剔除",Float)=2 _Cutoff("原版裁切",Float)=0
}
SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);
 TEXTURE2D(_MaskMap);SAMPLER(sampler_MaskMap);TEXTURE2D(_Mask2);SAMPLER(sampler_Mask2);
 TEXTURE2D(_SpecularLut);SAMPLER(sampler_SpecularLut);TEXTURE2D(_EmissionMap);SAMPLER(sampler_EmissionMap);
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST,_HatchingColor,_Variation0,_Variation1,_SourceFlags,_RimEmission;
 float _Cull,_Cutoff;
 CBUFFER_END
 struct A{float4 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 t:TEXCOORD2;float2 uv:TEXCOORD3;float fog:TEXCOORD4;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a){V o=(V)0;UNITY_SETUP_INSTANCE_ID(a);UNITY_TRANSFER_INSTANCE_ID(a,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);VertexPositionInputs p=GetVertexPositionInputs(a.p.xyz);VertexNormalInputs n=GetVertexNormalInputs(a.n,a.t);o.p=p.positionCS;o.w=p.positionWS;o.n=n.normalWS;o.t=float4(n.tangentWS,a.t.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(a.uv,_BaseMap);o.fog=ComputeFogFactor(o.p.z);return o;}
 half3 Normal(V i){half3 nt=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv));half3 n=normalize(i.n),t=normalize(i.t.xyz);n=normalize(t*nt.x+cross(n,t)*i.t.w*nt.y+n*nt.z);if(_SourceFlags.w>.5)n=normalize(float3(n.x,.2,n.z));return n;}
 half4 depth(V i):SV_Target {UNITY_SETUP_INSTANCE_ID(i);if(_Cutoff>0)clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a-_Cutoff);return 0;}
 ENDHLSL
 Pass {
  Name "ForwardLit" Tags {"LightMode"="UniversalForward"} Cull [_Cull]
  HLSLPROGRAM
  #pragma target 4.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
  #pragma multi_compile_fragment _ _SHADOWS_SOFT
  #pragma multi_compile_fog
  #pragma multi_compile_instancing
  #include "RelinkLocalIbl.hlsl"
  half4 frag(V i):SV_Target {
   UNITY_SETUP_INSTANCE_ID(i);half4 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);if(_Cutoff>0)clip(base.a-_Cutoff);
   half4 mask=SAMPLE_TEXTURE2D(_MaskMap,sampler_MaskMap,i.uv);
   half3 albedo=base.rgb;float roughness=max(.04,mask.r),metal=saturate(mask.g),ao=mask.b;
   if(_SourceFlags.x>.5){
    float2 v=SAMPLE_TEXTURE2D(_Mask2,sampler_Mask2,i.uv).rg;
    albedo*=lerp(1,saturate(v.x*_Variation0.rgb+v.y*_Variation1.rgb),saturate(v.x+v.y));
    float count=(v.x>0?1:0)+(v.y>0?1:0);
    if(count>0)roughness*=((v.x>0?_Variation0.w:0)+(v.y>0?_Variation1.w:0))/count;
   }
   half3 n=Normal(i),view=GetWorldSpaceNormalizeViewDir(i.w);Light light=GetMainLight(TransformWorldToShadowCoord(i.w));
   float nl=saturate(dot(n,light.direction)),shadow=light.shadowAttenuation;
   half3 h=SafeNormalize(view+light.direction);float nh=saturate(dot(n,h)),lh=saturate(dot(light.direction,h));
   // ps_charactermetallookdev: source direct diffuse and roughness specular terms.
   float r4=Pow4(roughness),denom=nh*nh*(r4-1)+1;
   float specular=r4/max(.00001,12.566371*(roughness+.5)*lh*lh*denom*denom);
   half3 specColor=albedo*metal*light.color*specular*nl*shadow;
   if(_SourceFlags.z>.5)specColor*=SAMPLE_TEXTURE2D(_SpecularLut,sampler_SpecularLut,float2(min(acos(clamp(nh,-1,1)),1),0)).rgb;
   half3 diffuse=albedo*(1-metal)*light.color*(nl*shadow*.318310)*ao;
   // Fallback for scenes without the Folca local-IBL component.
   half3 ambient=albedo*(1-metal)*SampleSH(n)*ao*.6;
   half3 reflection=GlossyEnvironmentReflection(reflect(-view,n),i.w,roughness,ao)*albedo*metal*.6;
   half3 localDiffuse,localSpecular;
   if(RelinkEvaluateIbl(i.w,n,reflect(-view,n),roughness,localDiffuse,localSpecular)){
    ambient=albedo*(1-metal)*localDiffuse*ao*.6;
    half2 brdf=SAMPLE_TEXTURE2D_LOD(_RelinkBrdf,sampler_RelinkBrdf,float2(saturate(dot(n,view)),1-saturate(roughness)),0).rg;
    reflection=localSpecular*(albedo*metal*brdf.x+brdf.y)*ao*.6;
   }
   float rim=pow(saturate(1-dot(n,view)),12)*nl*shadow*ao;
   if(_RimEmission.x>.5)diffuse+=light.color*rim*_RimEmission.y;
   half3 color=diffuse+ambient+specColor+reflection;
   if(_RimEmission.z>.5)color+=(pow(max(.0001,1+SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,i.uv).rgb),_RimEmission.w)-1)*.04;
   if(_SourceFlags.y>.5){float hatching=lerp(min(min(ao,shadow),.4),1,mask.a);color*=lerp(_HatchingColor.rgb,1,hatching);}
   return half4(MixFog(color,i.fog),1);
  }
  ENDHLSL
 }
 Pass {
  Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} Cull [_Cull] ZWrite On ZTest LEqual ColorMask 0
  HLSLPROGRAM
  #pragma target 3.5
  #pragma vertex shadowVert
  #pragma fragment depth
  #pragma multi_compile_instancing
  #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
  float3 _LightDirection,_LightPosition;
  V shadowVert(A a){V o=vert(a);
   #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 direction=normalize(_LightPosition-o.w);
   #else
    float3 direction=_LightDirection;
   #endif
   o.p=TransformWorldToHClip(ApplyShadowBias(o.w,normalize(o.n),direction));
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
  #pragma fragment depth
  #pragma multi_compile_instancing
  ENDHLSL
 }
 Pass {
  Name "DepthNormals" Tags {"LightMode"="DepthNormals"} Cull [_Cull] ZWrite On
  HLSLPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment normals
  #pragma multi_compile_instancing
  #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
  half4 normals(V i):SV_Target {depth(i);half3 n=Normal(i);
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
