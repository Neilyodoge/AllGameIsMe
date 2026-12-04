#ifndef DUCKOV_ORIGINAL_LIGHTS_INCLUDED
#define DUCKOV_ORIGINAL_LIGHTS_INCLUDED
int _DuckovLightCount;
float4x4 _DuckovLightMatrices[64];
float4 _DuckovLightPositions[64];
float4 _DuckovLightColors[64];
float4 _DuckovLightParameters[64];
float4 _DuckovLightEnvironment;

half3 DuckovOriginalLightContribution(float3 positionWS, half3 normalWS, half3 albedo, half reflectivity)
{
    half3 result=0;
    [loop] for(int n=0;n<_DuckovLightCount;n++)
    {
        float3 local=mul(_DuckovLightMatrices[n],float4(positionWS,1)).xyz;
        float radius=length(local)*1.098901;
        if(radius>=1)continue;
        float4 p=_DuckovLightParameters[n];
        float attenuation=pow(saturate(1-radius),p.y);
        float3 delta=_DuckovLightPositions[n].xyz-positionWS;
        float3 lightDirection=delta*rsqrt(max(dot(delta,delta),1e-8));
        float angular=saturate(dot(lightDirection,normalWS)*p.x+1-p.x);
        float3 tint=lerp(1,_DuckovLightEnvironment.rgb,p.z);
        // Original samples GBuffer0.rgb, GBuffer1.r and GBuffer2.xyz.
        result+=albedo*(1-.9*reflectivity)*attenuation*angular*_DuckovLightColors[n].rgb*tint;
    }
    return result;
}
#endif
