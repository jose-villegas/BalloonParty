#ifndef BALLOONPARTY_BAKED_SURFACE_INCLUDED
#define BALLOONPARTY_BAKED_SURFACE_INCLUDED

// Tools/art bakes the visible hemisphere, x right and y up in the unrotated sprite.
float3 BakedNormal(float2 encoded)
{
    float2 xy = encoded * 2.0 - 1.0;
    return float3(xy, sqrt(saturate(1.0 - dot(xy, xy))));
}

// A tone boundary is never narrower than a screen pixel, even in a close-up.
float CelStep(float x, float edge, float softness)
{
    float width = max(softness, fwidth(x));
    return smoothstep(edge - width, edge + width, x);
}

float CelTone(float facing, float litEdge, float shadowEdge, float midTone, float shadowTone, float softness)
{
    return lerp(shadowTone, lerp(midTone, 1.0, CelStep(facing, litEdge, softness)),
        CelStep(facing, shadowEdge, softness));
}

#endif
