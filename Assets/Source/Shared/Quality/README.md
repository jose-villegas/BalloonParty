# Quality

The graphics quality: **Low**, **Medium** or **High**, so the game can hold a steady frame rate on phones
weaker than the ones it is made on. High is the game as it is made; Medium and Low each draw the same
scene for less. The player picks one in the launch screen's settings menu, or leaves it on **Auto**, which
gives the quality the phone was found to get when the game started, and a quality lower if play then
stays too slow.

## What a quality changes

Each quality is a set of shares on top of the base config (`Configuration/GraphicsQualitySettings`,
read as `IGraphicsQualityTier`). None of them replaces a base value: High is 1 everywhere, with no
frame-rate cap.

| Share | What reads it | Shipped Medium / Low |
|---|---|---|
| `RenderScale` | `GraphicsQualityController`, onto URP's render scale: the cameras draw the scene at this share of the screen's resolution, and URP scales it up | 0.85 / 0.7 |
| `MaxFrameRate` | `GraphicsQualityController`, through `FrameRateSettings.Cap` (`Shared/Diagnostics/`): the game asks for no more than this, whatever the display or the thermal governor would | 60 / 60 |
| `ScreenBufferScale` | The buffers sized from the screen, most through `ScreenBuffer.Size`: the scene capture (which `Display/SceneCaptureDriver` gives it, and so the GI buffer made from it), the effects maps (`Display/EffectsMapCompositor`) and the clearing mask (`Display/EffectsClearingMaskView`). Never above `RenderScale`, so a map is never larger than the picture it is laid on | 0.75 / 0.5 |
| `RefreshScale` | How many times longer the scene capture and the light field (through their drivers in `Display/`) wait between refreshes | 1 / 2 |
| `SpeckShare` | The share of the dust specks (`Slots/Actor/SpeckField`) that may be alive at once. The buffer still holds them all | 0.5 / 0.25 |

All of these follow a change at once: the buffers are resized the next time they are drawn, and the
render scale and the cap are laid on as the quality changes. The fields sized in world units (the
disturbance, the cloud bake, the smoke, the light field) are small and are left as they are.

## How Auto picks

`GraphicsQualityDetection.Pick` reads the device once, at launch (`DeviceProfile.Current`: the GPU's
name, the memory, and whether the game fell back to OpenGL ES):

1. Not a phone or tablet (the Editor, a desktop): **High**.
2. The GPU: the first of the `GpuQualityRule`s whose family the GPU's name holds and whose range its model
   falls in picks the quality. The model is the first number after the family's name: `"Adreno (TM) 740"`
   under `Adreno` is 740, `"Mali-G715"` under `Mali-G` is 715. The order matters where one family's
   name holds another's: Arm's newer `"Mali-G1-Ultra MC12"` holds `Mali-G` too, so the `G1-` rules come
   first, as does `Immortalis`. A GPU no rule knows gets `UnknownGpu` (Medium); so do the newer PowerVR
   D-Series parts, which no rule names, while the old PowerVR Rogue parts are Low.
3. Less memory than `LowBelowMemoryMb` makes it **Low**; less than `HighFromMemoryMb`, at most Medium.
   A phone reports a little less than it is sold with, so a 4 GB phone reads about 3700 MB: shipped at
   3000 and 5000, a 3 GB phone is Low and a 4 GB one at most Medium.
4. OpenGL ES keeps it to at most `FallbackApiCap` (Medium): the game falls back to it when the device has
   no Vulkan or a driver Unity won't run Vulkan on, an older or cheaper phone either way.

The shipped rules give the Pixel 9 (Mali-G715) and the Legion tablet (Adreno 750) High;
`Tests/EditMode/Configuration/ShippedGraphicsQualityTests` holds them to it. The pick is logged at
launch (`[GraphicsQuality]`), with the device it read.

## When Auto steps down in play

The pick reads only names and sizes, so a phone the rules rate too high, or one that runs hot, could get
a quality it can't hold. `GraphicsQualityWatcher` (plain C#, `ITickable`, in the game scope) watches the
frames while the player is on Auto, and steps Auto down one quality when play stays slow:

- A frame is **slow** when it takes longer than `SlowBelowFps` allows (45: 22 ms), whatever the target.
  Under a target below that (a run pinned at 30), only a frame longer than `MissedTargetFactor` (1.5)
  times the target's length is.
