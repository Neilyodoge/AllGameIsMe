#ifndef RELINK_LOCAL_IBL_INCLUDED
#define RELINK_LOCAL_IBL_INCLUDED
struct RelinkIblProbe {float4 inverseX,inverseY,inverseZ,centerAndSlice,diffuseAndBlend,specularAndRoughness;};
StructuredBuffer<RelinkIblProbe> _RelinkIblProbes;
TEXTURECUBE_ARRAY(_RelinkIrradiance);SAMPLER(sampler_RelinkIrradiance);
TEXTURECUBE_ARRAY(_RelinkSpecular);SAMPLER(sampler_RelinkSpecular);
TEXTURE2D(_RelinkBrdf);SAMPLER(sampler_RelinkBrdf);
int _RelinkIblCount;float _RelinkIblScale,_RelinkIblMips;
half3 RelinkEnvironmentBrdf(half3 albedo,half metal,float roughness,float nv,half3 diffuse,half3 specular){
 half2 brdf=SAMPLE_TEXTURE2D_LOD(_RelinkBrdf,sampler_RelinkBrdf,float2(saturate(nv),1-saturate(roughness)),0).rg;
 return diffuse*albedo*(1-metal)+specular*(albedo*metal*brdf.x+brdf.y);
}
float3 RelinkBoxProject(float3 world,float3 direction,float3 local,RelinkIblProbe p){
 float3 ray=float3(dot(p.inverseX.xyz,direction),dot(p.inverseY.xyz,direction),dot(p.inverseZ.xyz,direction));
 float3 safeRay=(step(0,ray)*2-1)*max(abs(ray),1e-6);
 float3 distances=max((1-local)/safeRay,(-1-local)/safeRay);
 float t=min(abs(distances.x),min(abs(distances.y),abs(distances.z)));
 return (world+direction*t-p.centerAndSlice.xyz)*float3(1,1,-1);
}
bool RelinkEvaluateIbl(float3 world,float3 normal,float3 reflected,float roughness,out half3 diffuse,out half3 specular){
 diffuse=0;specular=0;if(_RelinkIblCount==0)return false;
 float3 sourceWorld=world*float3(-1,1,1),sourceNormal=normal*float3(-1,1,1),sourceReflect=reflected*float3(-1,1,1);
 float remaining=1;
 [loop]for(int index=0;index<_RelinkIblCount&&remaining>.01;index++){
  RelinkIblProbe p=_RelinkIblProbes[index];
  float4 position4=float4(sourceWorld,1);
  float3 local=float3(dot(p.inverseX,position4),dot(p.inverseY,position4),dot(p.inverseZ,position4));
  // localiblcs.cso: full influence inside 0.48, smooth fade over 0.25.
  float edge=max(0,max(abs(local.x),max(abs(local.y),abs(local.z)))-.48);
  float t=saturate(edge/.25),weight=(1-t*t*(3-2*t))*p.diffuseAndBlend.w;
  if(weight<.001)continue;
  float3 dn=RelinkBoxProject(sourceWorld,sourceNormal,local,p);
  float3 rn=RelinkBoxProject(sourceWorld,sourceReflect,local,p);
  float w=remaining*weight;
  diffuse+=SAMPLE_TEXTURECUBE_ARRAY_LOD(_RelinkIrradiance,sampler_RelinkIrradiance,dn,p.centerAndSlice.w,0).rgb*p.diffuseAndBlend.rgb*w;
  specular+=SAMPLE_TEXTURECUBE_ARRAY_LOD(_RelinkSpecular,sampler_RelinkSpecular,rn,p.centerAndSlice.w,min(_RelinkIblMips,roughness*(_RelinkIblMips+1)+p.specularAndRoughness.w)).rgb*p.specularAndRoughness.rgb*w;
  remaining*=1-weight;
 }
 diffuse*=_RelinkIblScale;specular*=_RelinkIblScale;return true;
}
#endif
