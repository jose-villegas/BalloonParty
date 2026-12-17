@page arch_light_field Scene Light Field (2D Multi-Light)

# Scene Light Field (2D Multi-Light)

@dot
digraph SceneLightField {
    rankdir=TB;
    compound=true;
    node [shape=box, fontname="Helvetica", fontsize=10, style=filled, fillcolor=white];
    edge [fontname="Helvetica", fontsize=9];

    subgraph cluster_producers {
        label="Producers — game sources register lights";
        style=filled;
        fillcolor="#dce8f5";

        Projectile [label="ProjectileView\npoint light, tracks position\ncolor follows projectile"];
        Laser      [label="LaserItemHandler\n2× capsule/segment lights\n(H + V cross beams)"];
        Bomb       [label="BombItemHandler\npoint light at blast center\nradius ×3 blast"];
        Lightning  [label="LightningItemHandler\npoint light per chain node\n(on each jump)"];
        Cheat      [label="LightStampCheat\n(editor testing)"];
    }

    subgraph cluster_model {
        label="The light a caller owns";
        style=filled;
        fillcolor="#f5e8dc";

        Light [label="FieldLight (plain C#)\nPosition / EndPosition\nRadius / Intensity\nFalloffPower / Tint\n(Version counts changes)", fillcolor="#fff5e0"];
        Segment [label="FieldLight.Segment(start, end, …)\ncapsule / area light"];

        Light -> Segment [label="factory", style=dashed, dir=none];
    }

    subgraph cluster_service {
        label="LightField — ticked by SceneLightFieldDriver";
        style=filled;
        fillcolor="#f5f5dc";

        Registry [label="Lights that are on\nRegisterLight(FieldLight) → IDisposable\nFlash(…, seconds)\nClearLights()"];
        Dirty    [label="Has a light changed?\n(its Version since\nthe last drawing)"];
        Pipeline [label="2-pass pipeline\n(changed + cadence cap)"];

        Registry -> Dirty [label="compare"];
        Dirty -> Pipeline [label="trigger\nre-render"];
    }

    subgraph cluster_pipeline {
        label="Render pipeline — ping-pong over two ARGBHalf RTs";
        style=filled;
        fillcolor="#e8f5dc";

        Accumulate [label="Pass 1 — Accumulate\nfrom rest (R=0, GB=0.5, A=0)\nbatched ≤32 lights/blit\ncapsule falloff\nsoft-clamp R\ndominant tag → A\n+ second pass: colour map"];
        Gradient   [label="Pass 2 — Gradient\ngrad(R) central diff\nblend rest→localDir\nby saturate(R·response)"];

        Accumulate -> Gradient;
    }

    FieldRT [label="_BL2D_FieldTex (global RT)\nR = local boost\nGB = direction weight\nA = light's tag", fillcolor="#cfe0f0"];
    ColorRT [label="_BL2D_FieldColorTex (global RT)\nsmaller, ARGB32\nRGB = the lights' colours\nA = coloured share", fillcolor="#cfe0f0"];

    subgraph cluster_globals {
        label="Published globals";
        style=filled;
        fillcolor="#f0f0f0";

        Bounds  [label="_BL2D_FieldMin / Size\n(world-space rect)"];
        OnFlag  [label="_BL2D_FieldOn\n(0 until first render)"];
    }

    subgraph cluster_consumers {
        label="Consumers — sample once at anchor";
        style=filled;
        fillcolor="#f5dce8";

        Include [label="SceneLight.cginc\n(the package's functions\nby the game's names)\nSceneLightDirectionAt(worldPos)\nSceneLightMagnitudeAt(worldPos)\nSceneLightTintAt(worldPos)\nShadowLightFadeAt(worldPos)", fillcolor="#ffe8f5"];

        GI       [label="BounceLight2D\nper-fragment field direction\n+ magnitude coupling"];
        PuffCloud [label="PuffCloud.shader\n(per-pixel)"];
        PaintBlob [label="PaintBlob.shader\n(per-object VTF)"];
        Bodies   [label="World bodies\nTough / Soap / Rainbow\nUnbreakable / BushLeaf"];
        Sprites  [label="Sprite family\nShadow / Shine\nLightDriven / Diffuse"];
        Specks   [label="SpeckField.shader\n(per-speck VTF)"];
    }

    /* Producer → Model */
    Projectile -> Light [label="new FieldLight(…)"];
    Laser      -> Segment [label="FieldLight.Segment(…)"];
    Bomb       -> Light [label="new FieldLight(…)"];
    Lightning  -> Light [label="new FieldLight(…)"];
    Cheat      -> Light [label="new FieldLight(…)"];

    /* Model → Service */
    Light    -> Registry [label="RegisterLight\n→ IDisposable"];

    /* Service → Pipeline */
    Pipeline -> Accumulate [lhead=cluster_pipeline, style=dotted];

    /* Pipeline → Output */
    Gradient -> FieldRT;
    Accumulate -> ColorRT [label="second pass"];

    /* Output → Globals */
    FieldRT -> Bounds [style=dashed];
    FieldRT -> OnFlag [style=dashed];

    /* Globals → Include */
    FieldRT -> Include [label="texture sample"];
    ColorRT -> Include [label="colour\n(bilinear tap)"];
    Bounds  -> Include [style=dashed];
    OnFlag  -> Include [label="off-fallback\n(flat globals)", style=dashed];

    /* Include → Consumers */
    Include -> GI [label="direction\n+ magnitude"];
    Include -> PuffCloud;
    Include -> PaintBlob;
    Include -> Bodies;
    Include -> Sprites;
    Include -> Specks;

    /* Flat globals (rest / field-off) */
    SceneLightSettings [label="TimeOfDayService\n(through AmbientLight.Set)\n_BL2D_MainDirection\n_BL2D_MainColor\n_BL2D_MainIntensity", fillcolor="#dce8f5"];
    SceneLightSettings -> Include [label="flat fallback\n(field OFF)", style=dashed];
}
@enddot

