// Keep URP's imported surface data and its non-Folca fallback; share the source lighting units.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "RelinkLocalIbl.hlsl"
half4 RelinkLitFragmentPBR(InputData input,SurfaceData surface){
 half3 diffuse=0,specular=0;float roughness=max(.04,1-surface.smoothness);
 half4 fallback=UniversalFragmentPBR(input,surface);
 if(_RelinkIblCount==0)return fallback;
 RelinkEvaluateIbl(input.positionWS,input.normalWS,reflect(-input.viewDirectionWS,input.normalWS),roughness,diffuse,specular);
 Light sun=GetMainLight(input.shadowCoord);half3 n=input.normalWS;
 float nl=saturate(dot(n,sun.direction));half3 h=SafeNormalize(input.viewDirectionWS+sun.direction);
 float nh=saturate(dot(n,h)),lh=saturate(dot(sun.direction,h)),r4=Pow4(roughness),d=nh*nh*(r4-1)+1;
 float highlight=r4/max(.00001,12.566371*(roughness+.5)*lh*lh*d*d);
 half3 direct=surface.albedo*sun.color*nl*sun.shadowAttenuation*((1-surface.metallic)*.318310+surface.metallic*highlight);
 AmbientOcclusionFactor screenAo=GetScreenSpaceAmbientOcclusion(input.normalizedScreenSpaceUV);
 half3 indirect=RelinkEnvironmentBrdf(surface.albedo,surface.metallic,roughness,dot(n,input.viewDirectionWS),diffuse,specular)*.6;
 return half4(direct*screenAo.directAmbientOcclusion+indirect*min(surface.occlusion,screenAo.indirectAmbientOcclusion)+surface.emission,surface.alpha);
}
#define UniversalFragmentPBR RelinkLitFragmentPBR
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
#undef UniversalFragmentPBR
