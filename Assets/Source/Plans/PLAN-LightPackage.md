@page plan_light_package 2D Light Package

# 2D Light Package

The 2D lighting (the light field and the screen-space bounce light) is a Unity package of its own. Finish it to
the standard the Unity Asset Store asks for.

**Status: Phases 0 and 1 are done, and Phase 2 but for its tablet run.** The package is *Bounce Light 2D*,
`com.baiyuandian.bouncelight2d`, in a public repository of its own,
[jose-villegas/bounce-light-2d](https://github.com/jose-villegas/bounce-light-2d), and the game takes it by version tag.
Nothing on the Asset Store has that name; trademark registers have not been searched.

Phases 1 and 2 are worth doing even if nothing is ever sold: the lighting has a clean boundary and its own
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
keeps this model: the full sky and long shadows need a different technique, not a longer reach (*Later: a real sky*).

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

### What the game needs of it

The store allows a UPM package to depend only on Unity's packages or others in the same product (5.2.c), so the light
uses none of the game's libraries (VContainer, UniRx, UniTask). What is the game's own stays in the game:

| The game's | How the light gets it |
|---|---|
| The container | The light is components on the camera and a plain C# class; the game registers them |
| The palette | Each light has a colour, and an optional tag from 0 to 15 for shaders that ignore some lights. The game passes the palette colour and uses the index as the tag |
| The view's size | A value passed each frame: the view at rest, because the level-up cinematic zooms the camera and another size builds the field again. Measuring a camera is Phase 3's component |
| The graphics quality | Plain multipliers for resolution and refresh |
| Clouds, meadow, and the balloons' night colours in the shaders | Hooks, below |
| The day cycle and the shield-flash curve | They have a settings asset of the game's; the light has its own |
| `TimeOfDayService` | Calls the light's ambient API |

**Shader hooks.** The gather and the overlay are include files with three optional macros: how much a spot
receives shadow, what colour counts as neutral there, and how far the overlay may brighten it. The package's own
shaders leave them at their defaults. The game has two short shader files that define them for clouds, the
meadow and the balloons, and assigns those in the settings.

**The game's 42 shaders that read the light use the names they know.** `Include/SceneLight.cginc` includes the package's
library, maps those names to the package's, and holds the game-only helpers (night re-grade, desaturation, highlight
ramps).

### Missing for other games

This game has one still camera and one colour setup. Most 2D games don't.