## What this diagram shows

The **scene light field** — a screen/world-space RT that collapses N point/area lights into a
single per-position composite (direction + magnitude + colour) that every consumer samples once.
It is in the package [Bounce Light 2D](https://github.com/jose-villegas/bounce-light-2d), apart from the producers and `SceneLight.cginc`.
The architecture mirrors the disturbance field: a batched stamp pipeline producing a global RT,
shared coordinates, and a cginc include for consumers.

**Producers** are game sources that own a `FieldLight` and register it with the field.
Each light is a small C# object (`Position`/`EndPosition`/`Radius`/`Intensity`/`FalloffPower`/
`Tint`, a colour with an optional tag). Point lights have `EndPosition == Position` (disc falloff);
area lights set them apart (capsule — the laser cross is two of these). Registration is
`RegisterLight(FieldLight) → IDisposable`; disposing turns it off. No built-in decay — a fade is the
caller animating `Intensity`. `Flash` turns a light on for a time, for a caller that is gone before it ends.

**The field** (`LightField`, ticked once a frame by `SceneLightFieldDriver`) compares each registered
light's `Version` with the one it last drew. It draws only when a light has changed AND the cadence cap
(`FieldFrameInterval`, authored as "every N frames at 60 fps") has elapsed, so a light that moves every frame (a
tracked projectile) can't run the pipeline faster than that, whatever the display's refresh rate. An idle scene
(static lights, no movement) skips the pipeline entirely — the RT keeps its last, still-correct contents.

**The pipeline** (two blit passes over two ping-pong RTs):

1. **Accumulate** — starts over from rest (R=0, GB=0.5 neutral, A=0), which means "no local light": the ambient
   comes from the globals `TimeOfDayService` sets, not from the field. Batches up to 32 lights per blit. Each
   light is a capsule: falloff uses aspect-corrected distance to the segment `[start, end]`.
   R is soft-clamped
   (\f$ \mathit{MaxBoost}\cdot\big(1-e^{-\mathit{sum}/\mathit{MaxBoost}}\big) \f$); A writes
   the dominant light's tag (\f$ (\mathit{tag}+1)/16 \f$). A second pass
   of the same shader renders the **light-colour map** (`_BL2D_FieldColorTex`, `ARGB32`, the field's size
   divided by `ColorDownscale`): RGB = the lights' own colours blended by how much light each
   adds, times A; A = the share of the local light that has one.
2. **Gradient** — derives direction from `grad(R)` via central difference. Blends from rest GB
   toward the gradient direction by \f$ \mathrm{saturate}(\mathit{localR}\cdot \mathit{DirectionResponse}) \f$
   — presence-weighted, so flat regions keep the global direction and bright regions capture
   the local one.

