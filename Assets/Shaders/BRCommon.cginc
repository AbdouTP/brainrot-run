// BRAINROT RUN - shared shader code (curved world, fog, toon lighting).
// Globals are set at runtime by ShaderGlobals.cs and in the editor by ShaderGlobalsEditor.cs.
#ifndef BR_COMMON_INCLUDED
#define BR_COMMON_INCLUDED

#include "UnityCG.cginc"

float4 _BR_LightDir;      // xyz: direction TOWARDS the light (normalized)
float4 _BR_LightColor;
float4 _BR_AmbientColor;
float4 _BR_FogColor;
float4 _BR_FogParams;     // x: fog start, y: 1 / (end - start)
float4 _BR_Curve;         // x: sideways bend, y: downward bend (per m^2)
float4 _BR_SkyTop;
float4 _BR_SkyHorizon;

// "Curved world": bends geometry depending on the distance in front of the camera.
inline float3 BR_CurveWorld(float3 worldPos, float factor)
{
    float dz = max(worldPos.z - _WorldSpaceCameraPos.z, 0.0);
    float d2 = dz * dz * factor;
    worldPos.x += _BR_Curve.x * d2;
    worldPos.y -= _BR_Curve.y * d2;
    return worldPos;
}

inline float BR_FogFactor(float3 worldPos)
{
    float dist = distance(worldPos, _WorldSpaceCameraPos.xyz);
    return saturate((dist - _BR_FogParams.x) * _BR_FogParams.y);
}

inline float3 BR_ApplyFog(float3 color, float fog)
{
    return lerp(color, _BR_FogColor.rgb, fog);
}

#endif
