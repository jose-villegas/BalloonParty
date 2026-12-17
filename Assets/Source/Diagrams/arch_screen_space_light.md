@page arch_screen_space_light Screen-Space Light (2D GI)

# Screen-Space Light (2D GI)

@dot
digraph ScreenSpaceLight {
    rankdir=TB;
    compound=true;
    node [shape=box, fontname="Helvetica", fontsize=10, style=filled, fillcolor=white];
    edge [fontname="Helvetica", fontsize=9];

    subgraph cluster_capture {
        label="Capture — time-paced, shared";
        style=filled;
        fillcolor="#dce8f5";

        MainCam  [label="Main Camera\n(orthographic, static)"];
        Capture  [label="SceneCapture\nchild camera, depth −1\nsolid-color clear, alpha 0\n+ auto mipmap generation"];
        CapTex   [label="_BL2D_SceneTex\n(low-res RT + mip chain)\nRGB = scene, A = coverage", fillcolor="#cfe0f0"];

        MainCam -> Capture [label="framing, bg color"];
        Capture -> CapTex  [label="renders\ncaptured layers"];
    }

    subgraph cluster_field {
        label="Scene Light Field (see @ref arch_light_field)";
        style=filled;
        fillcolor="#e0f0e8";

        FieldRT  [label="_BL2D_FieldTex\nR = local boost\nGB = direction weight\nA = light's tag", fillcolor="#cfe0f0"];
        Include  [label="LightField.cginc\nBL2D_DirectionAt(worldPos)\nBL2D_MagnitudeAt(worldPos)"];
        FlatFall [label="Field-OFF fallback\n→ flat _BL2D_MainDirection\n→ _BL2D_MainIntensity", style=dashed];

        FieldRT -> Include;
        FlatFall -> Include [style=dashed];
    }

    subgraph cluster_config {
        label="Configuration";
        style=filled;
        fillcolor="#f0e8f5";

        SO [label="BounceLightSettings\n(asset, assigned on\nthe components)"];
        SO -> Pass0 [label="march params", style=dotted];
        SO -> Overlay [label="shadow/bounce\nstrength", style=dotted];
    }

    subgraph cluster_smear {
        label="BounceGather.cginc — blit chain, runs at GatherDownscale";
        style=filled;
        fillcolor="#f5f5dc";

        Pass0 [label="Pass 0 — RSM-style multi-direction gather (downscaled res)\nSHADOW: 8-tap toward-light march\n(single direction, _ShadowMipSpread penumbra)\nbranched off when ownCoverage >= 0.999\nBOUNCE: 4 directions × 8 taps\n(0°/90°/180°/270° around field dir)\n_SecondaryWeight modulates non-primary"];
        Pass1 [label="Pass 1 — 3×3 box soften (downscaled res, doubles as upsample)"];

        Pass0 -> Pass1;
    }

    LightTex [label="_LightTex (light buffer)\nRGB = multi-dir bounce color\nA = shadow amount", fillcolor="#cfe0f0"];

    subgraph cluster_overlay {
        label="Composite — fullscreen, magnitude-coupled";
        style=filled;
        fillcolor="#e8f5dc";

        Overlay  [label="BounceOverlay.cginc\nbounce × abs(magnitude)\nshadow × relative(R / _MagnitudeRef)\ncolor = 0.5·lerp(white, shadowTint, shadow)\n+ (rgb − ambient)·bounce"];
        Quad     [label="Overlay quad\ncamera-fitted, layer TransparentFX\nSky / 32000, Blend DstColor SrcColor"];

        Overlay -> Quad [label="material"];
    }

    Frame [label="Framebuffer\n(tinted in place)", fillcolor="#ffe8cc"];

    CapTex   -> Pass0    [label="_MainTex\n(mip chain)"];
    Include  -> Pass0    [label="local direction\nper fragment\n(rotates all 4 dirs)", style=bold, color="#2266aa"];
    Include  -> Overlay  [label="local magnitude\nper fragment", style=bold, color="#2266aa"];
    Pass1    -> LightTex;
    LightTex -> Overlay  [label="_LightTex"];
    MainCam  -> Overlay  [label="_AmbientColor\n= camera bg", style=dashed];
    Quad     -> Frame    [label="2·src·dst\n(darken + brighten)"];

    Service [label="BounceLight2D\n(on Main Camera)\nowns blit chain + quad", fillcolor="#f5dce8"];
    Service -> Pass0   [label="drives", lhead=cluster_smear, style=dotted];
    Service -> Overlay [label="drives", style=dotted];
    Service -> Capture [label="Acquire/Release", style=dotted];

    Hooks [label="The game's two shaders\ndefine the hooks: where shadows land,\nwhat counts as neutral, how far it may brighten", fillcolor="#f5dce8"];
    Hooks -> Pass0   [style=dashed];
    Hooks -> Overlay [style=dashed];

    Driver [label="SceneCaptureDriver\n(graphics quality, night's\nshadow strength, pause)", fillcolor="#f5dce8"];
    Driver -> Capture [style=dashed];
    Driver -> Service [style=dashed];
}
@enddot

