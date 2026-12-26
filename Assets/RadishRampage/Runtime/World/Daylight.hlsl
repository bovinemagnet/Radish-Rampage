// How the ground and the plants are lit: like Unity's Simple Lit without the shine, and shaded by the land itself from
// one small picture of the whole garden. See LandShade.cs.
#ifndef RADISH_DAYLIGHT
#define RADISH_DAYLIGHT

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

// Red: in the sun. Green: how open to the sky. Blue: how worn. Alpha: light and dark patches.
TEXTURE2D(_LandShade); SAMPLER(sampler_LandShade);
// How much of that picture one metre is.
float4 _LandShadePlace;

half4 LandAt(float2 place)
{
    return SAMPLE_TEXTURE2D_LOD(_LandShade, sampler_LandShade, place * _LandShadePlace.x + 0.5, 0);
}

/// Broad light and dark, which breaks up the lawn's picture where it repeats.
half3 Patchy(half tone)
{
    return lerp(half3(0.90, 0.95, 0.94), half3(1.07, 1.03, 0.96), tone);
}

/// How much of the sun gets here, with the shadows of whatever moves.
half SunAt(float3 world)
{
    return MainLightShadow(TransformWorldToShadowCoord(world), world, half4(1, 1, 1, 1), _MainLightOcclusionProbes, true, false);
}

/// Dim places are not grey, but full of the colour of the shade.
half3 Lit(half3 colour, half facing, half sunny, half3 sky, half open, half3 deep)
{
    return colour * (_MainLightColor.rgb * (saturate(facing) * sunny) + sky * lerp(deep, half3(1, 1, 1), open));
}

#endif
