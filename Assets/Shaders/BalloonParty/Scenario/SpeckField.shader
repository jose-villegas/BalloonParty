Shader "BalloonParty/Scenario/SpeckField"
{
    // Renders the GPU speck buffer as camera-facing quads (one per speck), expanded in the vertex shader
    // from SV_VertexID — no per-frame CPU. SpeckField.cs draws it through a MeshRenderer holding a dummy
    // count*6-vertex mesh (so the field sorts with sprites); each vert is repositioned here from _Specks.
    Properties
    {
        _MainTex   ("Speck Sprite", 2D)              = "white" {}
        _Color     ("Tint",         Color)           = (1, 1, 1, 0.5)
        // The untagged-disturbance flush; alpha = disturbed opacity. Palette-tagged specks use their
        // palette color (and its alpha) instead.
        _DisturbColor ("Disturbed Tint", Color)       = (1, 0.65, 0.25, 1)
        _SpeckSize ("Speck Size",   Float)           = 0.03
        _MinScale  ("Min Scale",    Float)           = 0.5
        _MaxScale  ("Max Scale",    Float)           = 1.5
        _ScalePulses ("Scale Pulses Over Life (min,max)", Vector) = (0.4, 1.0, 0, 0)
        _ScaleHold ("Scale Hold At Full (min,max frac)", Vector) = (0, 0, 0, 0)
        _TrailLength ("Trail Length (per speed)", Float) = 0
        _TrailMax    ("Trail Max Length", Float)         = 0.5
        _FadeIn    ("Fade In (life frac)",  Range(0, 1)) = 0.15
        _FadeOut   ("Fade Out (life frac)", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags
        {
            "Queue"           = "Transparent"
            "RenderType"      = "Transparent"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "UnityCG.cginc"
            #include "../Include/SceneLight.cginc"

            #include "../Include/Speck.cginc"

            StructuredBuffer<Speck> _Specks;
            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _DisturbColor;
            float4 _SpeckPalette[16];
            int _SpeckPaletteCount;
            float _SpeckSize;
            float _MinScale;
            float _MaxScale;
            float4 _ScalePulses;
            float4 _ScaleHold;
            float _FadeIn;
            float _FadeOut;
            float _TrailLength;
            float _TrailMax;
            int _ActiveCount;

            // Per-palette-colour look overrides a speck blends toward by its heat (slot = paletteIndex).
            // A=(size, trailLength, trailMax, fadeIn), B=(fadeOut, minScale, maxScale, pulseMin), C=(pulseMax…).
            float4 _SpeckLookA[16];
            float4 _SpeckLookB[16];
            float4 _SpeckLookC[16];
            float4 _SpeckLookD[16];   // D = (lightInfluence, lightMode, _, _) per slot
            int _SpeckLookCount;

            // Base scene-light response (uncoloured specks); a colour look overrides via _SpeckLookD.
            float _SpeckLightInfluence;
            float _SpeckLightMode;

            struct v2f
            {
                float4 pos   : SV_POSITION;
                float2 uv    : TEXCOORD0;
                float  alpha : TEXCOORD1;
                float  heat  : TEXCOORD2;
                float  paletteIndex : TEXCOORD3;
                float  prevPaletteIndex : TEXCOORD4;
                float  colorBlend : TEXCOORD5;
                float4 lightData : TEXCOORD6;   // .rgb = light color, .a = brightness
                float4 lightAndReward : TEXCOORD7;
            };

            // Two triangles → a unit quad centered on the origin, in [-0.5, 0.5].
            static const float2 Corners[6] =
            {
                float2(-0.5, -0.5), float2(0.5, -0.5), float2(0.5, 0.5),
                float2(-0.5, -0.5), float2(0.5, 0.5), float2(-0.5, 0.5)
            };

            float hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            v2f vert(uint vid : SV_VertexID)
            {
                // The mesh has 6 verts per speck; split the id into speck index + quad corner.
                uint speckIndex = vid / 6u;

                // Specks past the enabled count collapse offscreen — the field builds up as pops enable more.
                if (speckIndex >= (uint)_ActiveCount)
                {
                    v2f dead = (v2f)0;
                    dead.pos = float4(2.0, 2.0, 2.0, 1.0); // outside clip space → culled
                    return dead;
                }

                Speck s = _Specks[speckIndex];
                float2 corner = Corners[vid % 6u];

                // Blend the render look from the base toward this colour's profile by the speck's heat, so a
                // coloured speck also takes on that colour's look. paletteIndex < 0 (uncoloured) stays base;
                // uncovered colours resolve to base values, so their lerp is a no-op.
                int lookSlot = clamp((int)(s.paletteIndex + 0.5), 0, 15);
                float lookT = (s.paletteIndex >= -0.5 && lookSlot < _SpeckLookCount) ? saturate(s.heat) : 0.0;
                float4 la = _SpeckLookA[lookSlot];
                float4 lb = _SpeckLookB[lookSlot];
                float4 lc = _SpeckLookC[lookSlot];
                float lSize        = lerp(_SpeckSize,          la.x, lookT);
                float lTrailLength = lerp(_TrailLength,        la.y, lookT);
                float lTrailMax    = lerp(_TrailMax,           la.z, lookT);
                float lFadeIn      = lerp(_FadeIn,             la.w, lookT);
                float lFadeOut     = lerp(_FadeOut,            lb.x, lookT);
                float lMinScale    = lerp(_MinScale,           lb.y, lookT);
                float lMaxScale    = lerp(_MaxScale,           lb.z, lookT);
                float lPulsesMin   = lerp(_ScalePulses.x,      lb.w, lookT);
                float lPulsesMax   = lerp(_ScalePulses.y,      lc.x, lookT);
                float lHoldMin     = lerp(_ScaleHold.x,        lc.y, lookT);
                float lHoldMax     = lerp(_ScaleHold.y,        lc.z, lookT);

                // Scene-light response. Outputs: raw palette color from field A (the light's
                // color identity), and the local boost from R (how much light is here). The
                // fragment uses these to do a color replacement gated by local boost.
                bool coloured = s.paletteIndex >= -0.5 && lookSlot < _SpeckLookCount;
                float lMode = coloured ? _SpeckLookD[lookSlot].y : _SpeckLightMode;

                float3 keyColor = _SceneLightColor.a > 0.5 ? _SceneLightColor.rgb : float3(1.0, 1.0, 1.0);
                float3 lightColor = keyColor;
                float localBoost = 0.0;

                if (lMode < 1.5 && _SceneLightFieldOn > 0.5)
                {
                    // Full (0) or Ambient (1): sample field for local lights
                    float local = SceneLightFieldSampleLOD(s.position).r;
                    float3 palette = SceneLightPaletteColorAtLOD(SceneLightFieldUV(s.position), keyColor);
                    lightColor = palette;
                    localBoost = (lMode < 0.5) ? local : 0.0;
                }
                else if (lMode > 1.5 && _SceneLightFieldOn > 0.5)
                {
                    // Local: only nearby field lights, neutral at rest
                    float local = SceneLightFieldSampleLOD(s.position).r;
                    float3 palette = SceneLightPaletteColorAtLOD(SceneLightFieldUV(s.position), keyColor);
                    lightColor = palette;
                    localBoost = local;
                }

                float lightInfluence = lerp(_SpeckLightInfluence, _SpeckLookD[lookSlot].x, lookT);

                // Life fade: ramp in over fadeIn, out over fadeOut (fractions of lifetime), driving both
                // alpha and scale so specks pop in and shrink away.
                float lifeT = s.lifetime > 0.0 ? saturate(s.age / s.lifetime) : 1.0;
                float fadeIn = lFadeIn > 0.0 ? saturate(lifeT / lFadeIn) : 1.0;
                float fadeOut = lFadeOut > 0.0 ? saturate((1.0 - lifeT) / lFadeOut) : 1.0;
                float3 reward = float3(s.rewardR, s.rewardGB);
                float strength = RewardStrength(reward);
                float fade = strength > 0 ? smoothstep(0, .8, strength) : fadeIn * fadeOut;

                // Scale pulse over the speck's OWN life (age/lifetime), not global time — so nudging the rate
                // via the per-colour heat blend can't swing a huge phase (the old sin(bigTime*speed) flicker),
                // and 0 pulses is genuinely static. Rate = number of pulses across the lifetime, per-speck
                // random; a per-speck phase offset keeps them desynced.
                float pulses = lerp(lPulsesMin, lPulsesMax, hash11(s.seed * 91.7));
                float scaleT;
                if (pulses <= 1e-4)
                {
                    // No pulse: a fixed random size per speck — size variety without any animation.
                    scaleT = hash11(s.seed * 12.3);
                }
                else
                {
                    // Each cycle holds at full scale for `hold` of its span, then a cosine dip to min and back.
                    float hold = saturate(lerp(lHoldMin, lHoldMax, hash11(s.seed * 41.7)));
                    float u = frac(lifeT * pulses + hash11(s.seed * 7.1));
                    scaleT = u < hold ? 1.0 : 0.5 + 0.5 * cos(6.2831853 * (u - hold) / max(1.0 - hold, 1e-4));
                }
                float baseScale = lerp(lMinScale, lMaxScale, scaleT);
                // A hot spark profile can be as wide as the balloon. Keep the wave a fine spray.
                float rewardWeight = strength > 0 ? 1 : 0;
                float size = lerp(lSize * baseScale, .036 + .049 * s.seed, rewardWeight) * fade;

                // Trail: stretch the quad along the speck's motion, scaled by speed (capped by trailMax).
                // Below a tiny speed it stays a round dot (velocity direction is undefined there).
                float speed = length(s.effectiveVel);
                float2 along = float2(0.0, 1.0);
                float length2 = size;
                if (speed > 1e-4 && lTrailLength > 0.0)
                {
                    along = s.effectiveVel / speed;
                    length2 = size + min(speed * lTrailLength, lTrailMax);
                    length2 = lerp(length2, size + min(speed * .055, .15), rewardWeight);
                }
                float2 across = float2(along.y, -along.x);

                // 2D game on the XY plane — offset in the velocity-aligned frame (round when not trailing).
                float2 offset = across * (corner.x * size) + along * (corner.y * length2);
                float3 world = float3(s.position + offset, 0.0);

                v2f o;
                o.pos = UnityWorldToClipPos(world);
                o.uv = corner + 0.5;
                o.alpha = fade;
                o.heat = s.heat;
                o.paletteIndex = s.paletteIndex;
                o.prevPaletteIndex = s.prevPaletteIndex;
                o.colorBlend = s.colorBlend;
                o.lightData = float4(lightColor, localBoost);
                o.lightAndReward = float4(lightInfluence, reward);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed4 col = tex * _Color;

                // Disturbed specks lerp toward the disturber's palette color (adopted from the field's A
                // channel), or the flat disturbed tint when untagged — color AND opacity — by their heat,
                // easing back as it cools.
                int paletteIndex = (int)(i.paletteIndex + 0.5);
                float4 target = _DisturbColor;
                if (i.paletteIndex >= -0.5 && paletteIndex < _SpeckPaletteCount)
                {
                    float4 cur = _SpeckPalette[paletteIndex];
                    int prevIndex = (int)(i.prevPaletteIndex + 0.5);
                    float4 prev = (i.prevPaletteIndex >= -0.5 && prevIndex < _SpeckPaletteCount)
                        ? _SpeckPalette[prevIndex] : cur;
                    // Crossfade the palette hop so a tag change (rainbow cycling) eases instead of snapping.
                    target = lerp(prev, cur, saturate(i.colorBlend));
                }

                float heat = saturate(i.heat);
                float local = i.lightData.a;

                // Local light suppresses heat's color — when a nearby light is present, the
                // light's palette color takes priority over the disturbance tint. Opacity still
                // tracks raw heat so the speck remains visible while disturbed.
                float effectiveHeat = heat * saturate(1.0 - local * i.lightAndReward.x);
                col.rgb = lerp(col.rgb, target.rgb, effectiveHeat);
                col.a = lerp(col.a, tex.a * target.a, heat);

                // Light as color replacement gated by local boost (field R):
                // influence 0–1 blends from emissive (base color) to fully lit (dimmed by ambient,
                // colored by local light). Above 1 it makes the speck adopt local light color more
                // eagerly. Target is the raw palette color — NOT multiplied by brightness, so the
                // palette's authored hue is preserved without over-exposure clipping to white.
                float3 lightColor = i.lightData.rgb;
                float ambient = SceneLightAmbientMagnitude();
                float3 litColor = lerp(col.rgb * ambient, lightColor, saturate(local * i.lightAndReward.x));
                col.rgb = lerp(col.rgb, litColor, saturate(i.lightAndReward.x));
                float3 reward = i.lightAndReward.yzw;
                float strength = RewardStrength(reward);
                float3 spark = reward * (1.47 / max(strength, 1e-5));
                if (strength > 0)
                {
                    col = float4(spark, tex.a);
                }

                col.a *= i.alpha;
                return col;
            }
            ENDCG
        }
    }
}
