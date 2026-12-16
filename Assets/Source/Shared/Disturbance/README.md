@page disturbance_field Disturbance Field Service

# Disturbance Field Service

Shared screen-space disturbance field that any game system can stamp into. Puff clouds, bush leaves, the wall net, the speck field and the ground's grass (`Scenario/README.md`) sample it.

## Contents

| File | What it does |
|---|---|
| `DisturbanceFieldService` | Plain C# `IStartable` + `ITickable` + `IDisposable` — drives the simulation. Runs one diffusion blit per tick (spatial blur + reform toward equilibrium + wind advection + pressure fill + displacement decay), sets per-pass shader uniforms, and batches pending stamps (up to 32 per blit pass) via `DisturbanceStampBatched.shader`. Exposes `Stamp(StampSource, position, direction)` (resolves the source's `StampProfile`), a radius-scaled sibling overload, `StampCone()` (marches a series of stamps along a direction, e.g. the projectile's muzzle exit), and the explicit-parameter overload underneath that all of them funnel through — every overload takes a `paletteIndex` to tag the stamped region with a palette colour. Stamps that repel (positive strength) `Report()` to `ImpactEventBus` (in `Shared/`) for same-frame visual consumers like bush rustle — colour-only and attracting stamps, and any stamp passed `reportImpact: false`, don't. Pushes `_FieldBoundsMin`, `_FieldBoundsSize` as global shader properties so all consumers (cloud views, the speck field, future effects) read the field without per-instance setup. (`_DisturbanceTex` itself is republished as a global by `DisturbanceFieldResources` on each swap.) Delegates all GPU resource ownership to `DisturbanceFieldResources`. Registered as a singleton in `AppLifetimeScope` — the persistent app root, not the per-run `GameLifetimeScope` — so the field is alive (and pokeable) behind the launch screen too, not just once the Game scene loads |
| `DisturbanceFieldResources` | Plain C# — owns the GPU resources: the camera-sized `ARGBHalf` RT pair (density in R, displacement XY in GB) that ping-pongs as read/write, the diffusion + batched-stamp materials, and the `_STAMPS_ON` keyword. `BlitAndSwap()` blits read→write through a material, flips the buffers, and republishes the read texture as the global `_DisturbanceTex`. The service owns the shader-param IDs and per-pass uniforms; this just holds, blits, and flips. |
| `DisturbanceFieldCoordinates` | Plain C# — world ↔ field-UV geometry: derives the field's world-space bounds and texel dimensions from the camera framing (`GetOrthogonalSize()` × `TexelsPerUnit`), converts world positions (`WorldToUV`) and radii (`WorldRadiusToUV`) into the normalised UV space the stamp shaders expect |
| `LerpStampScheduler` | Plain C# — ramps `duration > 0` stamps into a sequence of instant sub-stamps (see "Lerp stamp lifecycle" below). Capped at `MaxLerpStamps`; the oldest ramp is evicted when full |

## Architecture

