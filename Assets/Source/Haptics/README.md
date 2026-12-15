# Haptics

Short vibrations for what happens in play, at a strength the player sets in the settings menu. The device side
(Android's haptic primitives, the plain vibrator where a phone has none, the browser's on the web) is the shared
package `com.sharedkit.haptics`; this folder decides what vibrates, and keeps the player's strength.

**What vibrates is what sounds.** Every sound cue passes through `HapticSoundPlayer`, the game's `ISoundPlayer`,
on its way to `Audio/SfxService`; a cue listed in `HapticsSettings` plays its pulse as it is asked for. So every
sound router's events vibrate without knowing of haptics, and the pulse plays even where the sound itself is
throttled or the effects are muted. Streams of sound (shots, wall bounces, loops) have no pulse.

| File | What it owns |
|---|---|
| `HapticsSettings`, `IHapticsSettings`, `HapticCue` | The config asset (`Assets/Configuration/HapticsSettings.asset`): the sound cues that vibrate, each with its pulse (`Shared.Haptics.HapticPulse`: a primitive, a strength at full intensity and a length), and the vibration slider's pulse and the least time between two of them. A pop is a light tick, a deflection a low tick, a gift balloon's pop or a level's board clear a swell, a bomb, a lost heart and the game over a thud, a button a tick |
| `IVibrationSetting`, `IHapticPlayer` / `GameHaptics` | The player's strength (Model), 0 (off) to 1, one `ReactiveProperty`, and the device's haptics at that strength. Read from the store once, full if never set; `Set` keeps it to 0..1 and writes it to the store, `Save` flushes the store. `Supported` is false where the device can't vibrate (true in the Editor, which plays nothing). `Preview` plays the slider's pulse, at most once per `PreviewIntervalSeconds` of real time, as the menu pauses the game |
| `IVibrationStore` / `PlayerPrefsVibrationStore` | Where the strength lasts between launches: one `PlayerPrefs` float, `Haptics.Intensity` |
| `HapticSoundPlayer` | The game's `ISoundPlayer`: plays a cue's pulse, then hands every call to the sound service |

`GameScopeRegistration.RegisterHaptics` registers the settings, the store and `GameHaptics` in `AppLifetimeScope`,
so the launch screen's settings menu and the game's share one strength; `RegisterAudioCore` puts
`HapticSoundPlayer` in front of `SfxService`.

The settings menu's Vibration slider sits under Music (`Game/SettingsMenu`, `Game/SettingsMenuView`): moving it
sets the strength and plays a pulse at it, closing the menu keeps it, and on a device that can't vibrate the
slider and its caption are hidden.