## What this diagram shows

A whole-screen fake of a global 2D directional light, now **field-aware** and **multi-directional**:
each fragment reads its local light direction from the scene light field (see @ref arch_light_field)
and gathers bounce color from 4 directions at 90° spacing around it — an RSM-style Virtual Point
Light gather in 2D. Shadow stays single-direction (toward the light) for correct directionality.
When the field is off, the shader falls back to the flat global direction — bit-identical to the
original single-direction march.

**Configuration** is the `BounceLightSettings` asset, assigned on the two components on the Main Camera. What changes while
the game runs (the graphics quality, the deeper shadows at night) `SceneCaptureDriver` (`Display/`) sets on them, and
the main light comes from `AmbientLight`. The settings are live-tunable in play mode.

**The game's part** is two short shader files, `Display/ScreenSpaceLightSmear.shader` and
`Display/ScreenSpaceLightOverlay.shader`. They define the hooks and include the rest
from the package [Bounce Light 2D](https://github.com/jose-villegas/bounce-light-2d), which holds everything on this page but those two files and the driver:
a shadow lands on clouds and on grass, the bounce is measured against the meadow on a ground level, and a balloon is
never lifted into the bloom.

**Capture** — `SceneCapture`
renders the captured layers into a low-res RT (with auto-generated mip chain) on a **time-paced
cadence**, clearing to a **solid color with alpha 0**. The mip chain enables cone-march sampling:
near taps read mip 0 (sharp), far taps read higher mips (averaged over wider area). Result:
`RGB` is the composited scene (sprites over the sky clear), `A` is a sprite-coverage mask. This
capture is shared — the Unbreakable chrome reflection is another consumer.

**Gather** (`BounceGather.cginc`, 2 blit passes, run at `GatherDownscale` below capture
resolution — the buffer is low-frequency, so it tolerates the drop; pass 1's soften doubles
as the upsample filter and the overlay samples it bilinearly):
- **Pass 0** — **RSM-style 4-direction VPL gather**. Shadow and bounce are decoupled:
  - *Shadow* (single direction): 8-tap march toward the light with `_ShadowMipSpread`
    penumbra — sharp at contact, soft at distance. Multiplied by `(1 − ownCoverage)` so
    casters don't self-shadow. The march is skipped (branched) when `ownCoverage >= 0.999`,
    since fragments deep inside a sprite would have the result zeroed anyway.
  - *Bounce* (4 directions): each direction is 8 taps with `_MipSpread` cone widening.
    The primary direction (down-light) has weight 1; three secondary directions (±90°, 180°)
    are scaled by `_SecondaryWeight` (0–1). Setting it to 0 collapses to the old
    single-direction march. All 4 directions rotate with the field's local direction, so
    a nearby point light bends the entire gather pattern around it.
- **Pass 1** is a 3×3 box blur that removes the march's directional streaks.

**Composite** (`BounceOverlay.cginc`): a camera-fitted quad on `TransparentFX`,
sorting `Sky`/32000 (above gameplay, below UI), drawn with `Blend DstColor SrcColor`
(= `2·src·dst`, neutral at 0.5, so it can darken *and* brighten). The bounce term scales
by the **absolute local magnitude** (field-off == global intensity). The shadow term scales
by the **relative magnitude** (`localR / _MagnitudeRef`) — field-off resolves to 1.0,
preserving authored shadow strength.

## Key design decisions & contracts

1. **Composite quad, not `OnRenderImage`.** A post effect would resolve the full frame
   — the same tile-GPU stall that `GrabPass` caused. The multiplicative quad needs no
   frame readback.
2. **Blit chain runs from `LateUpdate`, not a camera callback.** URP's RenderGraph
   rejects `Graphics.Blit` issued from inside render callbacks. `LateUpdate` runs outside
   the render loop entirely, reading the **previous** frame's capture (invisible at the
   time-paced capture cadence). It also only rebuilds when `SceneCapture.ContentVersion`
   has advanced (or targets were resized) — the chain is a pure function of the capture, so
   between refreshes it would just reproduce the last result. The version stamps at the
   *start* of the capture's own `LateUpdate` (last frame's `enabled` camera rendered last
   frame), so the signal is correct regardless of component execution order.
