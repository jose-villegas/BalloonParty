# 2D Light

The scene's light: the main light, the point and beam lights turned on near it, and the light that sprites bounce
onto each other. Two drawings, each a small texture:

- the **light field** (@ref arch_light_field) collects every light that is on into one texture of brightness and
  direction, with a second one for colour. A shader reads all of them with one or two samples, however many there are;
- the **bounce light** (@ref arch_screen_space_light) works out from a small copy of the scene what the sprites shade
  and tint round them, and lays it over the frame.

This folder is an assembly of its own (`BalloonParty.SceneLight`) that references only Unity and URP, and nothing of
the game, because it is to become a package for other projects (@ref plan_light_package). It takes what it needs as
plain values, so the code here can't use the game's helpers (`Log`, `QuadRendererBuilder`, ...) or be injected into.
What is `public` is what the game uses. The shaders are in `Assets/Shaders/BalloonParty/Light2D/`.

## Contents

| File | What it provides |
|---|---|
| `AmbientLight` | The main light, which falls everywhere: `Set(direction, color, intensity)` gives it to the shaders, and `Intensity` reads it back. In the game `TimeOfDayService` (`Shared/TimeOfDay/`) is the only caller of `Set` |
| `Light` | One light a caller owns: `Position`, `EndPosition`, `Radius`, `EndRadius`, `Intensity`, `FalloffPower`, `Tint`. Both ends in one place make a round light; set apart, or made with `Light.Segment(start, end, ...)`, they make a beam that fades from its axis to its sides, and tapers if the two radii differ. `Version` counts its changes |
| `LightTint` | A light's colour, and a tag from 0 to 15 that a shader can leave lights out by. The default has neither: a light in the main light's colour |
| `SceneLightFieldService` | Draws the field. `RegisterLight(light)` turns a light on until the returned registration is disposed, `Flash(...)` turns one on for a time, `ClearLights()` turns all off. `Tick(viewSize, deltaTime, unscaledDeltaTime)` once a frame does the work; `Dispose()` releases the textures and returns the shaders to the main light alone |
| `SceneLightFieldResources` | The field's textures and materials, and the passes between them |
| `LightFieldArea` | The rectangle of the world the field covers, its size in texels, and world positions and lengths in its UVs |
| `SceneCaptureService` | On the camera: a second camera that draws the chosen layers small, into `_SceneCaptureTex` (colour, with mipmaps, and how much of each pixel a sprite covers in the alpha). It draws only while something holds it (`Acquire`/`Release`), on its own timer; `ContentVersion` goes up with each new picture. A shader that wants to know roughly what the screen looks like reads this, not a `GrabPass`, which stalls a phone's GPU |
| `ScreenSpaceLightService` | On the camera, beside the capture: builds the bounce light's buffer after each capture, and carries the quad that lays it over the frame |
| `Light2DSettings` | How all three are drawn: densities, timing, limits, strengths, and the shaders. The game's asset is `Assets/Configuration/Light2DSettings.asset`, assigned on the Main Camera's two components and on the `GameLifetimeScope` |
| `Editor/` | The two components' inspectors, which show their textures in play mode |

### What the game gives it

| Value | Set by |
|---|---|
| The main light | `TimeOfDayService` (`Shared/TimeOfDay/`), through `AmbientLight.Set` |
| The world size the field covers, and the time passed | `SceneLightFieldDriver` (`Display/`). It passes the view at rest, not the live one: the level-up cinematic zooms, and another size builds the field again |
| `RefreshScale` and `ResolutionScale`, from the graphics quality | `SceneLightFieldDriver` and `SceneCaptureDriver` (`Display/`) |
| `ShadowStrengthScale`, the deeper shadows at night | `SceneCaptureDriver` |
| `Paused`, the profiling switch that stops the capture | `SceneCaptureDriver` |
| `SetRenderPhase`, so the timed effects draw on different frames | `EffectCadenceCoordinator` (`Shared/Cadence/`), through the two drivers |
| A light's colour from the palette, with the entry's index as its tag | `LightTintOf` / `LightTintAt` (`Shared/Extensions/PaletteLightExtensions`) |
| Where shadows land, what the bounce is measured against, how far it may brighten | The game's two shaders, through the hooks below |

## The field's channels

`_SceneLightTex`, half floats where the device has them:

| Channel | Meaning | With no light near |
|---|---|---|
| **R** | How much the lights add above the main one, with a soft ceiling. The main light isn't in it: the shader functions add it, so changing the main light never redraws the field | `0` |
| **G/B** | The direction toward the nearest light times how much it counts there, stored as \f$v \cdot 0.5 + 0.5\f$. The functions turn the main light's direction toward it by its length | `0.5` |
| **A** | The tag of the light that adds most, where that light is above 20% of its own peak: \f$(\text{tag}+1)/16\f$. A tag can't be filtered, so it is read at a texel's centre, and only to leave lights out | `0`, no tag |

`_SceneLightColorTex`, 8 bits a channel and smaller by `ColorDownscale`:

| Channel | Meaning |
|---|---|
| **RGB** | The lights' own colours, blended by how much light each adds there, times A |
| **A** | The share of the added light that has a colour of its own |

The colours have a texture of their own because a tag can't be blended and a colour can. A shader takes
`key * (1 - a) + rgb`: two coloured lights blend where they meet, and a light with no colour pulls toward the main
light's by its share.

The other globals: `_SceneLightFieldBoundsMin` / `_SceneLightFieldBoundsSize` (the rectangle of the world it covers),
`_SceneLightTexelSize` (for reading A at a texel's centre) and `_SceneLightFieldOn` (1 from the first drawing until
`Dispose`; while it is 0 every function gives the main light alone).

## Drawing the field

A drawing starts over, so nothing is left from the last one:

1. **Accumulate** (`SceneLightAccumulate`, up to 32 lights in one pass) writes R and A, with GB at no direction. Each
   light is a capsule: \f$\mathrm{pow}(\mathrm{saturate}(1 - \text{distance}/\text{radius}), \text{FalloffPower})\f$
   from the line between its ends, corrected for the field's aspect so a round light is round in the world. The sum is
   `_MaxBoost * (1 - exp(-sum / _MaxBoost))`, so lights on top of each other approach the ceiling and never pass it.
   Its second pass draws the colours.
2. **Gradient** (`SceneLightGradient`) works out the direction: the way R rises is the way to the light. It counts by
   `saturate(R * DirectionResponse)`, so it is nothing where no light falls. A beam gets its directions the same way
   as a round light, with nothing to author.

**When it draws.** Only when a light was turned on or off or has changed since the last drawing, and no more often than
`FieldFrameInterval` allows. That is written as "every Nth frame at 60 frames a second" and counted in seconds, so a
120 Hz screen costs no more; the time is unscaled, so lights still move during a freeze. A change the field's texels
can't show (less than half a texel) is skipped too. A still scene costs nothing.

**A light is on or off, and doesn't fade by itself.** The caller fades it by changing `Intensity`, or moves it with
`Position`. A flash ends on game time and is drawn at least once, however long the frame was. Lights past the 32nd (or
`MaxLights`) are left out, with one warning.

`Light` is also the name of one of Unity's classes: a file that uses both needs
`using Light = BalloonParty.Shared.SceneLight.Light;`.

## Reading the light in a shader

`Light2D/SceneLightField.cginc` has the functions. The game's shaders include `Include/SceneLight.cginc`, which adds
what only this game's surfaces need (the balloons' night re-grade, losing colour in the dark, the cap at white) and the
palette's names for two of the functions.

| Functions | Gives |
|---|---|
| `SceneLightDirection()`, `SceneLightTint()`, `ShadowLightFade()` | The main light alone |
| `SceneLightDirectionAt`, `SceneLightMagnitudeAt`, `SceneLightTintAt`, `ShadowLightFadeAt` (world position) | The main light with the lights near that point. `...LOD` versions work in a vertex shader |
| `SceneLightFlowAtLOD`, `SceneLightLocalFlowAtLOD` (world position, receiver radius) | A direction that isn't normalized: its length says how sure it is |
| The functions with a mask | The same, without the lights whose tag is in the mask, so a lamp can glow without lighting itself |

Use the flow for anything that turns or slides with the light. Where a light cancels the main one, or passes straight
over a sprite, the direction flips to the other side from one texel to the next, and a normalized one snaps round by
180 degrees. The flow shrinks to nothing there, so the shadow or shine fades through the middle. With a receiver radius
it averages the field over a small disc, so a light crossing a sprite turns it gradually.
`SpriteLightDriven.shader` works this way (`_ReceiverRadius`).

`SceneLightTintAt` blends from the main light's colour toward the lights' by how far the brightness there is above
rest, so a colour's edge is as soft as the light itself.

## The bounce light's shaders

`BounceGather.cginc` and `BounceOverlay.cginc` do the work, and `BounceGather.shader` and `BounceOverlay.shader` are
plain shaders made of them. A project that needs more writes its own short shader that defines any of three hooks
before the include, and assigns it in the settings:

| Hook | Says | The game's |
|---|---|---|
| `LIGHT2D_SHADOW_RECEIVED(worldPos)` | How much of a shadow lands there, 0 to 1 | On the clouds, and on the grass on a ground level (`Display/ScreenSpaceLightSmear.shader`) |
| `LIGHT2D_NEUTRAL_COLOR(worldPos, background)` | The colour the bounce is measured against: scenery that looks like it gets no tint | The sky, or the meadow on a ground level (`Display/ScreenSpaceLightOverlay.shader`) |
| `LIGHT2D_MAX_LIFT(magnitude)` | The most the overlay may multiply the frame by | Less where a balloon is lit brightly, so none is lifted into the bloom |

## Builds

A build leaves out a hidden shader that is only found by name, so `Light2DSettings` holds references to the four
shaders. Looking them up by name works only in the Editor.