| Gap | Why | Fix |
|---|---|---|
| **A moving camera** | The field is a rectangle centred on the world origin, and the bounce light uses the previous frame's copy, so scrolling would slide the light off its objects | The field follows the camera in whole-texel steps. Each copy remembers the area it covers, with a margin, and the overlay samples it by world position, so a late copy still lines up |
| **More lights than the 32 drawn** | They are taken in the order they were turned on, so far lamps can use up the places of the near ones | Skip a light that doesn't reach the field's area before counting |
| **Linear colour** | The game is in Gamma; new projects start in Linear | Create the textures for the active colour space, send the lights' colours converted as the main light's is, and tune defaults in both |
| **Same reach in both quality modes** | The step between samples assumes 8 of them, and the low-cost mode takes 5, so it reaches about two thirds as far (0.42 against 0.67 world units at this game's settings) | Set the step from the number of samples taken |
| **HDR glow** | The copy is 8-bit, so a light brighter than white bounces as white | An optional HDR copy, with coverage still in alpha |
| **Setup** | Layers, a sorting layer called *Sky*, shader references and a settings asset are all set by hand, and a component added from code turns itself off for want of its settings | Settings that can be set from code, and one *Add to Camera* action that sets safe defaults and says what is wrong |
| **Edit mode** | The light shows only in play mode | Preview in the Scene and Game views |
| **Buyers' own shaders** | There is only the include file | Ready sprite and particle materials, and Shader Graph nodes |
| **Several cameras** | Everything is one set of globals | One lit camera at a time in version 1, stated in the description |

Version 1 supports URP and orthographic cameras only. Perspective cameras, the built-in pipeline and HDRP are out.

---

## Phases

Each phase ends with the per-phase review, and the owner signs off last.

### Phase 0: prove it works with a moving camera

The moving camera is the one problem that could sink the product, so it goes first, in a throwaway Unity project
outside this repository: a 52 by 32 unit pixel-art village with 240 sprites and 26 lights, in Linear colour.

**The bar:** light stays fixed to its objects while scrolling at 10 units a second and zooming, with no swimming or
flicker at the edges, and the still picture is good enough to put on a store page.

**The design that passes.** The copy, the gather and the field all cover the same rectangle of the world: the camera's
view plus 1.5 units on each side, placed and sized in steps of 16 texels. The rectangle is stored with the copy, and
the overlay samples by world position, so a copy from the previous frame still lines up.

How far the light is from where it belongs, comparing each moving picture with the same view standing still. Levels
are steps of an 8-bit channel, 0 to 255:

| Case | The game's lighting: picture off by more than 3 levels | Worst pixel | Following the camera: picture off by more than 3 levels | Worst pixel |
|---|---|---|---|---|
| Scroll, night, 60 fps | 17.7% | 148 | 0% | 2 |
| Scroll, night, 30 fps | 24.7% | 167 | 0% | 2 |
| Scroll, day, 60 fps | 27.8% | 69 | 0% | 2 |
| Zoom in and out, night | 6.2% | 120 | 0% | 2 |
| Scroll and zoom together, night | 16.5% | 174 | 0% | 2 |

The game's lighting is built for a camera that never moves, so its numbers say nothing about BalloonParty. Without the
whole steps, a scroll across a simpler scene put the worst pixel of the light 36 levels off instead of 2.

What the test leaves open:

- **Cost.** With the margin, the copy has 1.6 times the pixels at this view. It ran on a desktop GPU only; phones are
  measured in Phase 4.
- **Moving objects** take their light with them one frame late: 9 levels at worst on a walking figure, the same as in
  the game.
- **A lamp must not cast.** The light sits inside its own sprite, which would shadow it on every side. The package
  needs an obvious way to leave an object out of the copy.

### Phase 1: cut the ties, inside the game

The light gets tests of its own (batching, skipping unchanged frames, overflow past 32 lights, resizing, flashes
ending, where shadow and bounce land), and takes everything of the game as a plain value or a hook, above.

**The bar:** the code to be moved references nothing else in the game, and the picture is the same.

- The light is an assembly that references only Unity and URP, so the compiler checks the first half of the bar.
- The field and its colour map are equal to the old ones to the last bit, over a fixed set of 12 lights and over the
  reference scenes: a day and a night sky, a meadow by day and night, two coloured lights overlapping, and a laser.
- The old and the new bounce shaders, run on the same live inputs in those scenes, gave the same pixels, apart from one
  value in the meadow that differed by 1 of 255.

### Phase 2: move it out

The package has the usual layout (`Runtime`, `Editor`, `ShaderLibrary`, `Shaders`, `Tests`) at the root of its
repository, its own namespace `Baiyuandian.BounceLight`, and shader names that start with `BL2D_` and `_BL2D_`. The
game pins a version tag in `Packages/manifest.json`, as it does for the `com.sharedkit` packages, and lists the package
under `testables`, so its tests run with the game's.

**The bar:** the game's tests pass, the pictures still match, and a tablet run costs the same as before.

- The field and its colour map are still equal to the last bit, over the same 12 lights and the same reference scenes.
- `LightReadingShaderTests` compiles every game shader that reads the light, because a name missing from the package's
  library turns whatever the shader draws magenta and no C# build says so.
- **Still to check: the tablet run.** Nothing that is drawn changed, so no difference is expected.

**To change the light**, clone the package beside this repository, point the manifest's line at it
(`"file:../../bounce-light-2d"`, from the main checkout) while working, then push, tag, and pin the new tag.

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

- Three samples that suit a high sun: a scrolling top-down village, a night garden, and a scene where every setting can
  be turned on and off. **No BalloonParty art, fonts or sounds.** Public-domain (CC0) sprites are an option; the Phase 0
  village is made of [Ninja Adventure](https://pixel-boy.itch.io/ninja-adventure-asset-pack). Check the store's rules on
  third-party art first, and list it in the notices file.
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

## Later: a real sky

Not part of version 1. The idea is a sun that can stand anywhere on a dome over the plane, and a sky that lights the
scene from every side:

- **A low sun casts long shadows**, so the time of day changes their length as well as their direction.
- **Each spot gets as much sky light as the sky it can see**, so a gap between two houses is darker than open ground.

Both need something the scene doesn't have: **a height for each sprite.** The copy holds colour and coverage, and
coverage alone can't say whether a shadow should be one unit long or ten. The first step is a height written into a
second channel or texture, set on each object.

Two questions to answer with a test before planning it:

- **How far to search.** A shadow's length is the object's height divided by the tangent of the sun's angle, so at 10
  degrees a 2-unit house casts 11 units. Eight samples can't cover that. It needs a search that steps through coarser
  and coarser copies, and a margin around the view as wide as the longest shadow.
- **What height means for a sprite drawn from the front.** In a top-down village a house shows its front wall, so its
  picture is not its footprint on the ground. The shadow should start at the foot.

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
| What Phase 3 adds: public too? | The repository is public under MIT, so what is in it is free to use and stays so. If the finished package is to be sold, what Phase 3 adds has to go somewhere private, and people outside can then no longer build the game with it | Phase 3 |
| Trademarks | Search the registers for *Bounce Light 2D*. The package id can't change after release | Phase 5 |
| Oldest Unity | 6000.3: fewer versions to keep working | Phase 3 |
