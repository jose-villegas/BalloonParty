Shader "BalloonParty/Display/ScreenSpaceLightOverlay"
{
    // The bounce light laid over the frame (see the package's BounceOverlay.cginc), with the game's two rules: on a ground
    // level the backdrop the bounce is measured against is the meadow, and a balloon is never lifted into the bloom.
    Properties
    {
        [NoScaleOffset] _LightTex ("Light Buffer", 2D) = "gray" {}
        _ShadowTint     ("Shadow Tint",     Color)       = (0.55, 0.6, 0.75, 1)
        _ShadowStrength ("Shadow Strength", Range(0, 1)) = 0.35
        _BounceStrength ("Bounce Strength", Range(0, 2)) = 0.25
        // What the bounce is measured against, set from the camera's background: open background gets no tint.
        _AmbientColor   ("Ambient Color",   Color)       = (0.6, 0.8, 0.95, 1)
        // The most the overlay may brighten the brightest balloon (per channel). The blend can't see the frame,
        // so the cap is on the multiplier, divided by how bright the light lets a balloon get at that spot: at
        // noon a white balloon stays under the bloom start (1.02) and only emitters glow, while the dark night
        // leaves the bounce room to colour its neighbours (PLAN-HDR). Per channel: shadows and darkening are
        // untouched, but at noon a bright channel's tint goes with its brightening (scaling all three down
        // instead would darken the others and tint the frame). Up to 1.5 keeps the output under lowp's 2.
        _MaxLift        ("Max Lift",        Range(1, 1.5)) = 1.02
        // The balloon body's night re-grade, the brightest surface under the overlay, so the cap above is
        // measured against it. Copied by hand from DiffuseSprite, ShineRotation, ShineRotationTough and
        // ToughBalloonMaterial (the overlay's material is built from these defaults): retune them together.
        _AmbientHue     ("Balloon Ambient Hue",     Range(0, 1)) = 0.25
        _AmbientDimming ("Balloon Ambient Dimming", Range(0, 1)) = 0.4
    }

    SubShader
    {
        Tags
        {
            "Queue"           = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType"      = "Transparent"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend DstColor SrcColor

        Pass
        {
            CGPROGRAM
            #pragma vertex BounceOverlayVert
            #pragma fragment BounceOverlayFrag
            #include "../Include/SceneLight.cginc"
            #include "../Include/Ground.cginc"

            half  _MaxLift;
            float _AmbientHue;
            float _AmbientDimming;

            // On a ground level the capture sees the meadow instead of the sky, so the bounce is measured against the
            // meadow's own lit colour: open grass nets to neutral and a balloon bleeds onto the grass by how it
            // differs from the grass, as one does onto open sky.
            fixed3 NeutralColor(float2 worldPos, fixed3 sky)
            {
                return lerp(sky, _GroundBounceReference.rgb * SceneLightTint(), GroundCoverageAt(worldPos));
            }

            // The brightest a balloon is lit here: the key light re-graded as the balloons are, plus the local boost at
            // full strength (a light's channels don't pass 1). Balloons cap at white, so 1 at most.
            float MaxLift(float magnitude)
            {
                float3 balloonLight = SceneLightTint() + SceneLightAmbientRegrade(_AmbientHue, _AmbientDimming);
                float local = magnitude - SceneLightAmbientMagnitude();
                float brightest = min(1.0, max(balloonLight.r, max(balloonLight.g, balloonLight.b)) + local);
                return _MaxLift / max(brightest, 0.5);
            }

            #define BL2D_NEUTRAL_COLOR(worldPos, background) NeutralColor(worldPos, background)
            #define BL2D_MAX_LIFT(magnitude) MaxLift(magnitude)
            #include "Packages/com.baiyuandian.bouncelight2d/ShaderLibrary/BounceOverlay.cginc"
            ENDCG
        }
    }
}
