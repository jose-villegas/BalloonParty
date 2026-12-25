Shader "BalloonParty/Sprite/LitSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Normal XY, value, coverage", 2D) = "white" {}
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1, 1, 1, 1)
        _BaseColor ("Base at Zero Value", Color) = (0, 0, 0, 1)
        _LightHeight ("Light Height", Range(0.1, 3)) = 0.85
        _Specular ("Highlight Strength", Range(0, 1)) = 0.4
        _HdrBoost ("White HDR Intensity", Range(1, 6)) = 1
        _TintedHdrBoost ("Pickup HDR Intensity (0 = off)", Range(0, 3)) = 0
        _LocalInfluence ("Local Light Influence", Range(0, 1)) = 0.6
        _AmbientHue ("Ambient Hue", Range(0, 1)) = 0.25
        _AmbientDimming ("Ambient Dimming", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "CanUseSpriteAtlas" = "True"
            // Dynamic batching would bake the aim into the vertices and lose the sprite's basis.
            "DisableBatching" = "True"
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
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "../Include/SceneLight.cginc"
            #include "../Include/BakedSurface.cginc"

            struct v2f
            {
                float4 vertex : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half4 tint : TEXCOORD1;
                half2 flow : TEXCOORD2;
            };

            sampler2D _MainTex;
            half4 _RendererColor, _BaseColor;
            half _HdrBoost, _TintedHdrBoost;
            float _LightHeight, _Specular, _LocalInfluence, _AmbientHue, _AmbientDimming;

            v2f vert(appdata_full v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color * _RendererColor;
                o.tint.w = _HdrBoost;
                if (_TintedHdrBoost > 0.0)
                {
                    // PBR Neutral rolls bright colours towards white. As the point picks up
                    // a hue, remove the grey in the tweened tint and use less HDR headroom.
                    half3 c = o.color.rgb;
                    half lo = min(c.r, min(c.g, c.b));
                    half span = max(c.r, max(c.g, c.b)) - lo;
                    half pickup = smoothstep(0.23, 0.40, span);
                    o.color.rgb = lerp(c, (c - lo) / max(span, 0.001), pickup);
                    o.tint.w = lerp(_HdrBoost, _TintedHdrBoost, pickup);
                }

                float2 world = mul(unity_ObjectToWorld, v.vertex).xy;
                // Leave headroom for the shot's own glow and prediction trace.
                o.tint.rgb = lerp(SceneLightTint(), SceneLightTintAtLOD(world), _LocalInfluence)
                    + SceneLightAmbientRegrade(_AmbientHue, _AmbientDimming);
                // Project the field onto the sprite's right and up. Interpolate the flow before
                // raising it: opposing lights cancel smoothly as a light crosses the barrel.
                float2 right = float2(unity_ObjectToWorld._m00, unity_ObjectToWorld._m10);
                right *= rsqrt(max(dot(right, right), 1e-12));
                float2 flow = SceneLightFlowAtLOD(world, 0.0);
                o.flow = float2(dot(flow, right), dot(flow, float2(-right.y, right.x)));
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 surface = tex2D(_MainTex, i.uv);
                float3 n = BakedNormal(surface.rg);
                float3 toLight = normalize(float3(i.flow, _LightHeight));
                float3 halfway = normalize(toLight + float3(0, 0, 1));
                float tone = CelTone(dot(n, toLight), 0.5, 0.02, 0.85, 0.63, 0.12);
                // Stretch the glint along the shaft. With a circular spot the baked pitch
                // would hide it for most of the sun's path across the front of the barrel.
                float3 delta = n - halfway;
                float shine = 1.0 - 0.5 * dot(delta * delta, float3(1.0, 0.09, 1.0));
                float highlight = _Specular * (0.25 * CelStep(shine, 0.9, 0.08)
                    + 0.75 * CelStep(shine, 0.985, 0.012)) * smoothstep(0.4, 0.7, surface.b);
                // Black to the renderer tint on the barrel and lead; bare wood to lacquer on Pen.
                half3 albedo = lerp(_BaseColor.rgb, i.color.rgb, surface.b);
                half3 rgb = lerp(albedo * tone, 1.0, highlight);
                half alpha = i.color.a * surface.a;
                // Boost the lit tint only. Alpha still describes coverage in the scene capture.
                return half4(SceneLightCapToWhite(rgb * i.tint.rgb) * (i.tint.w * alpha), alpha);
            }
            ENDCG
        }
    }
}
