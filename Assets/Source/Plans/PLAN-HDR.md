@page plan_hdr HDR Rendering

# HDR rendering — where the range goes, and how to switch it on

> Turn on HDR rendering in the URP pipeline and use the range where the game already wants it:
> pops of light on lit surfaces, glitter, shine and specular sweeps, item glows, the level-up.
> Written 2026-11-10 from an audit of the pipeline assets, the runtime render targets, every
> shader under `Assets/Shaders/BalloonParty/` and every material under `Assets/Materials/`.
> **Nothing is switched yet.** The decisions taken after the audit are at the end.
>
> This plan replaces the HDR part (Wave B) of @ref plan_hdr_color_pipeline. That plan made the
> switch to Linear colour space a prerequisite, because it read URP as refusing HDR colour
> grading in Gamma space. URP 17.6's source says otherwise (see *Gamma colour space* below),
> so HDR can ship first and Linear stays a separate, later choice.

---

## What HDR buys this game

Today every colour is clamped to 0–1 when it is written to the screen buffer. Three kinds of
content lose something to that clamp:

1. **Light that is already brighter than 1.** The scene-light field adds up to
   `AccumulationCeiling` (3) on top of the ambient light (about 1) around a pop or an item, so
   `SceneLightTintAt()` reaches about 4×. Every shader that multiplies a surface by it clips
   the middle of the pop to flat white. The water shader eases it by hand
   (`light /= 1 + max(light - 1, 0) * 0.7`) because the pale water clipped worst.
2. **Additive highlights on a bright base.** A shine band, a glint or a glitter speck added to
   a sprite that is already near white clips at once, so the highlight has no core.
3. **Darkening after brightening.** The screen-space light overlay multiplies the finished
   frame (`Blend DstColor SrcColor`). A shadow that falls across a clipped white pop darkens
   the clipped value, not the real one.

HDR keeps those values above 1 until the end of the frame. **On a normal (SDR) phone screen,
range above 1 only becomes visible through something that reads it**: a tonemapper that rolls
it off smoothly instead of clipping, bloom that spreads it into a glow, or a darkening pass
that brings it back into range. HDR with post-processing off costs a full-screen copy each frame
and shows nothing, so this plan always pairs HDR with post-processing.

---

## The pipeline today (verified 2026-11-10)

| Piece | State | What HDR changes |
|---|---|---|
| `Assets/Settings/URP/GameURP.asset` | `m_SupportsHDR: 0`, `m_HDRColorBufferPrecision: 0` (32-bit), `m_ColorGradingMode: 0` (LDR), LUT size 32, MSAA off, render scale 1, `m_UseFastSRGBLinearConversion: 0` | The switch itself: Supports HDR on, precision, grading mode HDR. Editor-only edit. |
| `GameURP_Renderer` | URP **2D Renderer** (`Renderer2DData`), no renderer features, `m_UseNativeRenderPass: 0`. No `Light2D` in any scene or prefab, so `m_HDREmulationScale` does nothing. | Nothing to change on the renderer. An On-Tile Post Processing feature is an option (see *Cost and trade-offs*). |
| Colour space | **Gamma** (`m_ActiveColorSpace: 0`) | HDR works in Gamma; see *Gamma colour space* below for what that means for thresholds and precision. |
| `Assets/Prefabs/Game/Main Camera.prefab` | Orthographic, size 4.75. `m_HDR: 1` (the camera already allows HDR; the pipeline has it off). `m_RenderPostProcessing: 0`, dithering off, `m_AllowHDROutput: 1` (but the player has HDR display support off: `allowHDRDisplaySupport: 0`). | Post-processing must stay on all the time (today `ScenarioGradeView` turns it on only while a grade is active). Dithering on. |
| Graphics APIs | Android: Vulkan, then OpenGL ES 3 (min SDK 26). iOS: Metal (iOS 15). Windows: D3D11/D3D12. WebGL: automatic (WebGL 2). | Format fallback per device is automatic; see *Platforms* below. |
| UI canvases | `GameCanvas` and `LauncherCanvas` are **Screen Space – Camera**; `CanvasCameraBinder` binds them to the main camera. Score, hearts, shields, level and popup canvases are World Space. | **All UI goes through the camera's post-processing**: the scenario grade already reaches it, and a tonemapper or bloom would too. |

### Offscreen cameras and render targets

URP gives an offscreen camera the format of its target texture
(`UniversalRenderPipelineCore.CreateBackbufferInfo`: `format = camera.targetTexture.graphicsFormat`),
so turning HDR on in the pipeline does **not** change any of these. Plain blits never go through
the pipeline at all.

