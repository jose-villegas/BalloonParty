Shader "BalloonParty/Sprite/CelRibbon"
{
    // The card reveal's ribbons (UI/CardReveal/RibbonGraphic) and the launch balloons' (UI/ClothRibbon), cel shaded
    // in the scene's light. The mesh carries no texture, only what the shading needs in its first UV: x is how far
    // the ribbon's fold at that vertex turns to the right (-1 left, 1 right, from the wave's slope: the ribbon
    // twisting along its length), y is 1 along the ribbon's middle and 0 at its edges, and -1 or below marks the
    // copy of the strip that draws its drop shadow, which this shader moves away from the light (with Softness,
    // its edges and ends fade in from the distances the copy carries).
    // A fold facing the light is drawn in the ribbon's colour, one facing away in the shadow tone, with a hard
    // step between, and a satin sheen runs along the middle of the lit folds. The light is the scene light field's
    // at each vertex, as on Sprite/LitFlipbook: the time-of-day light as the balloons' bodies take it, plus local
    // lights, which add their colour and turn the lit side toward them (target 3.5, for the vertex reads). With Fade
    // By Cloud Field on, the drop shadow fades by the shared cloud field as the balloons' shadows do
    // (Sprite/SpriteLightDriven's shadow archetype): it lies on the clouds and the smoke and dissolves to its floor
    // between them. With Coated on, the ribbon is glossy coated paper instead of cel-shaded cloth: shaded smoothly,
    // as a sheet bowed a little across its width, with a bright glint where its surface turns the light to the
    // screen, so the glint slides along as the folds do. It needs the mesh's side of the middle in its first UV's z
    // (1 top edge, -1 bottom; UI/ClothRibbon). For a canvas: the batch's object space is the canvas's, so the shadow's distance is in canvas
    // units. Not mask-safe: it has no UI clip rect or stencil, so under a RectMask2D or Mask it draws unclipped
    // (PencilText's block is the one to copy).
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)

        [Header(Cel Shading)]
        // How much the light has to face a fold to light it: 0 splits lit and shadowed folds evenly.
        _LitEdge ("Lit Edge", Range(-1, 1)) = -0.1
        _ShadowTone ("Shadow Tone", Range(0, 1)) = 0.74
        _BandSoftness ("Band Softness", Range(0.001, 0.3)) = 0.04
        // The sheen along the lit folds' middle: how much of the ribbon's width it covers and how bright.
        _SheenWidth ("Sheen Width", Range(0, 1)) = 0.22
        _Sheen ("Sheen", Range(0, 1)) = 0.35

        [Header(Coated Paper)]
        [Toggle(_COATED_ON)] _Coated ("Coated", Float) = 0
        // How far the surface leans at a full fold, and at the ribbon's edges from its bow across.
        _CoatedFold ("Fold Lean", Range(0, 1)) = 0.75
        _CoatedBow ("Bow Lean", Range(0, 1)) = 0.35
        _CoatedGloss ("Glint Strength", Range(0, 1)) = 0.75
        _CoatedTightness ("Glint Tightness", Range(4, 200)) = 42
        // How much of its own colour the glint keeps: metal keeps some, plain varnish none.
        _CoatedMetal ("Glint Tint", Range(0, 1)) = 0.25

        [Header(Drop Shadow)]
        _ShadowColor ("Color", Color) = (0.12, 0.1, 0.14, 0.28)
        // How far the shadow falls away from the light, in canvas units. A launch ribbon's is set at run time to
        // its balloon's shadow shift.
        _ShadowReach ("Distance", Range(0, 64)) = 3
        // How far in from its edges and ends the shadow fades from nothing to full, as a share of half the shadow's
        // height: 0 keeps it hard. Only for a mesh whose shadow copy carries its distances (UI/ClothRibbon).
        _ShadowSoftness ("Softness", Range(0, 1)) = 0

        [Header(Cloud Field)]
        // The drop shadow lies on the clouds (and the smoke, by its weight) and fades to the floor between them.
        [Toggle(_CLOUD_FADE_ON)] _CloudShadowFade ("Fade By Cloud Field", Float) = 0
        _CloudShadowFloor ("Cloud Fade Floor", Range(0, 1)) = 0.0
        _SmokeReceiveWeight ("Smoke Shadow Receive", Range(0, 1)) = 0

        [Header(Scene Light)]
        _AmbientHue ("Ambient Hue", Range(0, 1)) = 0.25
        _AmbientDimming ("Ambient Dimming", Range(0, 1)) = 0.4
        _AmbientDesaturation ("Ambient Desaturation", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "Queue"             = "Transparent"
            "IgnoreProjector"   = "True"
            "RenderType"        = "Transparent"
            "PreviewType"       = "Plane"
        }

        Cull     Off
        Lighting Off
        ZWrite   Off
        ZTest    [unity_GUIZTestMode]
        Blend    One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma shader_feature_local _CLOUD_FADE_ON
            #pragma shader_feature_local _COATED_ON
            #include "UnityCG.cginc"
            #include "../Include/SceneLight.cginc"
            #include "../Include/BackgroundField.cginc"
            #include "../Include/SmokeField.cginc"
            #include "../Include/Ground.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float4 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex    : SV_POSITION;
                fixed4 color     : COLOR;
                float2 shading   : TEXCOORD0;
                float3 lightTint : TEXCOORD1;
                float  lightSide : TEXCOORD2;
                float  isShadow  : TEXCOORD3;
                float  shadowFade : TEXCOORD4;
                #ifdef _CLOUD_FADE_ON
                float2 cloudWorld : TEXCOORD5;
                #endif
                #ifdef _COATED_ON
                float3 coated : TEXCOORD6; // the light's direction, and the side of the ribbon's middle
                #endif
            };

            half4 _Color;
            float _LitEdge;
            float _ShadowTone;
            float _BandSoftness;
            float _SheenWidth;
            float _Sheen;
            float _CoatedFold;
            float _CoatedBow;
            float _CoatedGloss;
            float _CoatedTightness;
            float _CoatedMetal;
            fixed4 _ShadowColor;
            float _ShadowReach;
            float _ShadowSoftness;
            float _AmbientHue;
            float _AmbientDimming;
            float _AmbientDesaturation;
            float _CloudShadowFloor;
            float _SmokeReceiveWeight;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                // The light field where this vertex is, as on Sprite/LitFlipbook: local lights add their colour and
                // bend the direction toward them.
                float2 world = mul(unity_ObjectToWorld, IN.vertex).xy;
                OUT.lightTint = SceneLightTintAtLOD(world) + SceneLightAmbientRegrade(_AmbientHue, _AmbientDimming);
                OUT.shadowFade = ShadowLightFadeAtLOD(world);
                // A fold turns only left or right (the ribbon twisting along its length), so only the light's side lights it.
                float2 light = SceneLightDirectionAtLOD(world);
                OUT.lightSide = light.x;
                #ifdef _COATED_ON
                OUT.coated = float3(light, IN.texcoord.z);
                #endif

                // The shadow's copy of the strip moves whole, along the time-of-day light.
                OUT.isShadow = IN.texcoord.y < -0.5 ? 1.0 : 0.0;
                float4 position = IN.vertex;
                position.xy -= SceneLightDirection() * _ShadowReach * OUT.isShadow;
                OUT.vertex = UnityObjectToClipPos(position);
                #ifdef _CLOUD_FADE_ON
                OUT.cloudWorld = mul(unity_ObjectToWorld, position).xy;
                #endif
                OUT.color = IN.color * _Color;
                OUT.color.rgb = SceneLightDesaturate(OUT.color.rgb, _AmbientDesaturation);
                OUT.shading = IN.texcoord.xy;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                float alpha = IN.color.a;
                if (IN.isShadow > 0.5)
                {
                    float shadow = _ShadowColor.a * alpha * IN.shadowFade;
                    if (_ShadowSoftness > 0.0)
                    {
                        // The copy's x is its distance from the nearer end, in halves of its height, and its y -1 at
                        // the edges, -2 along the middle: soft all round, as a blurred shadow is.
                        float across = saturate(-IN.shading.y - 1.0);
                        shadow *= smoothstep(0.0, _ShadowSoftness, across) * smoothstep(0.0, _ShadowSoftness, IN.shading.x);
                    }
                    #ifdef _CLOUD_FADE_ON
                    // As on the balloons' shadows: the denser of cloud and smoke at the texel catches it, and on
                    // ground levels the ground catches all of it.
                    float receive = BackgroundFieldDensity(IN.cloudWorld);
                    receive = max(receive, SmokeFieldSample(IN.cloudWorld).a * _SmokeReceiveWeight);
                    receive = max(receive, GroundCoverageAt(IN.cloudWorld));
                    shadow *= lerp(_CloudShadowFloor, 1.0, receive);
                    #endif
                    return half4(_ShadowColor.rgb * shadow, shadow);
                }

                #ifdef _COATED_ON
                float2 lean = float2(IN.shading.x * _CoatedFold, IN.coated.z * _CoatedBow);
                float3 normal = normalize(float3(lean, 1.0));
                float3 toLight = normalize(float3(IN.coated.xy, 0.7));
                float lit = lerp(_ShadowTone, 1.0, smoothstep(0.0, 0.9, dot(normal, toLight)));

                // For the glint the light stands nearer the viewer, so it falls on the gentle folds, and the bow only
                // tips it: a streak across the ribbon from edge to edge, a little aslant.
                float3 toGlint = normalize(float3(IN.coated.x, 0.0, 1.2));
                float3 streak = normalize(float3(lean.x + lean.y * 0.15, 0.0, 1.0));
                float glint = pow(saturate(dot(streak, normalize(toGlint + float3(0.0, 0.0, 1.0)))), _CoatedTightness);

                // A soft bloom with a crisp core: what tells coated paper from satin.
                glint = (glint * 0.6 + smoothstep(0.6, 0.95, glint) * 0.4) * _CoatedGloss;
                float3 shine = lerp(float3(1.0, 1.0, 1.0), IN.color.rgb, _CoatedMetal);
                float3 coated = lerp(IN.color.rgb * lit, shine, glint) * IN.lightTint;
                return half4(SceneLightCapToWhite(coated) * alpha, alpha);
                #endif

                float facing = IN.shading.x * IN.lightSide;
                float lightness = smoothstep(_LitEdge - _BandSoftness, _LitEdge + _BandSoftness, facing);
                float tone = lerp(_ShadowTone, 1.0, lightness);
                float sheen = smoothstep(1.0 - _SheenWidth - _BandSoftness, 1.0 - _SheenWidth + _BandSoftness,
                    IN.shading.y) * lightness * _Sheen;
                float3 rgb = saturate(IN.color.rgb * tone + sheen) * IN.lightTint;
                rgb = SceneLightCapToWhite(rgb);
                return half4(rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
