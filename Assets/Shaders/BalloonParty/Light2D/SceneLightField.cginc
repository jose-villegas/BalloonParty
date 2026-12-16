#ifndef LIGHT2D_SCENE_LIGHT_FIELD_INCLUDED
#define LIGHT2D_SCENE_LIGHT_FIELD_INCLUDED

// The light field, read from any shader. Two layers behind one set of functions:
//
//   * the main light's globals: SceneLightDirection() / SceneLightTint() / ShadowLightFade();
//   * the *At(worldPos) functions, which add the local lights from the field's texture, and give the main light
//     alone while no field is running (_SceneLightFieldOn < 0.5).
//
// The uniforms are declared here and belong in no Properties block: a material's own value would hide the global.

// Points TOWARD the light, normalized; upper-left (-0.707, 0.707) until something sets it.
float4 _SceneLightDir;

// Colour's alpha says the main light has been set at all (see SceneLightTint).
float4 _SceneLightColor;
float  _SceneLightIntensity;

// The light FIELD: R = LOCAL boost above the ambient (0 at rest — the ambient
// magnitude is the global _SceneLightIntensity, added by the helpers below), GB = 0.5-biased toward-light
// direction, A = the tag of the strongest tagged light, encoded (tag+1)/16 (0 = untagged). Bounds
// map world XY → field UV; the on-flag is the fallback switch (0 = field absent, use the flat globals).
sampler2D _SceneLightTex;
float4    _SceneLightFieldBoundsMin;  // xy = world-space min corner of the field
float4    _SceneLightFieldBoundsSize; // xy = world-space size of the field
float4    _SceneLightTexelSize;       // xy = 1/width, 1/height — for point-sampling the A tag
float     _SceneLightFieldOn;

// The light-colour map, rendered with the field at a lower resolution: RGB = the coloured local lights'
// colours, blended by how much light each adds here, times A; A = the share of the local light
// that has a colour of its own. Filtered, unlike the tag in the field's A, so a light's colour has no texel edge and
// two coloured lights blend where they meet.
sampler2D _SceneLightColorTex;

// Normalized, toward the light; upper-left until the global is set, as at edit time.
float2 SceneLightDirection()
{
    float2 raw = dot(_SceneLightDir.xy, _SceneLightDir.xy) < 1e-4
        ? float2(-0.707, 0.707)
        : _SceneLightDir.xy;
    return normalize(raw);
}

// The light's colour × intensity — multiplies into the authored specular response.
// Neutral (white) when the owner hasn't pushed yet, so nothing dims at edit time.
float3 SceneLightTint()
{
    return _SceneLightColor.a > 0.5
        ? _SceneLightColor.rgb * _SceneLightIntensity
        : float3(1.0, 1.0, 1.0);
}

// No light, no shadow: the shadow's opacity follows the light's intensity (clamped at the
// authored alpha). Neutral when the owner hasn't pushed yet (edit time).
float ShadowLightFade()
{
    return _SceneLightColor.a > 0.5 ? saturate(_SceneLightIntensity) : 1.0;
}

// World XY → field UV, clamped so anything outside the play-area rectangle reads the edge texel
// rather than wrapping. Guards a zero-size field (before bounds are pushed) to a safe centre.
float2 SceneLightFieldUV(float2 worldPos)
{
    float2 size = max(_SceneLightFieldBoundsSize.xy, 1e-4);
    return saturate((worldPos - _SceneLightFieldBoundsMin.xy) / size);
}

// Raw field taps. The LOD variant is for vertex-stage consumers (orbit accessories, per-object
// spec anchors) that can't use gradient-based tex2D — target 3.5, the SpeckField VTF precedent.
float4 SceneLightFieldSample(float2 worldPos)
{
    return tex2D(_SceneLightTex, SceneLightFieldUV(worldPos));
}

float4 SceneLightFieldSampleLOD(float2 worldPos)
{
    return tex2Dlod(_SceneLightTex, float4(SceneLightFieldUV(worldPos), 0.0, 0.0));
}

// Decode the toward-light direction from a field tap. The field GB stores (localWeight * localDir), so
// un-biasing gives that vector: its length is how much the LOCAL light captures the direction here
// (0 = none), its direction is the local light's. We blend the global (ambient) direction toward the
// local by that weight — the field carries no ambient, so a rest tap (weight 0) resolves to the global.
float2 SceneLightFieldDecodeDir(float4 s)
{
    float2 raw = s.gb * 2.0 - 1.0;
    float weight = length(raw);
    if (weight < 1e-4)
    {
        return SceneLightDirection();
    }

    return normalize(lerp(SceneLightDirection(), raw / weight, saturate(weight)));
}

