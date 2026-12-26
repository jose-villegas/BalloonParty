# Haptics

Short vibrations for what happens in play, at a strength the player sets in the settings menu. The device side
(Android's haptic primitives, the plain vibrator where a phone has none, the browser's on the web) is the shared
package `com.sharedkit.haptics`; this folder decides what vibrates, and keeps the player's strength.

`HapticSoundPlayer` asks `SfxService` for a voice first. A valid handle allows the matching pulse;
the effects volume acts downstream in the mixer, so silent play still supports vibration.
`ShotFocus` gives the newest launch 1.25 seconds of tactile feedback for ordinary direct
impacts, pickups and lightning. Older balls and indirect pops play in the background
without using up the next shot's pulses. Major rewards keep their own feedback.
Score arrivals, streak notes, ambient loops and the pencil settling are quiet in the hand.

`GameHaptics` spaces light contacts (authored strength below 0.5) by `ContactIntervalSeconds`
after a successful pulse. The 135 ms window is shared by all shots, including lightning's
separate chain feedback. A rejected pulse does not extend it. Rewards can interrupt the light
contacts; the device package keeps a weaker request from interrupting a stronger pulse in progress.
The player's intensity is applied after this decision, so lowering it preserves the rhythm.

- A cannon click leads into low ticks for stretched latex and yielding mushroom caps. A wooden
  rail taps briefly. Harder shells break with progressively stronger clicks.
- A mirror ticks and brass clicks. Golden rises, Disco spins and Heart swells. Lucky Wrap opens
  with a short fall, followed on release by a silver tick or a heavier gold click.
- A fuse clicks before the Nuke's thud. Lightning opens with a click, paint falls away, and a
  bomb has a longer tail. The level's last point and a board clear have their own accents.
- Button presses use `UiConfirm`. Slider notches and previews go directly to the device.

| File | What it owns |
|---|---|
| `HapticsSettings`, `IHapticsSettings`, `HapticCue` | The config asset (`Assets/Configuration/HapticsSettings.asset`): the sound cues that vibrate, each with its pulse (`Shared.Haptics.HapticPulse`: a primitive, a strength at full intensity and a length), the volume sliders' notch, and the vibration slider's pulse and the least time between two of them. |
| `ChainPopHaptics` | The clicks along a lightning chain: on the hits carrying `DamageFlags.Chain` that pop, at most once per `ChainPopIntervalSeconds`, as the chain pops a balloon every 50 ms and a click on each would run into a buzz. A chain that turns balloons rainbow pops none, so it only cracks |
| `HeartLossHaptics` | The knock of a line that costs hearts (`WaveDamageMessage`). The sound heard then, `HeartDrain`, plays for every balloon turned away, so it carries no pulse |
| `IVibrationSetting`, `IHapticPlayer` / `GameHaptics` | The player's strength (Model), 0 (off) to 1, one `ReactiveProperty`, and the device's haptics at that strength. Read from the store once, full if never set; `Set` keeps it to 0..1 and writes it to the store, `Save` flushes the store. `Supported` is false where the device can't vibrate (true in the Editor, which plays nothing). `Notch` plays a volume slider's tick. `Preview` plays the vibration slider's pulse, at most once per `PreviewIntervalSeconds` of real time, as the menu pauses the game |
| `IVibrationStore` / `PlayerPrefsVibrationStore` | Where the strength lasts between launches: one `PlayerPrefs` float, `Haptics.Intensity` |
| `HapticSoundPlayer` | The game's `ISoundPlayer`: routes playback, then requests pulses for admitted voices |

`GameScopeRegistration.RegisterHaptics` registers the settings, the store and `GameHaptics` in `AppLifetimeScope`,
so the launch screen's settings menu and the game's share one strength; `RegisterAudioCore` puts
`HapticSoundPlayer` in front of `SfxService`.

The settings menu's Vibration slider sits under Music (`Game/SettingsMenu`, `Game/SettingsMenuView`): moving it
sets the strength and plays a pulse at it, closing the menu keeps it, and on a device that can't vibrate the
slider and its caption are hidden.
