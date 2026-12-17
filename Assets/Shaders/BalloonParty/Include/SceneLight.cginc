#ifndef BALLOONPARTY_SCENE_LIGHT_INCLUDED
#define BALLOONPARTY_SCENE_LIGHT_INCLUDED

// The game's door to the scene light (see @ref plan_lighting): the light field's own functions, and what only this
// game's surfaces need on top of them.
#include "Packages/com.baiyuandian.bouncelight2d/ShaderLibrary/LightField.cginc"

// The game's shaders know the package's uniforms and functions by these names. Macros reach neither a Properties block
// nor C#: there, as in the Frame Debugger, the uniforms are _BL2D_*.
#define _SceneLightDir                 _BL2D_MainDirection
#define _SceneLightColor               _BL2D_MainColor
#define _SceneLightFieldOn             _BL2D_FieldOn
#define _SceneCaptureTex               _BL2D_SceneTex
#define SceneLightDirection            BL2D_MainDirection
#define SceneLightTint                 BL2D_MainTint
#define ShadowLightFade                BL2D_ShadowFade
#define SceneLightAmbientMagnitude     BL2D_MainMagnitude
#define SceneLightFieldUV              BL2D_FieldUV
#define SceneLightFieldSample          BL2D_FieldSample
#define SceneLightFieldSampleLOD       BL2D_FieldSampleLOD
#define SceneLightDirectionAt          BL2D_DirectionAt
#define SceneLightDirectionAtLOD       BL2D_DirectionAtLOD
#define SceneLightFlowAtLOD            BL2D_FlowAtLOD
#define SceneLightLocalFlowAtLOD       BL2D_LocalFlowAtLOD
#define SceneLightMagnitudeAt          BL2D_MagnitudeAt
#define SceneLightTintAt               BL2D_TintAt
#define SceneLightTintAtLOD            BL2D_TintAtLOD
#define SceneLightLocalAt              BL2D_LocalTintAt
#define SceneLightLocalAtLOD           BL2D_LocalTintAtLOD
#define ShadowLightFadeAt              BL2D_ShadowFadeAt
#define ShadowLightFadeAtLOD           BL2D_ShadowFadeAtLOD
#define SceneLightTintMaskedAtLOD      BL2D_TintMaskedAtLOD
#define SceneLightDirectionMaskedAtLOD BL2D_DirectionMaskedAtLOD
#define SceneLightPaletteColorAt       BL2D_LocalColorAt
#define SceneLightPaletteColorAtLOD    BL2D_LocalColorAtLOD

// What to add to a tint so its time-of-day part is re-graded for a gameplay surface: `hue` keeps that
// much of the light's colour (0 = only its brightness), `dimming` that much of its darkening (0 = none,
// as if a key light stayed on it). Whatever a local light adds to the tint stays. (1, 1) adds nothing.
float3 SceneLightAmbientRegrade(float hue, float dimming)
{
    float3 ambient = SceneLightTint();
    float3 graded = lerp(dot(ambient, float3(0.2126, 0.7152, 0.0722)).xxx, ambient, hue);
    graded = lerp(float3(1.0, 1.0, 1.0), graded, dimming);
    return graded - ambient;
}

// The grey a colour fades to keeps its OKLab lightness. A luma grey would not: it turns saturated red and
// purple muddy and green pale, since they look lighter than their luma.
float3 SameLightnessGrey(float3 encoded)
{
    float3 lin = pow(max(encoded, 0.0), 2.2);
    float3 lms = float3(
        dot(lin, float3(0.4122214708, 0.5363325363, 0.0514459929)),
        dot(lin, float3(0.2119034982, 0.6806995451, 0.1073969566)),
        dot(lin, float3(0.0883024619, 0.2817188376, 0.6299787005)));
    float okL = dot(pow(lms, 1.0 / 3.0), float3(0.2104542553, 0.7936177850, -0.0040720468));
    return pow(okL * okL * okL, 1.0 / 2.2).xxx;
}

// A surface colour losing `amount` of its colour as the time-of-day light darkens: none at noon, where the
// ambient's brightness is 1. Cheap enough per vertex, where a sprite's colour lives in its vertex colour.
float3 SceneLightDesaturate(float3 rgb, float amount)
{
    float dark = 1.0 - saturate(dot(SceneLightTint(), float3(0.2126, 0.7152, 0.0722)));
    return lerp(rgb, SameLightnessGrey(rgb), amount * dark);
}

// A lit colour scaled down, hue kept, until no channel passes 1. Bloom starts just above 1, so a surface run
// through this never blooms however hot the light near it gets: the gameplay balloons, which must stay
// readable colours while only the effects glow (PLAN-HDR).
half3 SceneLightCapToWhite(half3 rgb)
{
    half peak = max(rgb.r, max(rgb.g, rgb.b));
    return rgb * min(1.0, 1.0 / max(peak, 0.001));
}

// A highlight's opacity from the light on it: the tint's magnitude over `fullAt` (the level that counts as full
// daylight), shaped below full by `falloff` (1 = linear, >1 drops off fast toward dusk). The balloons' shines share
// it so they dim together at night.
float SceneLightAlphaRamp(float3 tint, float fullAt, float falloff)
{
    return pow(saturate(length(tint) / fullAt), falloff);
}

#endif // BALLOONPARTY_SCENE_LIGHT_INCLUDED