- A **window** is `WindowSeconds` (10) of play; it is slow when at least `SlowTimeShare` (a quarter) of
  its time went to slow frames. `SlowWindowsToStep` (3) slow windows in a row step Auto down one quality.
  So a spike, or a busy moment, never does it; half a minute of struggling does.
- Only play counts: the game screen, unpaused, with no cinematic. A frame longer than `HitchSeconds`
  (0.25 s) is a load or a return from the background and is left out. After play starts or resumes, or
  the quality changes, `SettleSeconds` (3) are left out while shaders warm and buffers resize. A pause
  drops the window under way but keeps the streak of slow windows.

A step is a **trial**. Play can be slow for reasons no quality changes: a cap, a wait in the frame pacing, the
CPU. So the mean frame over the next `SlowWindowsToStep` windows is set against that of the slow windows that
caused the step. Shorter by at least `MinStepGain` (a tenth), the step is kept (`KeepAutoStep`), and if play is
still slow the next one is tried. Otherwise it is taken back (`UndoAutoStep`), and no other is tried until the
next launch. A player who picks a quality during the trial ends it, with the step taken back. This came from a
Pixel 9 Pro held at 15 fps by Optimized Frame Pacing (`Shared/Diagnostics/README.md`): it was stepped to Low and
kept there, and was not a frame faster.

A step that is kept is a **ceiling** on what Auto gives this device, written to the store and flushed then, so
the next launch starts under it; the menu's "Auto: ..." shows it. It holds for the build that found it: an update
may be faster, so it starts from the device's pick again and steps down only if play is still slow. The
player can still pick any quality, which the ceiling doesn't touch. Off a phone or tablet the watcher
is off, as the pick is: the Editor would otherwise lower its own Auto under the profiler. Each step, and
what came of it, is logged as a warning (`[GraphicsQuality] Auto stepped down ...`, `Auto keeps ...`,
`Auto is back at ...`), so it shows in a release build's logcat.

## Contents

| File | What it does |
|---|---|
| `GraphicsQuality` | Low, Medium, High |
| `GraphicsQualityChoice` | What the player picked: Auto, or one of the qualities |
| `IGraphicsQuality` | The quality the game draws at: `Current` (reactive) and its `Tier`. What the effects read |
| `IGraphicsQualitySelection` / `GraphicsQualityModel` | The player's side, for the settings menu: the `Detected` quality Auto gives (under any ceiling) and the player's `Choice`. `Choose` holds at once and writes the choice to the store; `Save` flushes it, as the menu does on closing. `StepDownAuto` lowers what Auto gives, on trial, and `KeepAutoStep` saves that as the ceiling or `UndoAutoStep` takes it back, all for the watcher. The model (plain C#) is both |
| `IGraphicsQualityStore` / `PlayerPrefsGraphicsQualityStore` | Keeps the choice between launches, by name (key `GraphicsQuality`; nothing saved is Auto), and Auto's ceiling with the build that found it (`Application.buildGUID`; key `GraphicsQuality.AutoCeiling`; nothing saved, or another build's, is none) |
| `GraphicsQualityWatcher` | Plain C# (`ITickable`). Steps Auto down a quality when play stays too slow, and back up when that didn't help (above) |
| `GraphicsQualityController` | Plain C# (`IStartable`). Lays the render scale and the frame-rate cap on as the quality changes, and puts the pipeline's render scale back on leaving (in the Editor the pipeline asset is a file on disk) |
| `GraphicsQualityDetection` | Auto's pick for a `DeviceProfile` |
| `DeviceProfile` | What the pick reads of a device |
| `ScreenBuffer` | The size of a screen-sized buffer at a downscale, as the quality shares it |

## Wiring

`Game/AppLifetimeScope` registers the settings (`_graphicsQualitySettings`, falling back to the class's
defaults when unassigned), the store, the device (`DeviceProfile.Current`, read once), the model (as both
interfaces) and the controller, first, so every scope resolves the
one quality from the app's root. The settings menu (`Game/SettingsMenu`, on the launch screen and in play) shows and sets it.
`Game/GameScopeRegistration` registers the watcher beside the thermal governor, as it reads the game's
navigation, pause and cinematic state.
