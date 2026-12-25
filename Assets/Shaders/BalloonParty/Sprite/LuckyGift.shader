Shader "BalloonParty/Sprite/LuckyGift"
{
    Properties
    {
        [PerRendererData] _MainTex ("Wrapped gift", 2D) = "white" {}
        _Relief ("Normal XY and layer", 2D) = "gray" {}
        _Peel ("Peel, release, catch", Vector) = (0,0,0,0)
        [PaletteMask] _ExcludeLightPaletteMask ("Ignore own rays", Float) = 0
        _CastShadow ("Layer shadow", Range(0,1)) = .44
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "../Include/SceneLight.cginc"
            #include "../Include/BakedSurface.cginc"

            sampler2D _MainTex, _Relief;
            float4 _Peel;
            float _ExcludeLightPaletteMask, _CastShadow;
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 tint : TEXCOORD1;
                half3 light : TEXCOORD2;
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                float2 world = unity_ObjectToWorld._m03_m13;
                o.tint = SceneLightTintMaskedAtLOD(world, _ExcludeLightPaletteMask)
                       + SceneLightAmbientRegrade(.25, .4);
                float2 dir = SceneLightDirectionMaskedAtLOD(world, _ExcludeLightPaletteMask);
                float2 right = unity_ObjectToWorld._m00_m10;
                right *= rsqrt(max(dot(right, right), 1e-10));
                o.light = half3(dot(dir, right), dot(dir, float2(-right.y, right.x)), ShadowLightFadeAtLOD(world));
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);
                half3 relief = tex2D(_Relief, i.uv).rgb;
                float3 n = BakedNormal(relief.xy);
                float3 light = normalize(float3(i.light.xy, .94));
                float3 h = normalize(light + float3(0,0,1));
                half shine = smoothstep(.88, .998, dot(n, h));
                // A higher turn occludes this one only on the light-facing ray. Sample two distances
                // so the shadow softens as it leaves the lip. The clasp is the highest layer.
                float2 ray = i.light.xy * .022;
                float2 layers = float2(tex2D(_Relief, i.uv + ray * .45).b, tex2D(_Relief, i.uv + ray).b);
                float shadow = dot(smoothstep(.02, .07, layers - relief.b), float2(.6, .4)) * (1 - _Peel.x);
                float diffuse = .66 + .49 * saturate(dot(n, light));
                half3 rgb = c.rgb * diffuse + .54 * shine * shine;
                rgb = SceneLightCapToWhite(rgb * i.tint * (1 - shadow * _CastShadow * i.light.z));
                float2 p = abs(i.uv - .5);
                float star = 1 - smoothstep(.58, .63, sqrt(p.x) + sqrt(p.y));
                float flare = star * _Peel.z * (1 - _Peel.y);
                // Peel the raised straps before the inner turns; the clasp holds until the snap.
                float order = relief.b > .94 ? 0 : relief.b;
                float peeled = smoothstep(.96, 1.05, _Peel.x + order);
                float core = (1 - smoothstep(.31, .45, length(p))) * (1 - _Peel.x);
                rgb = lerp(rgb, half3(.34,.085,.48) + .4 * shine, peeled);
                float alpha = c.a * max(1 - peeled, core) * (1 - _Peel.y);
                return half4(rgb * alpha + flare * half3(2.4,1.35,.35), max(alpha, flare));
            }
            ENDCG
        }
    }
}
