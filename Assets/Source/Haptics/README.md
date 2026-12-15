# Haptics

Short vibrations for what happens in play, at a strength the player sets in the settings menu. The device side
(Android's haptic primitives, the plain vibrator where a phone has none, the browser's on the web) is the shared
package `com.sharedkit.haptics`; this folder decides what vibrates, and keeps the player's strength.

**What vibrates is what sounds.** Every sound cue passes through `HapticSoundPlayer`, the game's `ISoundPlayer`,
on its way to `Audio/SfxService`; a cue listed in `HapticsSettings` plays its pulse as it is asked for. So every
sound router's events vibrate without knowing of haptics, and the pulse plays even where the sound itself is
throttled or the effects are muted.

**In play only events vibrate, each with an effect that feels like what it does.** What happens on every shot has no pulse
(ordinary pops, silver and gold ones too, coats coming off, bounces but those off
a golden balloon or a disco ball, the shot's end), so a vibration always means something happened.

**A press in the UI ticks**, lighter than anything in play: every button through its press sound (`UiConfirm`), and
a volume slider at each tenth it passes.

| Outcome | Effect |
|---|---|
| A tough or tougher balloon broken | A crack (`Click`), stronger for the tougher |
| An unbreakable broken | A heavy knock (`Thud`) |
| A heart gift | A long, warm swell (`SlowRise`) |
| A golden gift | A bright swell (`QuickRise`) |
| A disco ball | A whirl (`Spin`) at full strength |
| The ball bouncing off a golden balloon's plates or a disco ball's mirrors | A click (`Click`) at half strength for the gold, a lighter `Tick` for the mirrors |
| A rainbow | Barely felt: the lightest tick (`LowTick`), as rainbows are common |
| A bomb | A strong punch that fades away over half a second (`Blast`) |
| The nuke's blast | The heaviest knock (`Thud`); its fuse clicks as it is armed and on each count |
| A laser | A surge (`QuickRise`) at full strength |
| A lance (Snipe) | A swell (`Swell`) as long as the lance flies to the first wall, peaking as it hits |
| A shield | The laser's surge, barely felt |
| Lightning | The sharpest crack (`Click`) at full strength, then softer clicks along the chain as it pops, about one for every two balloons |
| Paint | A splash that dies away (`QuickFall`) |
| A line that costs hearts | One knock (`Thud`) at half strength, however many balloons it turns away |
| The game over | A knock (`Thud`) at full strength |
| A button pressed, on any screen | A tick (`Tick`) |
| A volume slider passing a tenth | The same tick at half the strength |
| The level's last point, a board clear | A click, a full swell; the level-up and the ascent after it have none |

| File | What it owns |
|---|---|
| `HapticsSettings`, `IHapticsSettings`, `HapticCue` | The config asset (`Assets/Configuration/HapticsSettings.asset`): the sound cues that vibrate, each with its pulse (`Shared.Haptics.HapticPulse`: a primitive, a strength at full intensity and a length), the volume sliders' notch, and the vibration slider's pulse and the least time between two of them. |
| `ChainPopHaptics` | The clicks along a lightning chain: on the hits carrying `DamageFlags.Chain` that pop, at most once per `ChainPopIntervalSeconds`, as the chain pops a balloon every 50 ms and a click on each would run into a buzz. A chain that turns balloons rainbow pops none, so it only cracks |
| `HeartLossHaptics` | The knock of a line that costs hearts (`WaveDamageMessage`). The sound heard then, `HeartDrain`, plays for every balloon turned away, so it carries no pulse |
| `LanceHaptics`, `LanceFlight` | A lance's swell, its length worked out as the run begins: the distance to the first wall over the lance's speed, stretched by the slow motion it flies in (the dip after a discharge for a lance re-armed at that wall; the game's own pace otherwise). Hears of arming as the pencil line does (`ISnipeLanceArming`); a ball armed in the thrower swells as it is fired, and a charge banked on a running lance when it re-arms it. A lance left with nothing ahead and no shields glides to its wall over a set time, so its swell starts over at that length |
| `IVibrationSetting`, `IHapticPlayer` / `GameHaptics` | The player's strength (Model), 0 (off) to 1, one `ReactiveProperty`, and the device's haptics at that strength. Read from the store once, full if never set; `Set` keeps it to 0..1 and writes it to the store, `Save` flushes the store. `Supported` is false where the device can't vibrate (true in the Editor, which plays nothing). `Notch` plays a volume slider's tick. `Preview` plays the vibration slider's pulse, at most once per `PreviewIntervalSeconds` of real time, as the menu pauses the game |
| `IVibrationStore` / `PlayerPrefsVibrationStore` | Where the strength lasts between launches: one `PlayerPrefs` float, `Haptics.Intensity` |
| `HapticSoundPlayer` | The game's `ISoundPlayer`: plays a cue's pulse, then hands every call to the sound service |

`GameScopeRegistration.RegisterHaptics` registers the settings, the store and `GameHaptics` in `AppLifetimeScope`,
so the launch screen's settings menu and the game's share one strength; `RegisterAudioCore` puts
`HapticSoundPlayer` in front of `SfxService`.

The settings menu's Vibration slider sits under Music (`Game/SettingsMenu`, `Game/SettingsMenuView`): moving it
sets the strength and plays a pulse at it, closing the menu keeps it, and on a device that can't vibrate the
slider and its caption are hidden.