// Toward-light direction at a world position. Field-aware, with a flat-global fallback when the
// field is off. The LOD variant samples in a vertex stage.
float2 SceneLightDirectionAt(float2 worldPos)
{
    return _SceneLightFieldOn < 0.5
        ? SceneLightDirection()
        : SceneLightFieldDecodeDir(SceneLightFieldSample(worldPos));
}

float2 SceneLightDirectionAtLOD(float2 worldPos)
{
    return _SceneLightFieldOn < 0.5
        ? SceneLightDirection()
        : SceneLightFieldDecodeDir(SceneLightFieldSampleLOD(worldPos));
}

// The LOCAL light's toward-direction ONLY — no ambient/global blend. `weightOut` (0..1) is how strongly
// a local light defines the direction here (0 = none), so a caller can fade an effect in from rest by
// it. Returns a neutral up-vector when there's no local light or the field is off. Vertex-stage (LOD).
float2 SceneLightLocalDirectionAtLOD(float2 worldPos, out float weightOut)
{
    weightOut = 0.0;
    if (_SceneLightFieldOn < 0.5)
    {
        return float2(0.0, 1.0);
    }

    float2 raw = SceneLightFieldSampleLOD(worldPos).gb * 2.0 - 1.0;
    float len = length(raw);
    weightOut = saturate(len);
    return len > 1e-4 ? raw / len : float2(0.0, 1.0);
}

// ---- Flow: magnitude-carrying direction, safe to blend/orbit without ever normalizing ----
//
// SceneLightFieldDecodeDir (above) decodes a direction and re-normalizes it — correct once a local
// light dominates, but that normalize() is exactly why perpendicular/local light-driven accessories
// can SNAP 180°: when the local and ambient directions oppose enough to cancel, the lerp's input
// passes near the zero vector and normalize() picks an arbitrary side; and since the field's raw GB
// is (weight * localDir), it is itself near-zero and sign-flips the instant a light's peak crosses the
// sample point, which normalize() turns into an instant flip instead of a smooth swing. The functions
// below never normalize: they return a FLOW whose magnitude IS the confidence in its direction (0 = no
// defined direction, reads as "at rest" — not a coin-flip), so a consumer that scales its response by
// that magnitude (see SpriteLightDriven) fades smoothly THROUGH the cancellation instead of
// teleporting across it.

// Shared tap set behind SceneLightFlowAtLOD / SceneLightLocalFlowAtLOD: the field's raw GB decode
// (weight * localDir, un-biased, NOT renormalized), averaged over a receiver disc. receiverRadius <= 0
// is a single anchor tap (point-sample parity with the existing helpers' cost). receiverRadius > 0
// also taps the 4 rim points (+-X, +-Y at receiverRadius WORLD units — offset before the UV mapping,
// so the bounds-to-UV scale the other helpers rely on stays correct even when the field isn't square
// in world space) and averages all 5 raws. Averaging VECTORS (not weights-then-directions) is the
// point: a light sweeping across the disc rotates the net flux continuously instead of flipping the
// instant its peak crosses one texel.
float2 SceneLightFieldRawFlowAtLOD(float2 worldPos, float receiverRadius)
{
    float2 raw = SceneLightFieldSampleLOD(worldPos).gb * 2.0 - 1.0;
    if (receiverRadius <= 1e-4)
    {
        return raw;
    }

    float2 rawPX = tex2Dlod(_SceneLightTex, float4(SceneLightFieldUV(worldPos + float2(receiverRadius, 0.0)), 0.0, 0.0)).gb * 2.0 - 1.0;
    float2 rawNX = tex2Dlod(_SceneLightTex, float4(SceneLightFieldUV(worldPos - float2(receiverRadius, 0.0)), 0.0, 0.0)).gb * 2.0 - 1.0;
    float2 rawPY = tex2Dlod(_SceneLightTex, float4(SceneLightFieldUV(worldPos + float2(0.0, receiverRadius)), 0.0, 0.0)).gb * 2.0 - 1.0;
    float2 rawNY = tex2Dlod(_SceneLightTex, float4(SceneLightFieldUV(worldPos - float2(0.0, receiverRadius)), 0.0, 0.0)).gb * 2.0 - 1.0;
    return (raw + rawPX + rawNX + rawPY + rawNY) * (1.0 / 5.0);
}

