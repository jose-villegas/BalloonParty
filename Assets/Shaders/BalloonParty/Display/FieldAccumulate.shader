Shader "Hidden/BalloonParty/Display/FieldAccumulate"
{
    // Bounce Light 2D's two accumulation targets share one list of 32 lights. RingLight encodes
    // a circle in a single entry so the gradient points towards the nearest part of the rim.
    Properties
    {
        _MainTex ("Source", 2D) = "black" {}
        _MaxBoost ("Accumulation ceiling", Float) = 3
        _StampCount ("Lights", Int) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "../Include/RingLight.cginc"

        int _StampCount;
        float _StampAspect, _MaxBoost;
        float4 _StampCenters[32], _StampColors[32];
        float _StampRadii[32], _StampEndRadii[32], _StampMagnitudes[32], _StampFalloffs[32], _StampTags[32];

        float Attenuation(int index, float2 uv)
        {
            float4 ends = _StampCenters[index];
            float2 scale = float2(1, _StampAspect);
            float2 offset = (uv - ends.xy) * scale;
            float outer = _StampRadii[index];
            float end = _StampEndRadii[index];
            float width, distanceToAxis;
            if (end < 0)
            {
                width = -end;
                float radius = outer - width;
                float d = length(offset);
                distanceToAxis = abs(d - radius);
                float count = round((ends.z - ends.x) * 16 / width);
                UNITY_BRANCH
                if (count > 0 && d < outer && d > radius - width * max(1, _DiscoTrail.z))
                {
                    float angle = atan2(offset.y, offset.x + 1e-8);
                    float head = BeadAngle(angle, count, DiscoPhase(radius, width, count));
                    distanceToAxis = BeadDistance(d, radius, head);
                    float fade = TrailFade(d, radius, width);
                    float arc = abs(BeadAngle(angle, count, DiscoPhase(d, width, count))) * d;
                    float wake = .5 * fade * saturate(1 - 1.6 * arc / width);
                    distanceToAxis = min(distanceToAxis, width * (1 - wake));
                }
            }
            else
            {
                // A zero length beam is a point. Preserve the package's taper along longer beams.
                float2 axis = (ends.zw - ends.xy) * scale;
                float along = saturate(dot(offset, axis) / max(dot(axis, axis), 1e-8));
                width = lerp(outer, end, along);
                distanceToAxis = length(offset - along * axis);
            }
            return pow(saturate(1 - distanceToAxis / max(width, 1e-4)), _StampFalloffs[index]);
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment Field
            float4 Field(v2f_img i) : SV_Target
            {
                float total = 0, strongest = 0, tag = 0;
                for (int s = 0; s < _StampCount; s++)
                {
                    float falloff = Attenuation(s, i.uv);
                    float light = falloff * _StampMagnitudes[s];
                    total += light;
                    if (_StampTags[s] > .001 && falloff > .2 && light > strongest)
                    {
                        strongest = light;
                        tag = _StampTags[s];
                    }
                }
                // The package computes direction from this soft-clamped brightness in its gradient pass.
                return float4(_MaxBoost * (1 - exp(-total / _MaxBoost)), .5, .5, tag);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment Tint
            float4 Tint(v2f_img i) : SV_Target
            {
                float total = 0;
                float4 sum = 0;
                for (int s = 0; s < _StampCount; s++)
                {
                    float light = Attenuation(s, i.uv) * _StampMagnitudes[s];
                    float4 tint = _StampColors[s];
                    sum += float4(tint.rgb, 1) * (tint.a * light);
                    total += light;
                }
                // Alpha is the share of local light carrying a colour, including untagged ring lights.
                return sum / max(total, 1e-5);
            }
            ENDCG
        }
    }
}
