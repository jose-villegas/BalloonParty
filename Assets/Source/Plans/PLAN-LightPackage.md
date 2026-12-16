@page plan_light_package 2D Light Package

# 2D Light Package

Move the 2D lighting (the light field and the screen-space bounce light) out of the game into a Unity
package of its own, then finish that package to the standard the Unity Asset Store asks for.

**Status: planned, nothing built.** Working name *Bounce Light 2D*, package id
`com.baiyuandian.bouncelight2d`. The name has not been checked against the store or for trademarks.

Phases 1 and 2 are worth doing even if nothing is ever sold: the lighting gets a clean boundary, its own
tests, and can be used in Lunar Deploy. Phases 3 to 5 exist only for other people's games.

---

## What the product is

Two systems that work together (@ref arch_light_field, @ref arch_screen_space_light):

| Part | What it does |
|---|---|
| **Light field** | Up to 32 point and beam lights are drawn into one small texture holding brightness, direction and colour. Any shader reads all of them with one or two samples, however many lights there are. |
| **Bounce light** | A small copy of the scene is blurred along the light's direction. Nearby objects tint each other and cast soft shadows, and the result is laid over the frame with one blended quad. |

**Call it bounce light and soft shadows, not full global illumination.** The model is a sun high above a flat scene,
tilted slightly to one side:

- The tilt is fixed, so every shadow has the same short reach: one distance in the settings (0.65 world units in this
  game). Turning the sun turns the shadows but never lengthens them, so there is no low sun and no long evening
  shadow.
- An object only blocks or tints what lies within that reach. Nothing farther away counts, and nothing off screen.
- Light arrives from one direction plus the point and beam lights, not from the whole sky, so a corner doesn't darken
  because its view of the sky is blocked.
- Colour is gathered once. It does not travel around corners or through several bounces, which is what the
  radiance-cascade products on the store are built to do.

That suits a board or a top-down scene seen from above, and it is why the effect needs so few samples. It doesn't suit
a side-on cave lit by a torch, where walls must block light across the whole screen. The store requires the description
to disclose limitations (guideline 3.1.a), and a buyer expecting radiance cascades would ask for a refund. Version 1
keeps this model: the full sky and long shadows need a different technique, not a longer reach.

What it can honestly claim:

- no compute shaders, so no platform is ruled out by lacking them
- nothing is read back from the frame, which is what stalls phone GPUs
- lights give *direction* as well as brightness, so highlights and drop shadows on ordinary sprites turn
  toward them
- it has a low-cost mode (16 texture samples a pixel instead of 41) and skips work when nothing changed

**Its weak point is the scene copy**, which draws the captured layers a second time. With it switched off on the
Legion tablet, the main thread did about 23% less work (@ref plan_performance_recovery). "Fast on mobile" can't
be advertised until Phase 4 has numbers from a scene that isn't this game.

---

## What stands between the code and a package

### Ties to the game

| Today | In the package |
|---|---|
| VContainer injects the services and settings | Components on the camera, plus a plain C# API; the game's container registers that API |
| `Light` is made of UniRx reactive properties | Ordinary properties that mark the light changed |
| `Flash` waits with UniTask | The field ends flashes itself, on scaled time as now |
| Lights name a palette index; the game's 16 colours are a shader global | Each light has a colour, and an optional tag from 0 to 15 for shaders that ignore some lights. The game passes the palette colour and uses the index as the tag |
| Size comes from `IGameDisplayConfiguration` through the disturbance field's coordinates | Measured from the camera |
| `IGraphicsQuality` scales resolution and refresh | Two plain multipliers the game sets |
| The shaders include `Ground.cginc` and `BackgroundField.cginc`; the overlay caps brightness by the balloons' night colours | Hooks, below |
| One settings asset also holds the day cycle and the shield-flash curve | The package has its own settings; the rest stays in the game |
| `TimeOfDayService` pushes the ambient light | Stays in the game and calls the package's ambient API |

The store allows a UPM package to depend only on Unity's packages or others in the same product (5.2.c), so none
of the libraries above can remain.

**Shader hooks.** The gather and the overlay become include files with three optional macros: how much a spot
receives shadow, what colour counts as neutral there, and how far the overlay may brighten it. The package's own
shaders leave them at their defaults. The game keeps two short shader files that define them for clouds, the
meadow and the balloons, and assigns those in the settings, which already take shader references.

**The 42 shaders that read the light don't change.** `SceneLight.cginc` stays as a thin wrapper that includes the
package's library under the old function names, and keeps the game-only helpers (night re-grade, desaturation,
highlight ramps).

### Missing for other games

This game has one still camera and one colour setup. Most 2D games don't.