| Target | Owner | Format | What its alpha holds | Under HDR |
|---|---|---|---|---|
| `SceneCapture` (camera) | `SceneCapture` (the light package's) | ARGB32 + 24-bit depth, mips | Sprite coverage, read by the screen-space light | Unchanged; post stays off. Set `allowHDR = false` on the camera anyway, so nothing depends on that inheritance. An `ARGBHalf` capture would let the chrome balloon reflect a pop's real brightness (Phase 4). `B10G11R11` is ruled out: no alpha. |
| Light buffers (blits) | `BounceLight2D` (the light package's) | ARGB32 | Shadow amount | Unchanged. |
| Bush branch and leaf bakes (cameras, editor) | `Editor/Bush/BushBranchBaker`, `BushLeafBaker` | ARGB32 + depth | Leaf/branch coverage | Unchanged. Set `allowHDR = false` for the same reason. |
| Shadow bakes, sprite combiner (blits, editor) | `Editor/ShadowBake/*`, `Editor/SpriteCombine/*` | ARGB32 | Coverage | Unchanged. |
| Water caustics | `Scenario/View/WaterCausticBuffer` | R8, mips | — | Unchanged (a light mask, 0–1). |
| Water ripples | `Scenario/View/WaterRippleBuffer` | ARGBHalf | Simulation state | Unchanged (data, not colour). |
| Grass wake | `Scenario/View/GrassWakeBuffer` | ARGBHalf | Simulation state | Unchanged. |
| Scene-light field | `LightFieldTextures` (the light package's) | ARGBHalf (ARGB32 fallback) | Palette index of the local light | Unchanged. **This is already HDR data**: R holds the local boost, up to 3. A second, smaller RT, the light-colour map (`ColorTexture`, ARGB32), holds palette colours and shares in 0..1: not HDR data, left as is. |
| Disturbance field | `Shared/Disturbance/DisturbanceFieldResources` | ARGBHalf (ARGB32 fallback) | Data | Unchanged. |
| Smoke field | `Scenario/SmokeFieldResources` | ARGBHalf (ARGB32 fallback) | Smoke opacity | Unchanged. |
| Background (cloud) field | `Scenario/BackgroundFieldService` | RG16 (ARGB32 fallback) | — | Unchanged. |

The only render target HDR changes is the main camera's own colour buffer.

---

## Where the range goes — the asset sweep

Ranked by visual payoff against risk. "Clips today" names the line or value that is lost.
Shaders are under `Assets/Shaders/BalloonParty/`, materials under `Assets/Materials/`.

### Tier 1 — large payoff, little or no new authoring

| # | Effect | Clips today | Payoff | Risk |
|---|---|---|---|---|
| 1 | **Pops and item lights on lit surfaces**: `SceneLightTintAt()` / `SceneLightTintAtLOD()` (`Include/SceneLight.cginc`) multiplied into `Balloon/RainbowBalloon`, `Scenario/Ground`, `Scenario/GrassBlades`, `Sprite/SpriteDiffuse`, `Sprite/SpriteLightDriven` (glints), `Scenario/Water` | The field already reaches about 4× (ambient + boost up to `AccumulationCeiling` 3, soft-clamped in `Display/SceneLightAccumulate`); the buffer clips the centre of every pop to white. `Water.shader:349` eases it by hand. | High. Pops get a hot core that keeps its palette colour instead of a white disc, on every surface at once, with no shader change. | Low. Remove the water's hand-made ease once a tonemapper is in, or the water rolls off twice and reads dull next to the meadow. |
| 2 | **Glitter**: `Include/Glitter.cginc` through `Sprite/SpriteGlitter`, `Sprite/SpriteGlitterSwirl`, `Display/TraceGlitterLine`, and the glitter layer in `Balloon/RainbowBalloon` | The speck colour is already `[HDR]`. Some materials were authored to overdrive the clip, so they look right only *because* it clips: `Items/AppearGlitter` 16 × brightness 3, `UI/NightGlitterLevelCounter` 16 × 3, `Items/PickupInSightGlitter` (191, 74, 53) × 1.25, `Items/Laser/LaserGlitter` (1.09, 0, 0) × 3, `Balloon/UnbreakableFormationGlitter` 1.5 × 2.5. | High. These are the effect HDR and bloom were made for: tiny additive specks. | **Medium.** Under bloom the overdriven materials flare huge (48× and 240× before bloom's own intensity). Re-author them to a sane peak (about 2–8) in the same step that turns bloom on; Bloom's `clamp` is the backstop. `NightGlitterLevelCounter` is UI. |
| 3 | **Shine sweeps and specular**: `Sprite/SpriteShine`, `Sprite/SpriteShineShadow`, the shine in `Balloon/RainbowBalloon`, `Balloon/UnbreakableBalloon` (specular streak, rim, rim sweep, `_DeflectFlash`), `Balloon/UnbreakableBalloonRim`, `Paint/PaintBlob`'s specular, `Particle/SpecularDrop`, the water's glints (`color += _HighlightColor.rgb * glint`) | Each is added onto a base that is often already near white. Metal colours on the unbreakable materials are authored just above 1 (`_MetalTopColor` 1.05, `_MetalCenterColor` 1.10). | Medium–high. Highlights get a core; the chrome balloon reads as metal rather than grey-white. | Low. Additive terms stay the same; only what happens above 1 changes. |

### Tier 2 — good payoff, needs authoring or a small shader change

| # | Effect | Clips today | Payoff | Risk |
|---|---|---|---|---|
| 4 | **Item and projectile glows**: `Display/PierceConeSpiral` (`Items/Snipe/Snipe` has `_Color` 2), `Display/EMShieldField` glow, `Scenario/WallNet` (`[HDR]` net colours: 1.4–1.7 default, `_DisturbedColor` (2.12, 3.23, 3.69) in `Scenario/WallNet.mat`) | Already authored above 1, so already clipping. | Medium. The net's disturbed flash and the snipe cone become real glows. | **Medium.** These change look the most visibly the day HDR goes on, because their authored values above 1 stop clipping. Check each against the Phase 0 baselines. |
| 5 | **Additive particles**: bomb sparks, lightning sparks, score-trail sparks (built-in `Mobile/Particles/Additive`), and the alpha-blended pop, shield and lightning-line particles (`Mobile/Particles/Alpha Blended`), `Particle/LightResponsive` | Sprite, particle, trail and line colours reach the shader as 8-bit vertex colours, so a single particle can't exceed 1; only overlapping additive particles stack above it. `LightResponsive` also `saturate()`s its light factor, so night dims it but a pop can't brighten it. | Medium. Dense bursts get a hot centre. | Low for stacking (free). Per-particle brightness above 1 needs an `[HDR]` intensity on the material: add `[HDR] _Color` (or an `_Intensity`) to `LightResponsive`, and move the built-in mobile particle materials that should glow onto it. |
| 6 | **Level-up cinematic** (the score trails and the level-up canvases draw on the HUD overlay camera, post off, so neither the tonemapper nor bloom reaches them; a showcase needs its burst on a game layer): score trails (`UI/ScoreTrail` on `Sprite/SpriteShadow`, `UI/TrailMaterial_ScoreTrail` additive), the flying orbs, `UI/ShineLevelUpFill`, `UI/PSMaterial_LevelUpFill`, `UI/LevelUpRays` (`PicoTanks/UI/Rays`, an imported shader) | The fill shine and trails are additive on bright UI. | High as a **showcase**: the moment the player is meant to feel rewarded. | Medium. Mostly on the Screen Space – Camera canvas, so it shares the UI's tonemapping question. Fragile area (the trail path); look-only changes, no timing changes. |
| 7 | **Screen-space light overlay**: `Display/ScreenSpaceLightOverlay` (`Blend DstColor SrcColor`, 0.5 is neutral) | A shadow over a clipped pop darkens white, not the pop; bounce above 0.5 brightens and clips. | Medium, mostly correctness: shadows keep the ratio over bright light. | Low. Re-check `_BounceStrength` against the HDR frame; the bounce now lifts values above 1 instead of clipping. |
| 8 | **`fixed` precision on paths that carry values above 1** | 42 shaders under `Assets/Shaders/BalloonParty/` have a `fixed4` fragment function. Vulkan and Metal compile `fixed` at half precision, but OpenGL ES may use `lowp`, which only has to reach ±2, so values above 2 can clip inside the shader on GL devices even with an HDR buffer. | Enables 1–6 on the OpenGL ES fallback. | Low. Change to `half` only on the paths that carry range (glitter, shine, the unbreakable, rainbow, `SpriteDiffuse`, `SpriteLightDriven`, `EMShieldField`, `PierceConeSpiral`, `TraceGlitterLine`, `WallNet`, `SpriteShine*`). A blanket conversion is churn. |

### Tier 3 — leave alone, or watch for damage

| Effect | Why |
|---|---|
| **UI and the heads-up text** (`Text/PencilText`, TMP SDF fonts, every canvas) | Must look exactly as now. They draw on the HUD overlay camera, after post-processing, so neither the tonemapper nor bloom touches them. |
| **Soft gradients**: `Display/SkyScatter`, `Scenario/GroundMist`, `Scenario/BackgroundCloud`, `Grid/PuffCloud`, `Scenario/SmokeTrailDisplay`, the camera clear colour | Nothing above 1 to gain. These are where the 32-bit format bands first; see *Format* below. |
| **Data shaders**: scene-light field passes, disturbance, smoke, water ripple and caustics, grass wake, background density | Not colour. |
| **Editor bake shaders** (`Grid/Editor/*`) | Render to their own ARGB32 targets; unaffected. |

---

## Cost and trade-offs

### Format

URP picks the camera colour format in `MakeRenderTextureGraphicsFormat`: `B10G11R11` (32-bit)
when the precision is 32-bit and the device can blend into it, else `R16G16B16A16` (64-bit)
when it can blend into that, else whatever the device calls its HDR default (possibly
8-bit, so effectively LDR). The fallback is automatic.

| | `B10G11R11` (32-bit) | `R16G16B16A16` (64-bit) |
|---|---|---|
| Bandwidth | Same as today's RGBA8 | Twice: each full-screen read or write of the colour buffer costs double, which matters on a fill-rate-bound tile GPU |
| Alpha | None (fine for the main camera; the game reads no alpha from it) | Yes |
| Precision | Floats with 6-bit (R, G) and 5-bit (B) mantissas. Between 0.5 and 1 the steps are 1/128 (R, G) and 1/64 (B), against 1/255 today. | 10-bit mantissa: finer than today everywhere |
| Range | 0 to about 65000, no negatives | ±65504 |

Because the game renders in **Gamma**, the buffer holds gamma-encoded values, and the bright
half of every gradient is exactly where `B10G11R11` is coarsest. The sky's clear colour has blue
at 0.92, so the sky, the mist and the water are the first places to band. Camera dithering
(on with post) hides most of it.

### Fixed cost of HDR

- HDR forces an intermediate colour target and a final pass to the screen every frame.
- Post-processing must be on all the time: without it the HDR buffer is copied out and clipped
  with no dithering. With it, URP runs its uber post pass (grading, tonemapping, dithering, and
  bloom's composite if bloom is on): one full-screen read and write. Since Phase 1 it runs every
  frame (before it, only while `ScenarioGradeView` held post-processing on).
- The HUD overlay camera (Phase 1 item 3b) stops post-processing from writing straight to the
  screen: the base camera post-processes into an intermediate, the HUD draws over it, and a final
  copy goes to the screen. One more full-screen copy per frame.
- Measure this "empty post" cost, with the HUD camera, on device first (Phase 1). It is the go/no-go number for the
  whole plan, against the 8.33 ms frame budget at 120 Hz (see @ref plan_performance_recovery).

### Bloom

URP 17.6's Bloom has the mobile knobs: `filter` (Gaussian, **Dual**, **Kawase**), `downscale`
(Half, **Quarter**), `maxIterations` (2–8), `highQualityFiltering` (keep off), `threshold`,
`clamp`. A mobile starting point is Dual or Kawase, Quarter, 4 iterations, threshold above 1.
Bloom's down-and-up chain is the second-largest new cost after the post pass. It is also the
only way an SDR phone shows range above 1 as *glow* rather than just less clipping.

### On-tile post-processing

URP 17.6 ships an **On-Tile Post Processing** renderer feature (`OnTilePostProcessFeature`)
built for tile GPUs: grading LUT, tonemapping, vignette and film grain in one on-tile pass, **no
bloom**. If the decision is "tonemap without bloom", it is the cheap path. Untested on the 2D
renderer; check before relying on it.

### Platforms

- **Android, Vulkan** (primary): both formats are widely supported for rendering and blending.
- **Android, OpenGL ES 3** (fallback): float render targets need `EXT_color_buffer_float`;
  without it URP falls back to the HDR default, possibly LDR. `fixed` may run at `lowp` here
  (item 8).
- **iOS, Metal** (iOS 15, A9 and later): both formats supported.
- **WebGL 2** (the web demo): float render targets need `EXT_color_buffer_float`, which most
  desktop browsers have; the demo may fall back. Check it in the web build before shipping.
- HDR *display* output (HDR10 panels) is a different feature and stays out of scope.

### Gamma colour space

URP 17.6 handles HDR in Gamma: `UberPost.shader` converts sRGB to linear before grading and
tonemapping and back after (`#if UNITY_COLORSPACE_GAMMA`), and `Bloom.shader` squares on the way
in and takes the square root on the way out. Grading mode depends only on
`settings.supportsHDR` (`UniversalRenderPipeline.CreatePostProcessingData`), not on colour space.

What that means in practice:

- Every authored value above 1 is in **gamma units**. A stored 2.0 is about 5× in the linear
  units the tonemapper and bloom work in, so effects look hotter than URP's docs suggest.
  Tune thresholds and intensities by eye.
- Blending is still in gamma, as now: the look of every alpha and additive blend stays the same.
  That is what lets HDR ship without the art re-tune a Linear switch needs.
- Linear stays available as its own later step (@ref plan_hdr_color_pipeline Wave A). Doing it
  after HDR means re-tuning HDR values once more; doing it first means re-tuning every colour
  before getting any HDR payoff.

### What happens to the scenario grade

`ScenarioGradeView` drives one global Volume (Color Adjustments, White Balance, Shadows Midtones
Highlights) blended between the sky's and the surface's grade by `BackdropMix`. Today it runs
in **LDR grading mode**: the LUT grades the clamped 0–1 frame.

With HDR on, URP switches the LUT to **HDR grading mode**: the frame is encoded in a log curve
before the lookup, contrast pivots around mid-grey in a log space, white balance and
shadows/midtones/highlights act on the unclamped range, and the tonemapper runs inside the same
LUT. **The same `ScenarioGrade` numbers give a different picture**, so every grade (sky, meadow,
water) needs re-tuning after the switch. Two consequences:

- `Exposure` starts to mean something: a negative exposure now pulls highlights back from above
  1 instead of greying a clipped white.
- `ScenarioGradeView` must stop being the thing that turns post-processing on and off; under
  HDR post is always on, and the view only drives its Volume.

Tune the grades once, after the HDR decision. Tuning them in LDR now and again in HDR later is
double work.

---

## Phases

```mermaid
flowchart TD
    P0["Phase 0: prep that changes nothing on screen"]
    P1["Phase 1: switch the pipeline, in the Editor with the user"]
    Gate1{"Empty-post cost fits the frame budget on device?"}
    P2["Phase 2: the effects that glow, then the sweep"]
    P3["Phase 3: bloom on device"]
    Gate3{"Bloom fits the budget?"}
    P4["Phase 4: optional follow-ups"]
    Park["Park HDR, keep the Phase 0 prep"]
    P0 --> P1 --> Gate1
    Gate1 -- yes --> P2 --> P3 --> Gate3
    Gate1 -- no --> Park
    Gate3 -- yes --> P4
    Gate3 -- "no: cheaper bloom, or none" --> P4
```

### Phase 0 — prep that changes nothing on screen

| Task | Detail | Status |
|---|---|---|
| 0.1 Pin the offscreen cameras to LDR | `allowHDR = false` on the capture camera (`SceneCapture.CreateCaptureCamera`) and the two bush bake cameras. No visual change; removes the reliance on URP inheriting the target's format. | Done |
| 0.2 `fixed` → `half` on the paths that carry range | The shader list in item 8. No change on Vulkan or Metal. | Done: 13 shaders and `Include/Composite.cginc`, compiled for Vulkan, GLES3, Metal and D3D |
| 0.3 Baselines | Screenshots of each scenario (sky, meadow, water) at day and night, a busy pop frame, the level-up, a heads-up, plus a device profile. Reuse the `Baselines~` drill from @ref plan_hdr_color_pipeline. | Editor shots done, in `Baselines~/hdr-gamma-ldr/` with the capture scripts (`capture/`) to re-shoot the same states after the switch. The night pops on the meadow and the water already clip lit balloons to white. Open: the device profile |
| 0.4 An HDR view in the Render Maps window | An exposure slider and a "values above 1" highlight in `Editor/ChannelPreview`, so Phase 2 can see what it's doing. | Done: "Exposure (stops)" and "Mark > 1" |

### Phase 1 — switch the pipeline (Editor, with the user)

| Task | Status |
|---|---|
| 1. `GameURP.asset`: Supports HDR on; precision 32-bit; Color Grading Mode **HDR**; LUT 32. | Done |
| 2. Main camera: post-processing on, dithering on. | Done, on the `Main Camera` prefab (it lives in the app scope, so the launcher has it too) |
| 3. Tonemapping, with an exposure lift. `ScenarioGradeView` stops toggling post-processing. | Done. The base look is in the URP default volume profile (`Assets/DefaultVolumeProfile.asset`), not in the grade's volume, because the grade only exists in the game scope: **Neutral**, +0.35 stops, +15 contrast, +3 saturation. The grade's Color Adjustments add to the base's. ACES was tried first and dropped (findings below). **Since 2026-11-11** the Neutral curve is Khronos PBR Neutral, built into the grading LUT by the game's own shader, and the base is +15 contrast, −10 saturation (@ref plan_color_balance) |
| 3b. The HUD skips the tonemapper. | Done: a `HUD Camera` overlay in the main camera's stack, post-processing off, draws the UI, Launch and Trail layers (`Display/HudCamera`); `CanvasCameraBinder` binds the canvases to it. Costs one extra full-screen copy: measure it with item 4 |
| 4. Measure the empty-post cost on device. **Gate:** if it doesn't fit, park HDR (Phase 0 stays). | Open: needs a device |
| 5. Compare against the baselines. | Done in the Editor: `Baselines~/hdr-neutral/` holds the shipped look (same shots as `hdr-gamma-ldr/`, plus the level-up), `hdr-aces/` the ACES attempt, and each `tuning/` the look sweeps |
| 6. Re-tune the scenario grades in HDR grading mode. | Checked, no change: with the base above, every scenario's noon frame matches LDR within 0.004 mean luma and its night frame within 0.02. The meadow at night reads a little deeper and more saturated |

#### Findings from the Editor (2026-11-11)

Measured on identical frames (game frozen, only the look changed), by mean luma, mean saturation and
the share of clipped pixels, then by eye.

| Look | Noon (water) | Night (water) | Hues |
|---|---|---|---|
| LDR, today | luma 0.405, sat 0.48, 12% clipped | luma 0.331, sat 0.57 | reference |
| ACES +0.5 stops, +15 sat (committed) | 0.339, sat 0.67 | 0.271, sat 0.77 | red drifts to orange, green to yellow, blue pales |
| ACES +0.6 stops, +5 sat, −20 contrast | 0.358, sat 0.50 | 0.292, sat 0.62 | as above, flatter |
| Neutral +0.3 stops, +10 sat (HUD still tonemapped) | 0.405, sat 0.50, 0% clipped | 0.340, sat 0.60 | close to today |
| **Neutral +0.35 stops, +15 contrast, +3 sat (shipped, HUD on its own camera)** | **sky 0.604 vs 0.593, water 0.619 vs 0.615** | **sky 0.268 vs 0.263, water 0.232 vs 0.232** | close to today |

- **ACES can't match the night.** Its toe crushes the dark scenes. Lifting it far enough to match washes
  out the day, and every saturation boost that brings the balloons back overshoots at night. The day
  sky matches at +0.5 stops.
- **ACES moves the gameplay colours.** Red balloons drift toward orange, green toward yellow, and the
  blues pale. The plan's palette-identity check fails on red against orange.
- **Neutral matches today at noon and at night** with one setting, keeps the hues, and removes most of
  the clipping. Contrast evens out the day and the night: without it the day sat 5% under LDR and the
  night 9% over. Night saturation still runs a few points over LDR, the price of that contrast.
- **Every tonemapper greys the UI whites.** No curve maps 1.0 back to white: under Neutral a white
  button face came out 217 instead of 254. Fixed by drawing the HUD on its own overlay camera after
  post-processing (Phase 1 item 3b). Screen Space – Overlay canvases were the other option, but they
  would move the canvases' world positions that the score, heart and coin trails fly to.
- **Pops still bloom to white** next to the burst. Those effects are authored to reach white; the
  tonemapper only softens what goes above 1. That is Phase 2, item 1.
- **Capturing HDR.** The pipeline package's `capture game_view` renders the camera into an 8-bit texture,
  and URP gives an offscreen camera its target's format, so it cannot show HDR. Use
  `ScreenCapture.CaptureScreenshot` (the real Game view). The volume stack copies the default profile when it
  starts, so a script that edits that profile in Play mode must call `VolumeManager.instance.OnVolumeProfileChanged`.
  The `capture/` scripts in each baseline folder do both.

### Phase 2 — the effects that should glow

The user asked for the strong effects to stand out: "the lightning or lasers", and "the bullet
shield as it grows". So Phase 2 started with item 4 and 5's emitters rather than the sweep order,
and pulled bloom (Phase 3) forward with it. Without bloom, Neutral only maps values past 1 into the
last ~12% of display brightness: too little to read as a glow.

**Rule:** only emitters go past 1. Gameplay colours (balloons, the shot's palette colour, lit
surfaces) stay within 0–1 and keep their hue; the bloom threshold sits above white so they never
bloom.

| Task | Status |
|---|---|
| 2.1 `BalloonParty/Particle/Glow`: an unlit sprite/line/particle shader with a material-side `_HdrBoost`. Sprite, line and particle colours are 8-bit, so the material is the only way past 1. One name for the HDR multiplier everywhere, so later sweeps find every emitter by searching for it. | Done |
| 2.2 The lightning: `LineMaterial_Lightning` (`_HdrBoost` 3) and `LineMaterial_LightningGlow` (2.5) on Glow. `ChainLightningView._glowColorIntensity` back to 1 on the prefab: it scaled the sprite colour, which clips per channel and shifted the hue before the boost. | Done, values to confirm in the Editor |
| 2.3 The laser: `Beam` (2.5) and `BeamShine` (2) on Glow. `LaserGlitter` (3.27, red only) rides with it unchanged. | Done, values to confirm |
| 2.4 The shield: `EMShieldField` gets `_HdrBoost` on the **halo only**; `ProjectileShieldView` drives it from the shield count (`ShieldGlow.For`: 1 at one shield, `GlowPerShield` 0.35 more per shield, up to `MaxGlow` 2.5), ramped over the layer's reveal or dissolve. The field lines keep the palette colour: Neutral works per channel, so a scaled palette colour would drift (orange toward yellow, purple toward pink). | Done, values to confirm |
| 2.5 Bloom, pulled forward from Phase 3: the Bloom override in the URP default volume profile (`Assets/DefaultVolumeProfile.asset`), so the launcher has it too: threshold 1.4, intensity 0.8, scatter 0.6, clamp 16, Kawase, Quarter, 4 iterations. | Done; **the device cost is open** (the Phase 1 gate plus bloom's chain) |
| 2.6 Lit balloons stay under the threshold (one exception, the owner's, 2026-11-19: the warts of a meadow mushroom's cap shine past white at night and bloom, added after the cap to white; `PLAN-MeadowMushrooms.md`, *The warts glow at night*). A pop's or the shield's local light took the regular balloons to 3.7 (measured below), so they bloomed at 1.4. `SceneLightCapToWhite` (`Include/SceneLight.cginc`) scales a lit colour down, hue kept, until no channel passes 1. It runs in `SpriteDiffuse` (the balloon body, and the grid background sprite that shares it) and on `SpriteLightDriven`'s scene-light tint (the `Shine*` glints and `TintLaunch`; the shadows that share the flag are dark, so it changes nothing there). A lit balloon still brightens to its full colour, and its glint to white; neither blows out past it. | Done; checked in the Editor at night after the colour balance (2c855f036): after a pop, no regular balloon passes 1. Only the uncapped specials on the watch list do |
| 2.6b Item balloons glow (the user: "the HDR could make the balloons with items pop"). Every item visual is a variant of `PU_Base`, whose soft `Background` disc sits first in the sorting list, behind the icon. It becomes the core: the additive `ItemCoreGlow` (Glow, `_HdrBoost` 3) at 0.6 of the balloon's width, coloured by `ItemVisualView._coreGlow` with the balloon's colour at full alpha. The core reaches about 2.8 at night (self-luminous from about 1.7), the rim keeps the balloon's colour, and the halo stays inside the balloon, so neighbours don't change. A full-width core at 2.5 washed the whole balloon toward pastel and hid the icon. | Done; checked in the Editor, night and noon, one of each item |
| 2.6c The unbreakable's lights and the laser's aim lines (the user: "the unbreakable lights also need the hdr pp", "the laser aim lines could also be on hdr higher range"). The lights are the red core and glow under the unbreakable's metal shell (`UnbreakableMatIN`, the rim shader), seen through the centre hole and the gaps between the four shell pieces. `UnbreakableBalloonRim` gets `_HdrBoost` on the fill, 3, so the core goes from about 0.5 to about 1.5 and stays red (at 5 it turned pink-white); the rim's red edge already reached about 2. The shell and the formation swirl are not lights and are unchanged. `SightSmoke` gets `_HdrBoost` too, 3 on `LaserAim`. The pierce item ("hard to discern with the bloom") loses 2.6b's core, because its spiral is already a light at 2× and the core blurred it away. | Done; checked at night and at noon |
| 2.6e The unbreakable's blue lights in formation (the user: "blue centre as well"). The core sprites turn the palette's formation blue (0.15, 0.5, 1), which at 2.6c's boost of 3 reached only about 1.25 in blue against the red core's hotter red. `UnbreakableFormationLook` eases the cores' `_HdrBoost` from the material's 3 to `_coreFormationBoost` 4 with the blue, in the property block it already sets: the centre goes to about (0.39, 0.9, 1.6), glowing and still blue, a violet-leaning blue apart from the Blue balloon's azure. At 5 green passed 1 and the centre washed to lavender. The formation swirl (`UnbreakableFormationGlitter`) was already in HDR: its specks peak at about (0.58, 2, 4), so it is unchanged. | Done; checked in the Editor at night and at noon, a four-member formation |
| 2.7 Accidental bloomers: values above the threshold that aren't meant to glow (see below). | Checked in the Editor (below) |
| 2.6d The laser item's red centre dot (the user: "laser center red dot could also pop in the dynamic range"). `PU_Laser`'s `Parts (12)` moves to `LaserDotGlow` (Glow, alpha-blended, `_HdrBoost` 2), so the dot goes past white in red only and blooms red. Boost 1, 1.5 and 2 all kept it coral-red at noon and at night, 2 with the widest glow; the dot's centre is pinker over a purple or blue balloon, where the item core shows through its soft edge. | Done; checked at night and at noon with the overlay cap |
| 2.8 The overlay (item 7). At noon `ScreenSpaceLightOverlay` (2·src·dst) lifted lit pixels by up to about 1.5×, so about 20% of the frame passed the bloom start: plain balloons haloed and the frame hazed (106k pixels at half resolution with the overlay, 5k without). The overlay now caps its lift at `_MaxLift` (1.02) divided by the brightest a balloon is lit at that spot: the key light with the balloons' night re-grade, plus the local light, at most 1. At noon that is 1.02, so a white balloon stays under the bloom start; the cap is per channel, so a bounce's tint on a bright channel goes with it. At night the frame is darker and the cap is about 1.3, so a pop still colours its neighbours (a flat 1.02 took that away). Pixels past 1.02 at half resolution, uncapped → capped, at noon: meadow 134k → 18k, sky 74k → 11k, water 145k → 7k, a pop on the water 207k → 32k; what is left is the emitters, the rainbow balloons' swirl and glints on the water. At night at rest the cap changes nothing (4.5k either way). The orange bands at the top and bottom of the noon frames are the damage vignette, there with bloom off too. | Done; checked in the Editor at noon (meadow, sky, water) and at night (water) |
| 2.9 Pops on lit surfaces (item 1) beyond 2.6's balloon cap, shine and specular (item 3): the ground, water and special balloons on the watch list below. | Open |

**Where bloom lives.** In the default volume profile, beside the base look, so the launcher and the
game share it (decided 2026-11-11). Not on the scenario grade's Volume: it switches itself off with
the grade. URP keeps every component in the default profile, so Bloom was already there at
intensity 0; Phase 2 only set its values. A device gate, if the measurement needs one, would set
the stack's bloom intensity to 0 on weak devices.

**The threshold.** URP converts the threshold to linear, adds a soft knee of half of it, and in
Gamma colour space squares each pixel before comparing (`BloomPostProcessPass`, `Bloom.shader`).
So bloom picks pixels up from about half the linear threshold:

| Threshold | What blooms |
|---|---|
| 1.0 | 12.5% of pure white and about 7% of the 0.92 sky: the whole frame hazes |
| about 1.37 | Nothing at or below 1 |
| **1.4 (shipped)** | Starts at gamma 1.02, full from about 1.77 |

**Measured peaks** (2026-11-11, night meadow, level 8). The brightest channel, in gamma, read from the
camera's HDR target before post-processing, one layer at a time. The balloon numbers predate 2.6.

| Moment | Balloons layer | Items layer (lightning, laser) | Shot layer |
|---|---|---|---|
| 0.15 s after a pop | 3.67 (lit bodies near the burst) | 2.30 | 1.03 |
| The lightning | 2.48 | 2.97 | 0.97 |
| The laser | 2.79 | 2.00 | 0.98 |
| A shot with 5 shields | 3.31 (lit by the shield) | 2.12 | 1.80 (the halo) |

No threshold separates the two: lit balloons ran hotter than the effects. Raising the threshold past
them (about 5.2, so bloom starts near 3.8) and boosting the effects past that was the other option. It
was dropped because stacked pops (a lightning popping six at once) can still pass any fixed line, and
the ground already reached 4.4.

**Watch list** (values above 1 that predate this phase): `Items/PickupInSightGlitter` (speck colour
191.7, 74.4, 53.4: on screen while a pickup is in sight), `Items/AppearGlitter` (16 × 3, brief),
`Balloon/UnbreakableFormationGlitter` (1.5, always on the board), `Items/Snipe` (`_Color` 2 × its
`_Glow` 1.15, while aiming), `Scenario/WallNet`'s disturbed flash (2.1, 3.2, 3.7, a long shape), the
special balloons that 2.6 doesn't cap (the rainbow's glitter, the tough balloon, the unbreakable's
markers pass 1 even at rest), and the scene-light field's pops on the ground, water and bushes (up to
about 4.4). Bloom's `clamp` of 16 bounds any of them per pixel.

### Phase 3 — bloom on device

Bloom itself went in with Phase 2 (2.5). What's left is the device: measure the post pass, the HUD
camera's copy and bloom's chain together on the phone (open; ask the user before running anything
on it). Fallback ladder: fewer iterations → Dual instead of Kawase only if it's cheaper on the
device → bloom intensity 0 on weak devices → no bloom.

### Phase 4 — optional follow-ups

- An `ARGBHalf` scene capture so the chrome balloon reflects a pop's real brightness (alpha
  required, so not `B10G11R11`).
- Linear colour space (@ref plan_hdr_color_pipeline Wave A).
- HDR display output on HDR10 panels.

---

## Decisions (2026-11-10)

Taken by the user after this audit.

| Decision | Choice | Notes |
|---|---|---|
| Bloom | **Yes, gated** | Phase 3, after the switch. Dual or Kawase at quarter resolution, threshold above 1. Ships only if the device measurement fits the frame budget; otherwise follow the fallback ladder. |
| Tonemapper | ~~ACES~~ → **Neutral** (2026-11-11), → **Khronos PBR Neutral** the same day (@ref plan_color_balance: URP's Neutral took 25–30 % of the balloons' chroma and turned blue toward cyan) | ACES was chosen first; in the Editor it crushed the night and moved red balloons toward orange (Phase 1 findings), so the user switched to Neutral. The section below is kept for the record. |
| Format | **32-bit `B10G11R11` + dithering** | Move to 64-bit only if the sky, mist or water band visibly on device. |
| First effects | **Pops on lit surfaces, then glitter** (items 1 and 2) | The level-up (item 6) is the showcase once those read well. |

### What ACES meant for this plan (superseded by Neutral)

- **Phase 1 is a look change, not a silent switch.** ACES darkens the whole 0–1 range and adds
  contrast, and it shifts the hue of saturated colours. Expect an exposure lift on the global
  Volume, and check the balloon palette for identity: gameplay colours must stay easy to tell
  apart. The Phase 0 baselines are what this is judged against.
- **Grading runs in ACES colour spaces.** With ACES selected, URP does every grading operation in
  ACES spaces, so the scenario grades are re-tuned under ACES, in the same pass as the exposure
  lift.
- **No extra per-pixel cost against Neutral.** In HDR grading mode the tonemapper is baked into
  the grading LUT, so ACES and Neutral cost the same lookup per pixel.
- **The UI is tonemapped too.** The game and launcher canvases are Screen Space – Camera, and
  score, hearts and heads-ups are World Space, so all of them went through the post pass. This
  audit first said a separate UI camera could not escape it; that was wrong. URP 17 post-processes
  per camera in a stack, so an overlay camera with post off draws after the base camera's
  tonemapping. That is the fix that shipped (Phase 1 item 3b).
