#ifndef BALLOONPARTY_NUKE_SMOKE_INCLUDED
#define BALLOONPARTY_NUKE_SMOKE_INCLUDED

// x: coverage, y: light on the rolling crest. Use the actual front as the origin of the
// cross-section so even the fast shock's wisps never run ahead of its leading edge.
float2 NukeWake(sampler2D noiseTex, float2 offset, float radius, float behind, float width, float phase)
{
    float u = behind / max(.001, width);
    float2 wake = 0;
    UNITY_BRANCH
    if (u > 0 && u < 1)
    {
        // Sample in world space. Only the envelope follows the uneven lip; using that shape
        // for texture coordinates would stretch each little fold into a radial streak.
        float2 direction = offset / max(length(offset), .001);
        float2 p = offset * .28 - direction * radius * .14;
        float fold = tex2Dlod(noiseTex, float4(p + phase * .045, 0, 0)).r * 2 - 1;
        float2 roll = p * 2.35 + direction * (.13 * phase + .11 * fold);
        float detail = tex2Dlod(noiseTex, float4(roll, 0, 0)).r * 2 - 1;
        float wisp = tex2Dlod(noiseTex, float4(roll * 2.4 + detail * .085, 0, 0)).r * 2 - 1;
        float noise = .48 * fold + .36 * detail + .16 * wisp;
        float crest = u + .24 * noise;
        float envelope = smoothstep(0, .27, u) * (1 - smoothstep(.36, 1, u));
        float body = smoothstep(-.48, .42, .29 - u * .5 + noise);
        float light = saturate(.32 + .52 * noise + .42 * (1 - smoothstep(.05, .31, abs(crest - .26))));
        wake = float2(envelope * body, light);
    }
    return wake;
}

#endif