| Gap | Why | Fix |
|---|---|---|
| **A moving camera** | The field is a rectangle centred on the world origin, and the bounce light uses the previous frame's copy, so scrolling would slide the light off its objects | The field follows the camera in whole-texel steps. Each copy remembers the area it covers, with a margin, and the overlay samples it by world position, so a late copy still lines up |
| **Linear colour** | The game is in Gamma; new projects start in Linear | Create the textures for the active colour space, and tune defaults in both |
| **Same reach in both quality modes** | The step between samples assumes 8 of them, and the low-cost mode takes 5, so it reaches about two thirds as far (0.42 against 0.67 world units at this game's settings) | Set the step from the number of samples taken |
| **HDR glow** | The copy is 8-bit, so a light brighter than white bounces as white | An optional HDR copy, with coverage still in alpha |
| **Setup** | Layers, a sorting layer called *Sky*, shader references and a settings asset are all set by hand | One *Add to Camera* action that sets safe defaults and says what is wrong |
| **Edit mode** | The light shows only in play mode | Preview in the Scene and Game views |
| **Buyers' own shaders** | There is only the include file | Ready sprite and particle materials, and Shader Graph nodes |
| **Several cameras** | Everything is one set of globals | One lit camera at a time in version 1, stated in the description |

Version 1 supports URP and orthographic cameras only. Perspective cameras, the built-in pipeline and HDRP are out.

---

## Phases

Each phase ends with the per-phase review, and the owner signs off last.

### Phase 0: prove it works with a moving camera

The moving camera is the one problem that could sink the product, so it goes first, as a throwaway test project:
a scrolling tilemap, 20 sprites and 8 lights, in Linear colour.

- **Go** if light stays fixed to its objects while scrolling at 10 units a second and zooming, with no swimming or
  flicker at the edges, and the still picture is good enough to put on a store page.
- **No-go** for the store otherwise. Phases 1 and 2 remain worthwhile.

### Phase 1: cut the ties, inside the game

1. Add tests first. The time-of-day code has them, the field and the gather don't: batching, skipping unchanged
   frames, overflow past 32 lights, resizing, flashes ending.
2. Save reference pictures with `stage.py maps`: a day and a night sky, a meadow, a laser, and two coloured lights
   overlapping.
3. Replace each tie in the table, one commit each.

**Done when** the code to be moved references nothing else in the game, and the pictures differ from the references
no more than two captures of the same build differ from each other.

### Phase 2: move it out

1. Create the package repository with the usual layout: `Runtime`, `Editor`, `ShaderLibrary`, `Shaders`, `Tests`,
   `Samples~`, `Documentation~`.
2. Rename to the package's namespace and `_BL2D_` shader globals; the wrapper maps the old names.
3. The game takes the package by version tag, as it does the `com.sharedkit` ones.

**Done when** the game's tests pass, the pictures still match, and a tablet run costs the same as before.

### Phase 3: make it work for other games

Build the fixes in *Missing for other games*, in that order. The components:

| Component | Goes on | Job |
|---|---|---|
| `LightField2D` | the camera | owns the field and its settings |
| `BounceLight2D` | the camera | owns the scene copy, the gather and the overlay; optional |
| `FieldLight2D` | any object | a point or beam light |
| `AmbientLight2D` | anywhere | the main light's direction, colour and strength |

**Done when** a new URP 2D project goes from import to a lit, scrolling scene in under five minutes, following only
the manual.

### Phase 4: samples, manual, numbers

- Three samples with art made for them, all of which suit a high sun: a scrolling top-down village, a night garden, and a scene where every
  setting can be turned on and off. **No BalloonParty art, fonts or sounds.**
- An offline manual: setup, every setting, the shader functions, limitations, troubleshooting.
- Cost measured on the Pixel and the Legion with each part switched off, and published as measured.
- Run on Windows, Android and WebGL. iOS and consoles are listed as untested unless someone runs them.
- Tests on the oldest supported Unity (6000.3) and the newest, with Fast Enter Play Mode on.

### Phase 5: the store

The owner does the account steps: publisher profile, identity checks, payout details, agreements, and pressing
Submit. Everything else is prepared for them: package, description, pictures, video.

**Submit as a normal asset package first.** The newer UPM route also needs an enrolment with identity checks and a
verified web domain. The source is laid out for both, so UPM can follow. Whether the uploader accepts a package kept
under `Packages/` has not been confirmed; if not, the release script copies it under one `Assets/` folder.

---

## Store requirements that shape the work

From the [submission guidelines](https://assetstore.unity.com/publishing/submission-guidelines), as updated
23 October 2026:

| Rule | What it means here |
|---|---|
| 1.1.b, 2.5.i | No errors, warnings or obsolete API calls on the newest Unity |
| 1.2.a, 1.2.b | Third-party parts need a notices file; GPL, LGPL and attribution licences are refused |
| 1.3.a, 1.3.c | Unity 2022.3 or newer; from 6.5, URP or HDRP support is required |
| **1.6.a, 1.6.b** | **AI help with any functional part must be disclosed. Claude wrote parts of this code, so the listing says so** |
| 2.1.a | Everything under one root folder |
| 2.3.a | Full documentation, since it has code, shaders and settings |
| 2.5.a | Our own namespace, without "Unity" or another trademark |
| 2.5.1.a | Menus under `Window/<name>` or `Tools` |
| 2.5.g | No reaching into the Editor's internals by reflection |
| 2.5.h | From 6.6, must work with domain reload switched off |

Review takes at least five business days. After release, support and updates for new Unity versions are the
publisher's job under the [provider agreement](https://unity.com/legal/as-provider).

---

## Open decisions

| Decision | Recommendation | Needed by |
|---|---|---|
| Where the package lives | A private repository. This one is public under MIT, so the lighting as it stands is already free to use and stays so; what Phase 3 adds need not be. The catch: people outside can no longer build the game from source | Phase 2 |
| The name | Check the store and trademarks, then fix the package id, which can't change after release | Phase 2 |
| Oldest Unity | 6000.3: fewer versions to keep working | Phase 3 |
