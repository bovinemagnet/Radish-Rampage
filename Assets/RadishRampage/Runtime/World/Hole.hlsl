// The hole that lets Radish be seen through whatever is in front of her. See FollowCamera.SeeThroughTo.
#ifndef RADISH_HOLE
#define RADISH_HOLE

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"

// Where Radish's feet are, and how wide the hole is across her, in metres. No width, no hole.
float4 _Radish;

// 0 where a thing is solid, and 1 where it has gone.
// Around: how far from its middle a thing reaches that she can stand inside of. The hole goes right through such a thing.
half Gone(float3 place, float3 centre, float around)
{
    const float middle = 0.7;
    float3 eye = GetCameraPositionWS();
    float3 feet = _Radish.xyz - eye, from = place - eye;
    float far = max(length(feet.xz), 0.01);
    float along = dot(from.xz, feet.xz) / far;
    // Where a line from the camera through this place goes by her, on an upright plane that she
    // stands in. That keeps the hole the same size on the screen, however near the camera the wall is.
    float3 past = from * (far / max(along, 0.01)) - feet;
    half near = saturate((_Radish.w - distance(past, float3(0, middle, 0))) * 1.5);
    // The ground she stands on stays, from just in front of her, and so does everything that stands behind her.
    const float front = 0.45;
    half above = saturate((from.y * (far - front) / max(along, 0.01) - feet.y) * 5.0);
    bool isRound = around > 0 && dot(centre.xz - eye.xz, feet.xz) / far < far + around;
    return isRound || along < far - 0.2 ? near * above : 0;
}

// Made of fine dots, because a thing that was really see-through would have to be drawn after everything else.
// Everywhere: how much of the thing has gone outside the hole too.
void CutHole(float2 pixel, float3 place, float3 centre = 0, float around = 0, half everywhere = 0)
{
#ifdef _SEE_THROUGH
    clip(InterleavedGradientNoise(pixel, 0) - max(everywhere, Gone(place, centre, around)));
#endif
}

#endif
