Shader "BalloonParty/Sprite/LuckyFoil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Two helix masks", 2D) = "white" {}
        [HideInInspector] _RendererColor ("Renderer color", Color) = (1,1,1,1)
        _Lift ("Ribbon clearance (UV)", Range(0,.04)) = .017
        _CastShadow ("Cast shadow", Range(0,1)) = .32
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

            sampler2D _MainTex;
            half4 _RendererColor;
            float _Lift, _CastShadow;
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 mode : TEXCOORD1;
                half3 tint : TEXCOORD2;
                half3 light : TEXCOORD3;
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.mode = v.color * _RendererColor;
                float2 world = unity_ObjectToWorld._m03_m13;
                o.tint = SceneLightTintAtLOD(world) + SceneLightAmbientRegrade(.25, .4);
                float2 right = unity_ObjectToWorld._m00_m10;
                right *= rsqrt(max(dot(right, right), 1e-10));
                float2 flow = SceneLightFlowAtLOD(world, .18);
                o.light = half3(dot(flow, right), dot(flow, float2(-right.y, right.x)), ShadowLightFadeAtLOD(world));
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 masks = tex2D(_MainTex, i.uv);
                float gold = i.mode.x;
                float2 travel = i.mode.gb * 2 - 1;
                float2 offset = i.uv - .5;
                float along = dot(offset, travel);
                float curl = dot(offset, float2(-travel.y, travel.x));
                float2 arrival = .5 + along * .94 + curl * float2(.32, -.32);
                float2 winding = saturate((i.mode.a * 1.1 - arrival) * 10);
                winding.y *= gold;
                float2 coverage = masks.rb * winding;
                float alpha = coverage.x + coverage.y * (1 - coverage.x);
                float2 p = (i.uv - .5) * 2.19;
                float z = sqrt(saturate(1 - dot(p,p)));
                // The strip follows the rubber's normal. Only its rolled edges turn away from the sphere.
                float upper = coverage.x / max(alpha, .001);
                float v = lerp(masks.a, masks.g, upper) * 2 - 1;
                float2 across = float2(lerp(-.39, .39, upper), -.92);
                float bevel = v * (.13 + .68 * smoothstep(.58, 1, abs(v)));
                float3 n = normalize(float3(p + across * bevel * z, z));
                float3 L = normalize(float3(i.light.xy, 1));
                float facing = saturate(dot(n, L));
                float gloss = saturate(dot(n, normalize(L + float3(0,0,1))));
                float sky = smoothstep(-.13, .13, 2 * n.y * n.z);
                float3 metal = lerp(float3(.79,.88,1), float3(1,.73,.23), gold);
                float3 rgb = metal * (.49 + .45 * facing + .15 * sky);
                rgb += .28 * smoothstep(.79, .98, gloss) + .44 * smoothstep(.972, 1, gloss);

                // Look towards the light for foil above this point. Only the upper winding can shade
                // the other; outside the rubber silhouette there is no surface to receive a shadow.
                float2 ray = i.light.xy * _Lift * z;
                float2 cast = (.6 * tex2D(_MainTex, i.uv + .45 * ray).rb
                             + .4 * tex2D(_MainTex, i.uv + ray).rb) * winding;
                float strength = _CastShadow * i.light.z;
                rgb *= 1 - strength * cast.x * (1 - upper);
                float shadow = max(cast.x, cast.y) * strength * smoothstep(0, .28, z);
                return half4(SceneLightCapToWhite(rgb * i.tint) * alpha, alpha + (1 - alpha) * shadow);
            }
            ENDCG
        }
    }
}