@dot
digraph DisturbanceField {
    rankdir=LR;
    compound=true;
    node [shape=box, fontname="Helvetica", fontsize=10, style=filled, fillcolor=white];
    edge [fontname="Helvetica", fontsize=9];

    subgraph cluster_config {
        label="Configuration";
        style=filled;
        fillcolor="#f5f5dc";
        Settings [label="DisturbanceFieldSettings
(ScriptableObject)"];
        Display  [label="GameDisplayConfiguration
(ScriptableObject)"];
    }

    subgraph cluster_callers {
        label="Stamp Callers";
        style=filled;
        fillcolor="#dce8f5";
        ProjView  [label="ProjectileView"];
        BallSpawn [label="BalloonFactory"];
        BallBal   [label="BalloonBalancer"];
        BallCtrl  [label="BalloonController"];
        BombH     [label="BombItemHandler"];
        LaserH    [label="LaserItemHandler"];
        PaintH    [label="PaintItemHandler"];
    }

    subgraph cluster_service {
        label="DisturbanceFieldService  (IStartable / ITickable / IDisposable) — drives the simulation";
        style=filled;
        fillcolor="#f0f0f0";

        StampEntry [label="Stamp(pos, radius, strength,
direction, duration)", shape=ellipse];
        Pending    [label="_pendingStamps
List<PendingStamp>"];
        Uniforms   [label="SetDiffusionUniforms()
wind / reform / displace", shape=ellipse];

        subgraph cluster_paths {
            label="Tick Routing (at most 1 blit per frame)";
            style=filled;
            fillcolor="#e0e8f0";
            Combined  [label="TickCombinedPass()
diffusion + stamps", shape=ellipse];
            StampOnly [label="FlushPendingStamps()
stamp-only", shape=ellipse];
            DiffOnly  [label="TickDiffusion()
diffusion-only", shape=ellipse];
        }
    }

    subgraph cluster_helpers {
        label="Extracted collaborators";
        style=filled;
        fillcolor="#e8f0e0";
        Lerp   [label="LerpStampScheduler
(_lerpScheduler)
ramps duration > 0 stamps
over several frames"];
        Coords [label="DisturbanceFieldCoordinates
(_coords)
WorldToUV, Bounds,
Width x Height"];
    }

    subgraph cluster_resources {
        label="DisturbanceFieldResources  (_resources) — owns the GPU state";
        style=filled;
        fillcolor="#e8e8e8";

        BlitSwap [label="BlitAndSwap(material)
Graphics.Blit read->write,
flip, republish texture", shape=ellipse];
        DiffMat  [label="diffusion material
(_STAMPS_ON keyword)", fillcolor="#ffe8cc"];
        StampMat [label="batched-stamp material", fillcolor="#ffe8cc"];
        FieldA   [label="_fieldA
R=density G=dispX B=dispY"];
        FieldB   [label="_fieldB
R=density G=dispX B=dispY"];
        PushTex  [label="_DisturbanceTex
(global, set each blit)", shape=ellipse];
    }

    subgraph cluster_globals {
        label="Global Shader Properties";
        style=filled;
        fillcolor="#e8f5dc";
        Bounds [label="_FieldBoundsMin
_FieldBoundsSize
(PushGlobalBounds)"];
    }

    subgraph cluster_consumers {
        label="Consumers";
        style=filled;
        fillcolor="#f5dce8";
        PuffCloud [label="PuffCloudView"];
        BushLeaf  [label="BushLeaf.shader
(_RATTLE_ON)"];
        Future    [label="Future effects
sampling _DisturbanceTex", style=dashed];
    }

    Settings -> StampEntry [lhead=cluster_service, label="tuning + shader refs"];
    Display  -> Coords     [label="ortho size -> RT bounds"];

    ProjView  -> StampEntry;
    BallSpawn -> StampEntry;
    BallBal   -> StampEntry;
    BallCtrl  -> StampEntry;
    BombH     -> StampEntry;
    LaserH    -> StampEntry;
    PaintH    -> StampEntry;

    StampEntry -> Pending [label="duration == 0"];
    StampEntry -> Lerp    [label="duration > 0"];
    Lerp -> StampEntry    [label="emits instant
stamps (delta slice)"];
    StampEntry -> Coords  [label="WorldToUV", style=dashed];

    Pending  -> Combined;
    Pending  -> StampOnly;
    Uniforms -> Combined [style=dashed];
    Uniforms -> DiffOnly [style=dashed];

    Combined  -> BlitSwap [label="material = diffusion (_STAMPS_ON)"];
    StampOnly -> BlitSwap [label="material = stamp"];
    DiffOnly  -> BlitSwap [label="material = diffusion"];

    BlitSwap -> FieldA [label="read -> write"];
    BlitSwap -> FieldB [label="swap"];
    BlitSwap -> PushTex;
    DiffMat  -> BlitSwap [style=invis];
    StampMat -> BlitSwap [style=invis];

    Coords -> Bounds [label="PushGlobalBounds()"];

    PushTex -> PuffCloud;
    PushTex -> BushLeaf;
    PushTex -> Future;
    Bounds  -> PuffCloud [style=dashed];
}
@enddot

## How it works

### RT layout

Two `RenderTexture` instances (`_fieldA`, `_fieldB`) ping-pong as read/write targets. Format is `ARGBHalf` where supported (falls back to `ARGB32` on hardware without half-float RT support), with equilibrium clear color `(0.5, 0.5, 0.5, 0)`:

- **R** = signed density — 0.5 is rest; a stamp with positive strength pushes it above 0.5 (repels), negative pulls it below (attracts)
- **G** = displacement X (0.5 = zero, biased ±0.5 range)
- **B** = displacement Y (0.5 = zero, biased ±0.5 range)
- **A** = palette-colour tag — encodes which registered colour last stamped this texel (`PaletteChannelEncoding.Encode(paletteIndex)`, uploaded as `_StampColorIndices`), decayed each diffusion tick by `_ColorDecay` (`DisturbanceFieldSettings.ColorTagDecay`). A `strength == 0` stamp ("colour-only") writes just this channel — a colour tag with no force

Resolution is derived from the camera's view (`IGameDisplayConfiguration.ViewSize()`) × `DisturbanceFieldSettings.TexelsPerUnit`.

### Stamp API

- **`Stamp(source, worldPos, direction, paletteIndex = -1, blast = default)`** — the overload most callers use: resolves the `StampProfile` configured for the `StampSource` (radius, strength, duration) and forwards to the explicit overload. `GetProfile(source)` is also exposed for callers that need to scale the profile themselves (e.g. `DisturbanceTweenExtensions.StampDisturbanceAlongPath`, and its position-based core `StampAlong` for a mover no tween drives, which gate on distance travelled — one stamp per `Spacing` (fallback `Radius`) of the target's scaled movement — rather than once per rendered frame, so along-path wake density is frame-rate independent).
- **`Stamp(source, worldPos, direction, radiusScale, paletteIndex = -1)`** — same profile resolution, with the resolved radius scaled by the caller (e.g. a heavier balloon's deflect stamping wider than a light one's).
- **`StampCone(source, origin, direction, paletteIndex = -1)`** — marches `Interval`-many stamps from `origin` along `direction` (spaced by `Spacing`, fallback `Radius`), the radius growing (`RadiusGrowth`) and the strength fading (`StrengthFalloff`) toward the tip — used for the projectile's muzzle-exit force. Only the first (muzzle) stamp reports impact.
- **`Stamp(worldPos, radius, strength, direction, duration = 0, paletteIndex = -1, reportImpact = true, blast = default)`** — the explicit overload every overload above funnels through. World coordinates are converted to field UV space internally. When `duration` is zero (default), the stamp is applied instantly — stamps accumulate in a pending list and are flushed in batches each frame. When `duration` is greater than zero, queues a lerp stamp that ramps from 0 to full strength over that many seconds, spreading the effect smoothly across multiple frames. Useful for pop bursts, bomb detonations, and paint splashes. `paletteIndex` (\f$\ge 0\f$) tags the stamped region with a palette colour in the A channel; a `strength == 0` stamp writes only that colour tag, with no force. Only stamps that repel (`strength > 0`) with `reportImpact: true` (the default) report to `ImpactEventBus` — colour-only stamps, attracting stamps, and constant emitters that opt out never do. `blast` (an `ImpactEventBus.Blast`: the radius an explosion clears, its strength with a bomb as 1, and its seconds) rides on that one report and changes nothing in the field: it is for consumers of the bus that an explosion throws aside, today the water, which digs a crater from it (`Scenario/README.md`, Water). The default is no blast, so every other stamp's report is what it always was, and the sub-stamps a ramped stamp is spread into report without it.
- **`ReportBlast(worldPos, blast)`** — reports a blast with no stamp of its own, as an impact of no radius, so nothing that reads an impact's reach (the bushes, the water's ordinary press) answers it. For each stretch of a piercing shot's wake (`Projectile/Controller/PierceWake`), two blasts a stretch, which the shot's own flight stamp can't carry. `StampShieldLoss` takes the same optional `blast` as `Stamp`: a lance's wall stamp carries the small blast that ends its wake.

### Diffusion tick

Runs at a configurable interval (`DiffusionTickInterval`). Each tick:
1. Semi-Lagrangian wind advection shifts the sample origin
2. Pressure gradient pushes density from high to low, filling holes directionally
3. Displacement channels decay toward 0.5 (neutral)
4. Density trends back toward 0.5, the signed-density rest (reform)

Wind direction is set dynamically from stamp directions (opposite to the disturbance velocity), smoothed and decaying — so the reform flows from behind the moving object.

### Lerp stamp lifecycle

When `Stamp()` is called with `duration > 0`, the stamp is queued on `LerpStampScheduler` (`_lerpScheduler`) instead of flushed immediately. Each diffusion tick the scheduler advances all active lerp stamps by the elapsed time, computes the normalized progress \f$t \in [0,1]\f$, and emits an instant `Stamp()` with \f$\text{strength} \times \text{delta}\f$ (only the new progress delta since last tick). The stamp radius also expands from `0.3×` to `1.0×` of the configured radius as `t` increases — this creates an expanding shockwave shape rather than a flat-radius pop. When \f$t \ge 1\f$, the stamp is removed. The pool is capped at `MaxLerpStamps` to bound memory; oldest stamps are evicted when the cap is exceeded.

### Combined pass

When a diffusion tick and pending stamps coincide in the same frame (the common case during gameplay), both operations are folded into **a single blit** via the `_STAMPS_ON` shader keyword on the diffusion shader. The diffusion fragment shader runs its normal 3×3 blur + reform + wind pipeline, then applies the stamp loop on top of the result — all in one draw call.

Three routing paths handle every frame:

| Condition | Path | Blits |
|---|---|---|
| Diffusion due + stamps pending (\f$\le 32\f$) | `TickCombinedPass` | **1** |
| Stamps pending, no diffusion | `FlushPendingStamps` | 1 per batch of 32 |
| Diffusion due, no stamps | `TickDiffusion` | 1 |
| Neither | (skip) | 0 |

When stamps exceed 32 in a frame (extremely rare — e.g. simultaneous bomb + laser + paint), the overflow is flushed as standalone stamp blits before the diffusion blit.

### Batched flush (stamp-only path)

On frames where stamps arrive but diffusion is not due, all instant stamps are flushed via the standalone `DisturbanceStampBatched` shader in batches of up to 32. Pre-allocated `Vector4[]` and `float[]` arrays (`_batchCenters`, `_batchRadii`, `_batchStrengths`, `_batchDirections`) avoid per-frame allocation. The shader receives the batch count via `_StampCount` and loops internally.

### World → UV conversion

`DisturbanceFieldCoordinates.WorldToUV` maps world-space positions to UV coordinates using the field bounds rect computed from the camera's view (`IGameDisplayConfiguration.ViewSize()`), at `Start()` and again whenever the screen changes shape, which starts the field over at rest. The field covers the full screen-space orthographic viewport. `WorldRadiusToUV` normalises radius against the average of bounds width and height so a world-unit radius is consistent regardless of aspect ratio.

## Consumers

| System | When it stamps | `StampSource` | Notes |
|---|---|---|---|
| `ProjectileView` | Each `FixedUpdate` in `MoveAndBounce()` | `Projectile` | Continuous wake through Puff clouds; `Duration` from config typically 0 for a sharp per-frame stamp |
| `ProjectileView` | Once, on the first free frame (muzzle exit) | `ProjectileFire` | Exit force as a cone: `Interval`-many stamps marched along the fire heading (spaced by `Spacing`, which sets the cone length), radius growing (`RadiusGrowth`) and strength fading (`StrengthFalloff`) toward the tip, tagged the reserved `Projectile` palette colour; specks seeded along the same line first; only the muzzle stamp reports impact |
| `BalloonFactory` | Distance-gated along the spawn path (`OnUpdate`, via `StampDisturbanceAlongPath`) | `BalloonPath` | One stamp per `Spacing`/`Radius` of travel, not per frame; spawn animations disturb clouds they pass through |
| `BalloonBalancer` | Distance-gated along the balance path (`OnUpdate`, via `StampDisturbanceAlongPath`) | `BalloonPath` | One stamp per `Spacing`/`Radius` of travel, not per frame; balance animations disturb clouds |
| `BalloonController` | On balloon pop | `BalloonPop` | Pop burst shockwave; `Duration > 0` creates an expanding shockwave shape |
| `RejectedBalloonEffect` | When an overflow balloon pops | `BalloonPop` | Same pop-burst profile |
| `BombItemHandler` | On detonation | `Bomb` | Large-radius burst; `Duration > 0` for smooth shockwave spread. Its impact report carries a blast over the kill radius (`BombSettings.ImpactStrength`, `ImpactSeconds`) |
| `NukeBlastView` (`Balloon/View/`) | When the nuke goes off | — | The strongest push on the field, explicit (`INukeBlastSettings.PushRadius`, `PushStrength`, ramped over `PushSeconds`). Its impact report carries a blast (`ImpactRadius`, `ImpactStrength`, `ImpactSeconds`). During the fuse it stamps the implosion, which attracts and so reports nothing |
| `LaserItemHandler` | Along each beam segment | `Laser` | Linear disturbance along beams |
| `PaintItemHandler` | On neighbor hit and splash landing | `Paint` | Splash disturbances |
| `RipeBubbleBurst` (`Balloon/Controller/`) | When a ripe bubble cluster popped by a hit ripples, `BurstSeconds` after the hit | `BubbleRipple` | A small bomb's pair. First a brief inward pull, an explicit stamp of the profile's radius times `IRipeBubbleSettings.BlastImplosionRadiusScale` and minus its strength times `BlastImplosionStrengthScale` over `BlastImplosionSeconds` (none at a strength scale of 0), then the profile's own outward shock, wider than the ripple's reach and ramped (`Duration > 0`) so it spreads |
| `RipeBubbleBurst` (`Balloon/Controller/`) | When a ripe cluster whose fuse ran out hands its bubbles out | `BubbleFoam` | A strong round press at the cluster's slot, wide enough to reach its six neighbours; `Duration > 0` so it spreads |
| `PierceDischargeEffects` (`Projectile/Controller/`) | When a piercing shot (a Snipe lance, a cruise pierce) shatters the toughs it plowed | `PierceDischarge` | A shockwave at the shattered line's centre. It carries no blast: on water the lance's wake and the wall stamp below make the effect |
| `ProjectileView` | When a shot meets a wall (`StampShieldLoss`) | `ProjectileImpact` | The wall punch, scaled by the shot's speed. For a lance whose charge ends at that wall (`PierceWake.WallBlast`) its impact report carries a small blast: on water, the crater that ends the wake |
| `ProjectileView` (through `PierceWake.Report`) | Each fixed step of a piercing shot's flight | — | No stamp: two blasts along the stretch flown, by `ReportBlast`. On water, the lance's wake |
| `SnipeWhirlwindView` (`Thrower/`) | Distance-gated down the Sharpshooter sky light's fall (`StampAlong`), then once where it lands | `SnipeSkyLight` | A downward wake, then a wider burst (radius scaled on the prefab) around the cannon |
| `DisturbanceStampCheat` | Mouse drag (debug only) | — | Direct explicit-parameter `Stamp()` call for testing |

Callers use the `Stamp(StampSource, …)` overload, which resolves the source's `StampProfile` (radius, strength, duration) inside the service; the tween extension scales the profile by the moving transform's size. Whether a given stamp becomes a lerp stamp or an instant stamp is purely a config decision — set `Duration > 0` in the SO to get an expanding shockwave, leave it at 0 for a sharp single-frame stamp.

## Configuration

All tuning lives on `DisturbanceFieldSettings` SO (in `Configuration/`). See `Configuration/README.md` for field details.

## Interactions

- **`PuffCloudView`** — reads `_DisturbanceTex`, `_FieldBoundsMin`, `_FieldBoundsSize` from global shader properties (set by the service each tick). Only pushes `_TimeOffset` per-instance via `MaterialPropertyBlock`. No direct reference to the service
- **`BushLeaf.shader`** — when `_RATTLE_ON` is enabled, the vertex shader samples `_DisturbanceTex` at each leaf's world position via `tex2Dlod`. Displacement vector is converted to angular rattle modulated by depth and a configurable damping curve. No C# wiring needed — reads the same global shader properties as PuffCloud
- **`AppLifetimeScope`** — registers the service as singleton with `AsImplementedInterfaces().AsSelf()`; `GameLifetimeScope` resolves it from this parent
- **`GameDisplayConfiguration`** — provides orthographic size for RT bounds computation
- **`DisturbanceFieldSettings`** — provides all tuning knobs and shader references