**Consumers** read the field through `SceneLight.cginc` (`SceneLightDirectionAt`, `…MagnitudeAt`,
`…TintAt`, `ShadowLightFadeAt`). When `_BL2D_FieldOn < 0.5` (field off, edit mode, or no
field running) all helpers return the flat globals — bit-identical to the pre-field state. This
makes the field a strictly additive seam.

## Key design decisions

1. **Lights are state, not events.** Unlike the disturbance field (fire a stamp, it lingers/diffuses),
   a light is simply on or off. The caller owns the lifecycle — there is no decay in the field.
   A flash is a light with an end time.

2. **Direction is derived, not stamped.** The gradient pass computes direction from `grad(R)` —
   the heightfield-normal trick. This makes area lights trivial: authors paint brightness only
   (capsule stamps for beams) and every shape gets plausible directions automatically.

3. **The field is purely local.** R stores only the local boost above ambient; the ambient magnitude
   and direction come from the globals `TimeOfDayService` pushes, added by the include's helpers. This
   means ambient tweaks (day/night, fade-outs) never dirty the field and never re-render it.

4. **Colour from a filterable map, with an intensity-driven soft edge.** A tag can't
   be filtered, so colour lives in the separate light-colour map; `SceneLightTintAt` takes one bilinear
   tap of it and blends key→local by
   \f$ \mathrm{saturate}((R - \mathit{rest}) / \mathit{RAMP}) \f$ — the smooth bilinear R magnitude
   drives the colour edge. Overlapping coloured lights blend through their mix. The A tag is only for
   leaving lights out, which needs the dominant light's identity.

5. **Device-build safety.** The `Hidden/` shaders are serialized on the settings asset
   (`BounceLightSettings`). `Shader.Find` is an editor-only fallback — an unassigned slot
   breaks the field on device.

6. **Dirty-gated cost.** The pipeline is skipped entirely when nothing changed. An idle scene with
   static lights pays zero GPU cost per frame. The field's density (`TexelsPerUnit`) can be
   finer than the disturbance field's, because it's not drawn every frame.

7. **Cadence-capped, not just dirty-gated.** A light that dirties every tick (a tracked projectile)
   would otherwise re-render at the display's full refresh rate for identical visuals — 2× the GPU
   cost on a 120 Hz panel versus 60 Hz. `FieldFrameInterval` is authored as "every N frames at 60 fps"
   and reinterpreted as seconds, accumulated with unscaled time (mirroring `SceneCapture`'s
   capture cadence), decoupling render cost from display refresh. The very first render is exempt
   from the cap so consumers never sample an empty RT.

## Channel encoding

| Channel | Meaning | Rest value |
|---|---|---|
| **R** | Local light boost above ambient | `0` |
| **G/B** | 0.5-biased \f$ \mathit{weight}\cdot \mathit{localDir} \f$ (direction toward nearest local light) | `0.5` (neutral) |
| **A** | Dominant light's tag \f$ (\mathit{tag}+1)/16 \f$; 0 = none. Point-sampled, used only to leave lights out | `0` exactly |

The light-colour map `_BL2D_FieldColorTex` is a separate, smaller `ARGB32` RT: RGB = the lights'
blended colours times A, A = the share of the local light that has one. Consumers read the
colour from it as `keyColor * (1 - a) + rgb`.

## Current game sources

| Source | Light type | Count | Duration | Palette |
|---|---|---|---|---|
| **Projectile** | Point (disc) | 1 | Flight duration | Projectile colour (Sparks while colourless) |
| **Laser** | Capsule (segment) | 2 (H + V) | Effect duration | Source balloon colour |
| **Bomb** | Point (disc) | 1 | Effect duration | Source balloon colour |
| **Lightning** | Point (disc) | Per target | `PopLightSeconds` | Matched target colour |
| **Specks** | — (consumer only) | — | — | Per-appearance `LightMode` + `LightInfluence` |

## Relationship to the GI

`BounceLight2D` (the screen-space GI, see @ref arch_screen_space_light) is a
**field consumer**: its gather shader reads the local direction and magnitude per-fragment via
`LightField.cginc`. A local light bends the bleed and shadows around it; field-off it is a
single-direction march. The composite couples intensity: bounce scales by absolute R,
shadow scales by R relative to the owner's `Intensity` reference. See the updated GI diagram.

## See also

- @ref arch_screen_space_light — the GI composite that consumes this field
- [Bounce Light 2D's documentation](https://github.com/jose-villegas/bounce-light-2d/blob/main/Documentation~/index.md) — the lights, the shader functions, the textures
- `Display/README.md` — what the game gives it
