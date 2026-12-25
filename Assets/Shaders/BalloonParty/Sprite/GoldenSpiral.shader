Shader "BalloonParty/Sprite/GoldenSpiral"
{
    Properties
    {
        [PerRendererData] _Flight ("Tip XY, time, exit", Vector) = (0,0,0,0)
        [PerRendererData] _Smoke ("Lifetime, width, tip radius", Vector) = (.8,.32,.1,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "../Noise/SimplexNoise2D.cginc"

            float4 _Flight, _Smoke;
            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 data : TEXCOORD0;
                float2 world : TEXCOORD1;
            };

            v2f vert(float4 vertex : POSITION, float4 path : TEXCOORD0)
            {
                v2f o;
                float2 p;
                if (path.z < 0)
                {
                    p = _Flight.xy + path.xy * (5 * _Smoke.z);
                    o.data = float4(path.xy, 0, 1);
                }
                else
                {
                    float age = saturate((_Flight.z - path.z) / _Smoke.x);
                    // Fan the wake out, keeping the inside of a tight turn from folding over.
                    float spread = _Smoke.y * (.42 + age * 1.15);
                    float width = min(spread, .085 + .31 * length(vertex.xy));
                    p = vertex.xy + path.xy * (path.w * width);
                    o.data = float4(path.w, path.z, age, 0);
                }

                float3 world = mul(unity_ObjectToWorld, float4(p, 0, 1)).xyz;
                world.y += .18 * o.data.z * o.data.z;
                o.world = world.xy;
                o.vertex = UnityWorldToClipPos(world);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                if (i.data.w > .5)
                {
                    float r = length(i.data.xy);
                    float core = 1 - smoothstep(.1, .225, r);
                    float glow = saturate(1 - r);
                    float light = (2.9 * core + 1.45 * glow * glow * glow) * step(_Flight.z, _Flight.w);
                    return half4(light.xxx, 0);
                }

                float born = i.data.y;
                clip(min(min(_Flight.z, _Flight.w) - born, born + _Smoke.x - _Flight.z));
                float age = i.data.z;
                float2 p = i.world * 3.4 - float2(.28, .85) * _Flight.z;
                float swirl = SimplexNoise2D(p);
                float fold = SimplexNoise2D(p * 2.3 + swirl * .63 + float2(0, _Flight.z));
                float wisp = SimplexNoise2D(p * 5.1 + fold * .84);
                float turbulence = .56 * swirl + .31 * fold + .13 * wisp;
                float side = abs(i.data.x + turbulence * (.16 + .58 * age));
                float edge = 1 - smoothstep(.65, 1, abs(i.data.x));
                float density = 1 - smoothstep(.04, .83, side + .19 * fold);
                float opacity = density * edge * saturate(.95 - .76 * age + turbulence * (.22 + age));
                opacity *= (1 - smoothstep(.42, 1, age)) * smoothstep(0, .13, born);
                float hot = 1 - smoothstep(0, .14, age);
                return half4((opacity * (1.1 + .65 * hot)).xxx, opacity);
            }
            ENDCG
        }
    }
}
