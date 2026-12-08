# Quality

The graphics quality: **Low**, **Medium** or **High**, so the game can hold a steady frame rate on phones
weaker than the ones it is made on. High is the game as it is made; Medium and Low each draw the same
scene for less. The player picks one in the launch screen's settings menu, or leaves it on **Auto**, which
gives the quality the phone was found to get when the game started.

## What a quality changes

Each quality is a set of shares on top of the base config (`Configuration/GraphicsQualitySettings`,
read as `IGraphicsQualityTier`). None of them replaces a base value: High is 1 everywhere, with no
frame-rate cap.

| Share | What reads it | Shipped Medium / Low |
|---|---|---|
| `RenderScale` | `GraphicsQualityController`, onto URP's render scale: the cameras draw the scene at this share of the screen's resolution, and URP scales it up | 0.85 / 0.7 |
| `MaxFrameRate` | `GraphicsQualityController`, through `FrameRateSettings.Cap` (`Shared/Diagnostics/`): the game asks for no more than this, whatever the display or the thermal governor would | 60 / 60 |
| `ScreenBufferScale` | The buffers sized from the screen, through `ScreenBuffer.Size`: the scene capture (`Display/SceneCaptureService`, and so the GI buffer made from it), the effects maps (`Display/EffectsMapCompositor`) and the clearing mask (`Display/EffectsClearingMaskView`). Never above `RenderScale`, so a map is never larger than the picture it is laid on | 0.75 / 0.5 |
| `RefreshScale` | How many times longer the scene capture and the light field (`SceneLight/SceneLightFieldService`) wait between refreshes | 1 / 2 |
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

## Contents

| File | What it does |
|---|---|
| `GraphicsQuality` | Low, Medium, High |
| `GraphicsQualityChoice` | What the player picked: Auto, or one of the qualities |
| `IGraphicsQuality` | The quality the game draws at: `Current` (reactive) and its `Tier`. What the effects read |
| `IGraphicsQualitySelection` / `GraphicsQualityModel` | The player's side, for the settings menu: the `Detected` quality Auto gives and the player's `Choice`. `Choose` holds at once and writes the choice to the store; `Save` flushes it, as the menu does on closing. The model (plain C#) is both |
| `IGraphicsQualityStore` / `PlayerPrefsGraphicsQualityStore` | Keeps the choice between launches, by name (key `GraphicsQuality`); nothing saved is Auto |
| `GraphicsQualityController` | Plain C# (`IStartable`). Lays the render scale and the frame-rate cap on as the quality changes, and puts the pipeline's render scale back on leaving (in the Editor the pipeline asset is a file on disk) |
| `GraphicsQualityDetection` | Auto's pick for a `DeviceProfile` |
| `DeviceProfile` | What the pick reads of a device |
| `ScreenBuffer` | The size of a screen-sized buffer at a downscale, as the quality shares it |

## Wiring

`Game/AppLifetimeScope` registers the settings (`_graphicsQualitySettings`, falling back to the class's
defaults when unassigned), the store, the device (`DeviceProfile.Current`, read once), the model (as both
interfaces) and the controller, first, so every scope resolves the
one quality from the app's root. The launch screen's `Game/LaunchSettingsController` shows and sets it.
