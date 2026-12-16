# Time of Day

The main light through the day: which way it comes from, its colour, and whether it is night.

| File | What it provides |
|---|---|
| `TimeOfDayService` | Holds the direction toward the light and works out its colour from the settings. Each change goes to the shaders through `AmbientLight.Set` (`Shared/SceneLight/`), and it is the only caller. It doesn't decide the direction: at rest it is the settings' own, and while night mode is on, `TimeOfDayCycle` or `TimeOfDayClock` sets it with `SetDirection` |
| `TimeOfDayClock` | Turns the light by the clock: one full circle every `SecondsPerCycle`, on unscaled time, faster on the title screen. Works only while night mode is on and the source is `Realtime` |
| `ISceneLightRuntime` | The live light for code that can't read the shaders' globals (the sky's tint, the UI's tints and shines): direction, colour, intensity, and how much deeper shadows are at this hour. Inject this for what the light is now, and `ISceneLightSettings` for how it was set up |
| `ITimeOfDayNight` | Only `IsNight`, for game rules and UI that need nothing else of the light. False while night mode is off |

`TimeOfDayCycle` (`Game/Level/`) is the other source: it moves the light a step with each level, while the source is
`LevelSweep`, so only one of the two ever drives. Both are tuned on `SceneLightFieldSettings` (`Configuration/Effects/`).

One instance of the service lives in `AppLifetimeScope` for the whole session, so the title screen and the game share
one sky.

**The readers get steps, the shaders don't.** The clock turns the light a few thousandths of a degree every frame. The
shaders follow it exactly, but a UI tint that compares with the last frame would rebuild its canvas each time, so what
`ISceneLightRuntime` hands out moves only once the change is big enough to see.
