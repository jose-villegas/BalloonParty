#ifndef BALLOONPARTY_RING_LIGHT_INCLUDED
#define BALLOONPARTY_RING_LIGHT_INCLUDED
#include "MathConst.cginc"

float4 _DiscoTrail;

// The front and its wake use the same path. Normalising by the half-width also works in field UVs.
float DiscoPhase(float radius, float width, float count)
{
    return count * _DiscoTrail.x * radius / (width + _DiscoTrail.y * radius);
}

float TrailFade(float d, float radius, float width)
{
    float behind = radius - d;
    float trail = width * _DiscoTrail.z;
    return trail > 0 && behind >= 0 ? saturate(1 - behind / max(trail, 1e-6)) : 0;
}

// Signed angle to the nearest light, wrapped at a half-period to avoid a seam at ±pi.
float BeadAngle(float angle, float count, float phase)
{
    return (frac(angle * (count / BP_TAU) - phase + .5) - .5) * (BP_TAU / count);
}

float BeadDistance(float distanceFromCenter, float radius, float angle)
{
    float chord = 2 * sin(angle * .5);
    float dr = distanceFromCenter - radius;
    return sqrt(dr * dr + distanceFromCenter * radius * chord * chord);
}

// The field lights opaque surfaces; this is the emission in the gaps. Both use the same world radius.
float RingEmission(float distanceFromCenter, float4 ring)
{
    float d = abs(distanceFromCenter - ring.x);
    float core = 1 - smoothstep(0, max(.0001, ring.z), d);
    float glow = saturate(1 - d / max(.0001, ring.y));
    return ring.w * (.83 * core + .22 * pow(glow, 4));
}

#endif
