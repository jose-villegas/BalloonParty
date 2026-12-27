#ifndef BALLOONPARTY_SPECK_INCLUDED
#define BALLOONPARTY_SPECK_INCLUDED

// Matches SpeckField.Speck. Keep vectors naturally aligned on mobile; a float3 can take four slots.
struct Speck
{
    float2 position;
    float2 velocity;
    float2 effectiveVel;
    float seed;
    float age;
    float lifetime;
    float heat;
    float paletteIndex;
    float prevPaletteIndex;
    float colorBlend;
    float rewardR;
    float2 rewardGB;
};

float RewardStrength(float3 tint)
{
    return max(tint.r, max(tint.g, tint.b));
}

#endif
