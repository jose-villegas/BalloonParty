#ifndef LIGHT2D_BOUNCE_OVERLAY_INCLUDED
#define LIGHT2D_BOUNCE_OVERLAY_INCLUDED

// Lays the bounce light's buffer (alpha = shadow, rgb = bounced colour) over the frame, with a quad the size of the
// view drawn above the lit scene. Not a post effect: the blend multiplies the frame in place (2 * src * dst, so 0.5
// leaves it as it is) and reads nothing back, which a tile GPU would stall on. The light field's brightness at each
// pixel scales both the shadow and the bounce.
//
// Two hooks, defined before this include:
//   LIGHT2D_NEUTRAL_COLOR(worldPos, background)  the colour the bounce is measured against there: scenery that
//     looks like it gets no tint. Without it, the camera's background colour.
//   LIGHT2D_MAX_LIFT(magnitude)  the most the overlay may multiply the frame by, where that much light falls.
//     Without it, no limit but the target's own.

#include "UnityCG.cginc"
#include "SceneLightField.cginc"

sampler2D _LightTex;
fixed4 _ShadowTint;
float  _ShadowStrength;
float  _BounceStrength;
float  _MagnitudeRef;
fixed4 _AmbientColor;

struct appdata_t
{
    float4 vertex   : POSITION;
    float2 texcoord : TEXCOORD0;
};

struct v2f
{
    float4 vertex   : SV_POSITION;
    float2 texcoord : TEXCOORD0;
};

v2f BounceOverlayVert(appdata_t IN)
{
    v2f OUT;
    OUT.vertex = UnityObjectToClipPos(IN.vertex);
    OUT.texcoord = IN.texcoord;
    return OUT;
}

fixed4 BounceOverlayFrag(v2f IN) : SV_Target
{
    fixed4 gathered = tex2D(_LightTex, IN.texcoord);

    // Local light magnitude from the field at this fragment's world position
    // (overlay UV mapped through the field bounds). Field-off the helper returns
    // the flat global intensity everywhere. This is where the light's intensity
    // couples in per-fragment — the service no longer folds it into the strengths.
    float2 worldPos = _SceneLightFieldBoundsMin.xy + IN.texcoord * _SceneLightFieldBoundsSize.xy;
    float magnitude = SceneLightMagnitudeAt(worldPos);

    // Shadow scales by RELATIVE magnitude (local / reference): field-off this is
    // forced to 1 so the authored shadow strength is untouched — bit-identical —
    // while field-on a brighter patch deepens the shadow and a dim one lifts it.
    float relative = _SceneLightFieldOn < 0.5 ? 1.0 : (magnitude / _MagnitudeRef);
    float shadow = saturate(gathered.a * _ShadowStrength * relative);
    fixed3 shadowTint = lerp(fixed3(1, 1, 1), _ShadowTint.rgb, shadow);

    // Bounce is the scene color down-light measured against the ambient sky:
    // flat sky (bounce == ambient) contributes zero, a bright sprite pushes
    // positive (brightens neighbours in its hue), a dark/black sprite pushes
    // negative (absorbs — darkens neighbours). 0.5 * tint is blend-neutral.
    // Scaled by the ABSOLUTE local magnitude: field-off that equals the global intensity.
    #ifdef LIGHT2D_NEUTRAL_COLOR
        fixed3 ambient = LIGHT2D_NEUTRAL_COLOR(worldPos, _AmbientColor.rgb);
    #else
        fixed3 ambient = _AmbientColor.rgb;
    #endif
    fixed3 bounce = (gathered.rgb - ambient) * _BounceStrength * magnitude;
    fixed3 color = shadowTint * 0.5 + bounce;

    #ifdef LIGHT2D_MAX_LIFT
        color = min(color, 0.5 * LIGHT2D_MAX_LIFT(magnitude));
    #endif

    return fixed4(color, 1.0);
}

#endif