// Toward-light FLOW (ambient + local), never normalized. Contract: exactly SceneLightDirection() at
// local weight 0; approaches the local direction as weight approaches 1; in between, ambient and local
// combine as VECTORS, so an opposing local light doesn't flip the result — it shrinks toward zero (the
// cancellation dip) and grows out the other side, which is the fix for the perpendicular flip.
// Field-off falls back to the flat ambient direction, matching the other …At helpers.
float2 SceneLightFlowAtLOD(float2 worldPos, float receiverRadius)
{
    if (_SceneLightFieldOn < 0.5)
    {
        return SceneLightDirection();
    }

    float2 avgRaw = SceneLightFieldRawFlowAtLOD(worldPos, receiverRadius);
    float w = saturate(length(avgRaw));
    return SceneLightDirection() * (1.0 - w) + avgRaw;
}

// The LOCAL-only flow — no ambient term, for the Local rotation/orbit mode. Its length replaces the
// old SceneLightLocalDirectionAtLOD out-param (0 = no local light here, growing toward 1 as one nears):
// a caller multiplies its swing/orbit amplitude by it directly instead of reading a separate weightOut.
// Zero vector when there's no local light or the field is off (atan2 on a zero vector is undefined but
// harmless downstream — that same zero length kills the amplitude that would use its angle).
float2 SceneLightLocalFlowAtLOD(float2 worldPos, float receiverRadius)
{
    if (_SceneLightFieldOn < 0.5)
    {
        return float2(0.0, 0.0);
    }

    return SceneLightFieldRawFlowAtLOD(worldPos, receiverRadius);
}

// The ambient (global) light magnitude — the key light's intensity, guarded to 1.0 before the owner
// has pushed. This is the baseline the field's local boost adds ON TOP of; the field itself no longer
// stores it (its R channel is the local boost only, 0 at rest).
float SceneLightAmbientMagnitude()
{
    return _SceneLightColor.a > 0.5 ? _SceneLightIntensity : 1.0;
}

// Light magnitude ("how much light here") at a world position: the ambient baseline + the field's
// local boost (R). Field-off there is no local boost, so it's just the ambient.
float SceneLightMagnitudeAt(float2 worldPos)
{
    float ambient = SceneLightAmbientMagnitude();
    return _SceneLightFieldOn < 0.5 ? ambient : ambient + SceneLightFieldSample(worldPos).r;
}

float SceneLightMagnitudeAtLOD(float2 worldPos)
{
    float ambient = SceneLightAmbientMagnitude();
    return _SceneLightFieldOn < 0.5 ? ambient : ambient + SceneLightFieldSampleLOD(worldPos).r;
}

// The tag (0..15) packed into A as (tag+1)/16, or -1 for none.
float SceneLightTag(float a)
{
    return a > 0.001 ? min(floor(a * 16.0 + 0.5) - 1.0, 15.0) : -1.0;
}

// The colour of the local light at a field UV: the colours of the lights there, blended by how much light each
// adds, with the key light's colour for whatever share of the local light has none of its own. One filtered tap of the colour map. It says nothing of how much light there is: a light's
// colour holds to its edge, and the caller scales it by the field's R.
float3 SceneLightLocalColorAt(float2 fieldUV, float3 keyColor)
{
    float4 colour = tex2D(_SceneLightColorTex, fieldUV);
    return keyColor * (1.0 - colour.a) + colour.rgb;
}

float3 SceneLightLocalColorAtLOD(float2 fieldUV, float3 keyColor)
{
    float4 colour = tex2Dlod(_SceneLightColorTex, float4(fieldUV, 0.0, 0.0));
    return keyColor * (1.0 - colour.a) + colour.rgb;
}

// Boost above the ambient rest at which a light's colour reaches full strength. The colour
// fades in with the SMOOTH local magnitude, so a light's colour edge is as soft as its brightness
// falloff (R and the colour map are both bilinear).
#define SCENE_LIGHT_COLOR_RAMP 1.0

// Light colour × magnitude at a world position. Near a coloured light it blends from the key light toward that
// light's colour by how far the local magnitude sits above the ambient rest, so the colour's edge is soft.
// With no coloured light, or no field, it is the key light unchanged.
float3 SceneLightTintAt(float2 worldPos)
{
    float3 keyColor = _SceneLightColor.a > 0.5 ? _SceneLightColor.rgb : float3(1.0, 1.0, 1.0);
    float ambient = SceneLightAmbientMagnitude();
    if (_SceneLightFieldOn < 0.5)
    {
        return keyColor * ambient;
    }

    float local = SceneLightFieldSample(worldPos).r;
    float colorAmount = saturate(local / SCENE_LIGHT_COLOR_RAMP);
    float3 localColor = SceneLightLocalColorAt(SceneLightFieldUV(worldPos), keyColor);
    return lerp(keyColor, localColor, colorAmount) * (ambient + local);
}