3. **The feedback loop is structurally impossible.** The overlay lives on
   `TransparentFX`, excluded from the capture mask — the capture always sees the *unlit*
   scene.
4. **Shadow is caster-masked.** `(1 − ownCoverage)` keeps the cast shadow on open
   ground.
5. **Shaders are serialized references on the settings asset, not `Shader.Find`.** Device builds
   strip name-only shader lookups; `Shader.Find` is an editor-only fallback.
6. **Per-fragment field direction.** Each fragment reads its own local light direction
   from the field — nearby lights bend the GI around them. Field-off returns the flat
   global everywhere.
7. **Multi-direction bounce (RSM-style).** 4 cone marches at 90° spacing gather indirect
   color from all quadrants. `_SecondaryWeight = 0` collapses to single-direction.
8. **Shadow mip penumbra.** `_ShadowMipSpread` (steeper than bounce spread) gives
   distance-dependent penumbra: sharp contact shadows, soft far from the caster.
9. **Nothing of the game in it.** The components hold no tuning of their own and inject nothing: the settings are an
   asset, and the game sets the rest on them as plain values.

## Deliberately not built

Balloons *receiving* GI shadows. Coverage alone can't separate a caster's own body from
another caster stacked in front of it, so the mask that stops self-shadowing also stops
casters from being shadowed by others. Per-balloon drop-shadows are covered by the baked
shadows (`SpriteShadowBaker`); the GI handles large-scale occlusion from bushes and
clusters.

## In-editor setup

1. `BounceLight2D` sits on the **Main Camera**, beside `SceneCapture`;
   the gather/overlay shader refs are on the `BounceLightSettings` asset.
2. The capture mask includes what should cast and bounce (Grid, Balloons, …) and the ground, whose shaders
   write no alpha, so it lends its colour and casts nothing. `TransparentFX`, the overlay's own layer, is left out.
3. All knobs on the asset tune live in play mode; disable the
   service component to A/B. Its inspector previews the bounce (RGB) and shadow (A)
   buffers.

## Cost

Two blits at `GatherDownscale` below capture resolution per *unique* capture (the chain
skips entirely between `ContentVersion` advances) + one fullscreen alpha-blended quad
with a single low-res fetch every frame. Pass 0's tap count is quality-gated
(`BL2D_LOW_QUALITY`, mobile-only): desktop runs the full 4×8 + 8 + 1 = 41 fetches per
pixel (minus the skipped shadow march on sprite-covered fragments); mobile drops to 2
bounce directions and 5 taps per direction (2×5 + 5 + 1 = 16 fetches, a 61% cut). At the
default downscale of 2 the fragment count is also a quarter of the capture's — trivial on
mobile at the time-paced cadence.
