Shader "BalloonParty/Sprite/LuckyStreamer"
{
    Properties
    {
        _Front ("Release, return, reach, gold", Vector) = (0,0,1,0)
        _Ring ("Radius, half-width, core width, intensity", Vector) = (0,0,0,0)
        _RingColor ("Ring color", Color) = (1,1,1,1)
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
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "../Include/RingLight.cginc"

            sampler2D _DisturbanceTex;
            float2 _FieldBoundsMin, _FieldBoundsSize;
            float4 _Front, _Ring;
            half4 _RingColor;
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 strip : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float t = vertex.x;
                float strand = vertex.z;
                if (strand >= 16)
                {
                    float angle = (strand - 16 + t) * UNITY_PI;
                    float r = _Ring.w > 0 ? max(0, _Ring.x + vertex.y * _Ring.y) : 0;
                    float2 offset = float2(cos(angle), sin(angle)) * r;
                    o.pos = UnityWorldToClipPos(float3(unity_ObjectToWorld._m03_m13 + offset, 0));
                    o.strip = float4(offset, 0, 1);
                    return o;
                }
                float echo = step(10, strand);
                float radius = lerp(_Front.x, _Front.y, echo);
                float signTurn = 1 - 2 * echo;
                float phase = strand * 2.4 + radius * 2.1 - t * 9;
                float angle = strand * lerp(.628319, 1.047198, echo)
                    + signTurn * (.16 * radius - t * t * 1.38 + .13 * sin(phase));
                float2 radial = float2(cos(angle), sin(angle));
                float d = radius * (1 - t * (.74 + .15 * cos(strand * 4)));
                float2 p = unity_ObjectToWorld._m03_m13 + radial * d;
                float2 uv = (p - _FieldBoundsMin) / max(_FieldBoundsSize, .0001);
                if (all(uv >= 0) && all(uv <= 1))
                {
                    float3 field = tex2Dlod(_DisturbanceTex, float4(uv, 0, 0)).rgb - .5;
                    p += t * (radial * field.r - field.gb * 1.6);
                }
                float twist = cos(phase + 3 * t);
                float width = (.012 + .034 * abs(twist)) * (1 - t * t);
                p += float2(-radial.y, radial.x) * width * vertex.y;
                o.pos = UnityWorldToClipPos(float3(p, 0));
                float fade = saturate(radius * 6) * saturate(5 * (1 - radius / _Front.z));
                o.strip = float4(vertex.y, twist, fade * (1 - t * t), 0);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                if (i.strip.w > .5)
                {
                    return half4(_RingColor.rgb * RingEmission(length(i.strip.xy), _Ring), 0);
                }
                half3 metal = lerp(half3(.93,1.04,1.23), half3(1.42,.97,.27), _Front.w);
                half3 rgb = metal * (.72 + .46 * i.strip.y) + .62 * smoothstep(.62, .95, abs(i.strip.x));
                return half4(rgb * i.strip.z, i.strip.z);
            }
            ENDCG
        }
    }
}
