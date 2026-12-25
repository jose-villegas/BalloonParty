Shader "BalloonParty/Sprite/DiscoWave"
{
    // The disco ball's wave (PLAN-DiscoBalloon): the disc that grows from the ball's pop across the board and
    // paints it rainbow. DiscoWaveView draws it on a quad centred on the pop and sized to the disc each frame, and
    // pushes the disc's radius and its progress (0 at the pop, 1 when it covers the board). Behind the white rim a band
    // runs through the level's own colours by angle (Include/RainbowBand.cginc, the same bands as the rainbow
    // balloon's body), turning slowly, with a soft wash behind it that thins as the disc grows. The whole disc
    // fades out over its last stretch, so it's gone by the time the view hides it.

    Properties
    {
        [Header(Edge)]
        // World width of the band behind the disc's front.
        _EdgeWidth     ("Width", Range(0.05, 2)) = 0.35
        _EdgeAlpha     ("Strength", Range(0, 1)) = 0.85
        // How many times the level's colours go round the disc; whole, so they meet across the seam.
        [IntRange] _EdgeRepeats ("Colour Repeats", Range(1, 8)) = 2
        _EdgeSoftness  ("Colour Softness", Range(0, 1)) = 0.6
        // Turns per second.
        _EdgeTurn      ("Turn Speed", Range(-1, 1)) = 0.15

        [Header(Wash)]
        _WashAlpha     ("Strength", Range(0, 1)) = 0.22
        // How far the wash reaches in from the edge, as a share of the radius.
        _WashDepth     ("Depth", Range(0.05, 1)) = 0.6

        [Header(Fade)]
        // The progress from which the whole disc fades out.
        _FadeFrom      ("Fade From", Range(0, 1)) = 0.7

        [PerRendererData] _Radius   ("Radius", Float) = 0
        [PerRendererData] _Progress ("Progress", Float) = 0
        [PerRendererData] _Ring ("Radius, half-width, core width, intensity", Vector) = (0,0,0,0)
        [PerRendererData] _Beads ("Bead count, radius", Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags
        {
            "Queue"           = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType"      = "Transparent"
            "PreviewType"     = "Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"
            #include "../Include/MathConst.cginc"
            #include "../Include/RainbowBand.cginc"
            #include "../Include/RingLight.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                // The fragment's offset from the disc's centre, in world units.
                float2 offset : TEXCOORD0;
            };

            float _EdgeWidth;
            float _EdgeAlpha;
            float _EdgeRepeats;
            float _EdgeSoftness;
            float _EdgeTurn;
            float _WashAlpha;
            float _WashDepth;
            float _FadeFrom;
            float _Radius;
            float _Progress;
            float4 _Ring;
            float4 _Beads;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.offset = mul(unity_ObjectToWorld, IN.vertex).xy
                           - mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xy;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                float d = length(IN.offset);
                float radius = max(_Radius, 1e-4);
                float aa = max(fwidth(d), 1e-4);
                float angle = atan2(IN.offset.y, IN.offset.x + 1e-8);
                float emission;
                float behind = radius - d;
                float bandMask = 1;
                if (_Beads.x > 0)
                {
                    float count = _Beads.x;
                    float delta = BeadAngle(angle, count, DiscoPhase(radius, _Ring.y, count));
                    float dist = BeadDistance(d, radius, delta);
                    float size = min(_Beads.y, radius * (2.4 / count));
                    float core = 1 - smoothstep(size * .55, size + aa, dist);
                    float glow = saturate(1 - dist / _Ring.y);
                    emission = _Ring.w * (core + .58 * glow * glow * glow);

                    // Draw each tail along the same path its head followed at this earlier radius.
                    float arc = abs(BeadAngle(angle, count, DiscoPhase(d, _Ring.y, count))) * d;
                    float taper = TrailFade(d, radius, _Ring.y);
                    float thickness = min(size, d * (2.4 / count)) * (.19 + .64 * taper);
                    float filament = 1 - smoothstep(.18 * thickness, thickness + aa, arc);
                    bandMask = (1 - smoothstep(0, 3 * thickness + aa, arc)) * taper;
                    emission += _Ring.w * (.8 * filament * taper + .28 * bandMask);
                }
                else
                {
                    emission = RingEmission(d, _Ring);
                }

                // Inside the disc, a crisp front.
                float inside = 1.0 - smoothstep(radius - aa, radius + aa, d);
                if (inside <= 0.0)
                {
                    return half4(emission.xxx, 0);
                }

                // The band brightest at the front, falling off behind it.
                float trail = smoothstep(0, max(aa, _Ring.z * 2), behind);
                float edge = saturate(1.0 - behind / _EdgeWidth);
                edge *= edge;

                // The wash, thinning toward the centre and as the disc grows.
                float wash = saturate(1.0 - behind / (radius * _WashDepth)) * _WashAlpha * (1.0 - _Progress);

                float band = (angle / BP_TAU + _Time.y * _EdgeTurn) * floor(_EdgeRepeats) * max(_RainbowBandCount, 1.0);
                fixed3 colour = RainbowBandColor(band, _EdgeSoftness);

                float fade = 1.0 - smoothstep(_FadeFrom, 1.0, _Progress);
                float alpha = saturate(edge * _EdgeAlpha + wash) * inside * fade * trail * bandMask;
                return half4(colour * alpha + emission.xxx, alpha);
            }
            ENDCG
        }
    }
}
