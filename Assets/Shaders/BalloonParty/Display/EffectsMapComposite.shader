Shader "BalloonParty/Display/EffectsMapComposite"
{
    // Lays an effects map back over the frame (EffectsMapCompositor, PLAN-EffectsLayerClearing), seen through a
    // dome of thick glass over each ball where the clearing mask is open. The map holds the effects
    // premultiplied, its alpha their coverage, so with the mask empty this is the same blend the effects would
    // have made drawing straight into the frame.
    //
    // A stamp's profile, 1 - (d/r)^2, is a dome's height, so the mask's slope is the glass's surface: the effects
    // refract toward the dome's middle (magnified, so they spread away from the ball and pile up under the rim),
    // split a little by colour at the steep rim, and fade under the glass by the clearing strength. A glint on
    // the dome is added light, so it shows over the board too. Its highlight is the scene's light on the
    // glass (SceneLight.cginc): it sits on the side of the dome the light comes from, and takes the light's
    // colour and strength, so it dims and tints with the time of day. The glass also reflects a little
    // sky at grazing angles so its edge is still visible at night.
    Properties
    {
        [NoScaleOffset] _EffectsMapTex ("Effects Map", 2D) = "black" {}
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
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../Include/SceneLight.cginc"

            // The mask is a paraboloid, with slope measured in radii. A shallow cap keeps
            // the sides facing the viewer and puts the reflection out toward the rim.
            #define DOME_HEIGHT_OVER_RADIUS 0.45
            // A low light, about 24 degrees above the board.
            #define GLINT_LIGHT_PLANAR 0.916515
            #define GLINT_LIGHT_TOWARD_VIEWER 0.4

            sampler2D _EffectsMapTex;

            // Globals, from EffectsClearingMaskView: the mask (red how cleared, green the dome's radius in view
            // heights); (edge low, edge high, strength, view aspect); and (refraction as a fraction of the radius,
            // one mask texel in view heights, dispersion, highlight).
            sampler2D_half _EffectsClearMask;
            float4 _EffectsClearParams;
            float4 _EffectsClearLens;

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

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                return OUT;
            }

            float2 Mask(float2 uv)
            {
                return tex2Dlod(_EffectsClearMask, float4(uv, 0, 0)).rg;
            }

            // Half, not fixed: the main camera's map holds HDR effects, and fixed is low precision on some
            // mobile GPUs, clamped near 2.
            half4 Effects(float2 uv)
            {
                return tex2Dlod(_EffectsMapTex, float4(uv, 0, 0));
            }

            half4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                float2 centre = Mask(uv);
                float mask = centre.x;

                // Most of the screen, most of the time: no glass, the plain map.
                if (mask <= 0.0)
                {
                    return Effects(uv);
                }

                float aspect = _EffectsClearParams.w;

                // The dome's slope, in heights per radius: 1 at the rim of a fresh stamp, 0 on top. Taken a few
                // mask texels apart, so the mask's steps don't show as ripples, but within the dome. Its radius is
                // the widest the taps see: at the rim the filter blends it with the empty mask outside.
                float step = max(centre.y * 0.12, 1.5 * _EffectsClearLens.y);
                float2 offset = float2(step / aspect, step);
                float2 right = Mask(uv + float2(offset.x, 0));
                float2 left = Mask(uv - float2(offset.x, 0));
                float2 up = Mask(uv + float2(0, offset.y));
                float2 down = Mask(uv - float2(0, offset.y));
                float radius = max(max(centre.y, max(right.y, left.y)), max(up.y, down.y));
                float2 slope = float2(right.x - left.x, up.x - down.x) * (radius / (4.0 * step));

                // Toward the top of the dome, so what lies under it reads magnified and pushed out from the ball;
                // by a share of its radius, so a small dome and a big one are the same glass. Eased in over the
                // glass's outer edge, so what the rim bends meets what lies outside it without a tear.
                float2 bend = slope * (_EffectsClearLens.x * radius) * smoothstep(0.0, 0.12, mask);
                bend.x /= aspect;
                float spread = _EffectsClearLens.z;
                half4 red = Effects(uv + bend * (1.0 + spread));
                half4 green = Effects(uv + bend);
                half4 blue = Effects(uv + bend * (1.0 - spread));
                half4 effects = half4(red.r, green.g, blue.b, (red.a + green.a + blue.a) / 3.0);

                half fade = 1.0 - _EffectsClearParams.z
                    * smoothstep(_EffectsClearParams.x, _EffectsClearParams.y, mask);

                // The dome's normal leans out from the ball where it slopes; the glint is its mirror highlight
                // plus a thin bright rim where the glass is steepest. The highlight's light is the scene's: from
                // its direction on the screen, leaning toward the viewer.
                float glass = smoothstep(0.0, 0.04, mask);
                float3 normal = normalize(float3(-slope * (2.0 * DOME_HEIGHT_OVER_RADIUS), 1.0));
                float2 direction = SceneLightDirection();
                float3 light = float3(direction * GLINT_LIGHT_PLANAR, GLINT_LIGHT_TOWARD_VIEWER);
                // A short glint tangent to the dome. Keep it especially narrow along the
                // light direction so the reflection stays clear of the pencil point.
                float3 reflected = reflect(float3(0, 0, -1), normal);
                float3 delta = reflected - light;
                float radial = dot(delta.xy, direction);
                float mirror = exp2(-128.0 * dot(delta, delta) - 2048.0 * (radial * radial + delta.z * delta.z));
                // Where a slope tap leaves the mask the normal turns back, which would
                // produce a second reflection at the edge of the glass.
                float inside = min(min(right.x, left.x), min(up.x, down.x));
                mirror *= smoothstep(0.0, 0.1, inside);
                // This shallow lens never reaches a grazing angle. Fit Schlick's falloff to
                // the cap's range of view angles, leaving the centre clear over the shot.
                const float edgeCos = rsqrt(1.0 + 4.0 * DOME_HEIGHT_OVER_RADIUS * DOME_HEIGHT_OVER_RADIUS);
                float grazing = saturate((1.0 - normal.z) / (1.0 - edgeCos));
                float fresnel = pow(grazing, 5.0);
                float sunward = saturate(dot(reflected.xy, direction));
                half3 sun = SceneLightTint();
                half3 sky = half3(0.10, 0.13, 0.16) + sun * (0.25 * sunward);
                half3 glint = (mirror * sun + fresnel * sky) * (_EffectsClearLens.w * glass);

                half4 result = effects * fade;
                result.rgb += glint;
                return result;
            }
            ENDCG
        }
    }
}