float3 SceneLightTintAtLOD(float2 worldPos)
{
    float3 keyColor = _SceneLightColor.a > 0.5 ? _SceneLightColor.rgb : float3(1.0, 1.0, 1.0);
    float ambient = SceneLightAmbientMagnitude();
    if (_SceneLightFieldOn < 0.5)
    {
        return keyColor * ambient;
    }

    float local = SceneLightFieldSampleLOD(worldPos).r;
    float colorAmount = saturate(local / SCENE_LIGHT_COLOR_RAMP);
    float3 localColor = SceneLightLocalColorAtLOD(SceneLightFieldUV(worldPos), keyColor);
    return lerp(keyColor, localColor, colorAmount) * (ambient + local);
}

// The LOCAL field-light contribution at a world position — nearby point/area lights only, with NO
// ambient baseline: the light colour × how far the magnitude sits ABOVE the ambient rest. Zero at rest
// and when the field is off, so a consumer using this reacts only to local lights, never the global one.
float3 SceneLightLocalAt(float2 worldPos)
{
    if (_SceneLightFieldOn < 0.5)
    {
        return float3(0.0, 0.0, 0.0);
    }

    float local = SceneLightFieldSample(worldPos).r;
    float3 keyColor = _SceneLightColor.a > 0.5 ? _SceneLightColor.rgb : float3(1.0, 1.0, 1.0);
    return SceneLightLocalColorAt(SceneLightFieldUV(worldPos), keyColor) * local;
}

float3 SceneLightLocalAtLOD(float2 worldPos)
{
    if (_SceneLightFieldOn < 0.5)
    {
        return float3(0.0, 0.0, 0.0);
    }

    float local = SceneLightFieldSampleLOD(worldPos).r;
    float3 keyColor = _SceneLightColor.a > 0.5 ? _SceneLightColor.rgb : float3(1.0, 1.0, 1.0);
    return SceneLightLocalColorAtLOD(SceneLightFieldUV(worldPos), keyColor) * local;
}

// No light, no shadow, at a world position — same clamp as ShadowLightFade(), scaled by the
// local magnitude once the field is live (the fallback comes free from SceneLightMagnitudeAt's
// own field-off branch, so this needs no separate _SceneLightFieldOn check).
float ShadowLightFadeAt(float2 worldPos)
{
    return _SceneLightColor.a > 0.5 ? saturate(SceneLightMagnitudeAt(worldPos)) : 1.0;
}

float ShadowLightFadeAtLOD(float2 worldPos)
{
    return _SceneLightColor.a > 0.5 ? saturate(SceneLightMagnitudeAtLOD(worldPos)) : 1.0;
}

// ---- Leaving lights out by tag ----
//
// A receiver can ignore the lights of some tags by passing a MASK of them (bit i = tag i). Where the strongest
// tagged light carries one of them, its local light is dropped and only the main light remains: an emitter can
// refuse its own light (glow, not be lit) and still take every other. Mask 0 (or no field) leaves nothing out.

// True when the strongest tagged light here has its tag's bit set in `excludeMask`. The bit test is float math,
// for shader models without integers: 16 tags fit a float exactly.
bool SceneLightTagInMaskAtLOD(float2 worldPos, float excludeMask)
{
    if (_SceneLightFieldOn < 0.5 || excludeMask < 0.5)
    {
        return false;
    }

    // Point-sample A at the nearest texel CENTRE — never a bilinear tap: an interpolated (tag+1)/16
    // between two lights decodes to a third, unrelated tag.
    float2 texel = _SceneLightTexelSize.xy;
    float2 centre = (floor(SceneLightFieldUV(worldPos) / texel) + 0.5) * texel;
    float tag = SceneLightTag(tex2Dlod(_SceneLightTex, float4(centre, 0.0, 0.0)).a);
    if (tag < 0.0)
    {
        return false;
    }

    return fmod(floor(excludeMask / exp2(tag)), 2.0) >= 0.5;
}

// The tint without the masked-out lights: the main light's alone where one of them is strongest.
float3 SceneLightTintMaskedAtLOD(float2 worldPos, float excludeMask)
{
    if (SceneLightTagInMaskAtLOD(worldPos, excludeMask))
    {
        float3 keyColor = _SceneLightColor.a > 0.5 ? _SceneLightColor.rgb : float3(1.0, 1.0, 1.0);
        return keyColor * SceneLightAmbientMagnitude();
    }

    return SceneLightTintAtLOD(worldPos);
}

// Direction counterpart: masked-out tag -> the ambient/global direction, no local pull.
float2 SceneLightDirectionMaskedAtLOD(float2 worldPos, float excludeMask)
{
    return SceneLightTagInMaskAtLOD(worldPos, excludeMask)
        ? SceneLightDirection()
        : SceneLightDirectionAtLOD(worldPos);
}

#endif // LIGHT2D_SCENE_LIGHT_FIELD_INCLUDED
