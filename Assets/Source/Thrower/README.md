# Thrower

The thrower is the player-controlled launcher at the bottom of the screen. It aims at the balloon grid and fires projectiles.

## Barrel and muzzle

`Thrower.prefab` draws two layers of one pitched barrel baked by `Tools/art/cannon/bake.py`.
Under `Body`, `CaparaceBack` (order 5) holds the far lip and the bore. `CaparaceFront` (10)
holds the near lip, barrel and breech. The pencil (6 and 7) slides between them. The
pitch is in the bake only: the pivot stays at the origin and `ProjectileSpawnPoint` is
half a unit along local +Y. The shadow is a separate soft mask at order 0.

Both surfaces share the trim's blue tint. Their textures carry normals, value and coverage;
`Sprite/LitSurface` turns the scene light into the barrel's space as `RotateTo` aims it.
Keep the layers aligned and centred on the same transform when changing the model.

`MuzzleContact` (order 8) shades the pencil just inside the near lip. The bake measures
how much ambient light the bore blocks on the shaft. `ThrowerView.SetMuzzleContact`
fades the mask in over the last part of the slide, after the point emerges. Clearing
the held shot disables the renderer, so recoil and shots in flight carry no shadow.

## Contents

| File | What it does |
|---|---|
| `ThrowerController` | Plain C# class (`IStartable`, `ITickable`) — aiming, loading, firing and the prediction trace; owns a `ThrowerReload` |
| `ThrowerReload` | Plain C# class owned by the controller — the reload rules: how far the held ball has slid out and whether a release may fire it (see Rapid fire below) |
| `ThrowerView` | MonoBehaviour — owns the thrower's transform, rotation, entrance animation, prediction trace display, and pointer input (`IsAiming`, `FireReleased`, `TryGetAimDirection` — the only place that touches `Input`/`Camera`). A press that begins on a UI control (the settings cog; `Shared/Extensions/InputHelper.IsOnUIControl`, which casts against the UI itself, as the event system hasn't seen a touch on the frame it begins) neither aims nor fires: it is the control's |
| `ThrowerLifetimeScope` | Child `LifetimeScope` on the Thrower GameObject — registers `ThrowerView` and `ThrowerController` (`.AsSelf()`, so editor tooling can resolve the concrete controller — see `FireAt` below) |
| `ThrowerSettings` | Holds the `ProjectileView` prefab reference for pool creation (registered in `GameLifetimeScope`) |
| `SnipeWhirlwindView` | MonoBehaviour on the `SnipeWhirlwind` child of `Thrower.prefab` (so it turns with the aim) — the cue that a ball loaded Snipe-armed (the Sharpshooter card): a white light falling from the sky onto the cannon, then a whirlwind around it. See Sharpshooter whirlwind below |
| `AimDirectionHistory` | Fixed-capacity ring buffer of (timestamp, direction) aim samples backing the aim latch below |

## Gameplay

The player holds the mouse button to aim — the thrower rotates to face the cursor. Releasing the mouse fires the loaded projectile. The next ball loads the moment a shot leaves, so the player can keep firing while earlier balls are still in flight (see Rapid fire).

The pointer itself always moves freely — `ThrowerView.TryGetAimDirection` just reports where it is. `ThrowerController` resolves the *angle* that produces through `ClampAndQuantizeAimDirection` before storing it: unlike quantization, the clamp into `[IProjectileFlightConfig.AimAngleMinDegrees, AimAngleMaxDegrees]` is never opt-in — it always applies, so the player can never aim sideways or below the horizontal, whatever the step. On top of the clamp, a positive `AimAngleStepDegrees` also snaps the angle to the nearest multiple of the step, so the aim (and everything derived from it — the thrower's own rotation, the prediction trace) jumps between fixed headings instead of following the cursor continuously; `AimAngleStepDegrees` defaults to 0, meaning continuous aim within the range (still clamped, just not snapped) — today's exact behaviour with the range added.

### Aim range — clamp before snap, on the grid index

`AimAngleMinDegrees`/`AimAngleMaxDegrees` (degrees from +X, matching `ShotBoardGather.DirectionFromDegrees`: 0 = due right, 90 = straight up) default to 5/175. The order the clamp and the snap happen in matters and is easy to get backwards: clamping the raw angle first and then snapping to the step grid can push the result back outside the range (the nearest grid line to a clamped boundary sample can sit past it); snapping first and then clamping the angle can land on a value that isn't a step multiple at all. Neither is acceptable — the reachable set must be exactly the step's multiples that lie within the range.

`ClampAndQuantizeAimDirection` sidesteps both failure modes by delegating to `AimAngleGrid.ClampToReachableAngle` (`Shared/`), which clamps the *rounded grid index* rather than the angle — the result is always both a step multiple and inside the range, by construction. This is the same absolute grid `AimAngleGrid.ResolveSweepAngle` sweeps with (see `Shared/README.md` and `Solver/README.md`), so the thrower's own clamp and every sweep built on that grid — the Fire Best Shot cheat, the Shot Solver window, and the Scene-view aim fan overlay, see `Editor/README.md` — can never disagree about which angles are reachable: one config-sourced range, consumed everywhere by construction rather than by convention.

`FireAt` (editor tooling) and `DirectionOverride` (the auto-fire cheat) both bypass the clamp entirely, same as they already bypass quantization — `FireBestShotCheat` sweeps within the configured range already, so its angles are in range by construction, and `ShotSolverWindow`'s own arc field is deliberately user-editable for experimentation beyond the player's reachable range. `AimHold` is a third tooling entry, the scene stage's: while it is set the thrower aims there and draws its aim line as if the player held the aim, and fires nothing. It is null in play.

### Aim latch — firing the direction from before release

The shot fires on touch release, but on a touchscreen the act of lifting a finger itself registers as a position change: a big or clumsy finger rolls off the glass and shifts the reported point, so the release-instant sample is the *least* trustworthy one in the whole gesture. Mouse input has no equivalent — a mouse-up doesn't drag the cursor with it — so this is a touch-only precision gap.

`ThrowerController` records every frame's (already-quantized) aim direction into `AimDirectionHistory`, a fixed-capacity ring buffer (`Time.time`, matching the scaled-time convention `_loadElapsed` already uses; capacity 32, chosen to comfortably outlast any sensible latch even at a pessimistic 10 fps). On release, instead of firing the live direction it looks up the newest sample at or before `now - IProjectileFlightConfig.AimLatchSeconds`, falling back to the oldest sample held if the latch reaches further back than the history goes. Because the latch stores the quantized direction — the same value `RotateTo` and the prediction trace already show the player — the fired shot exactly reproduces a heading the player actually saw a moment earlier, rather than re-deriving one from a raw sample. `AimLatchSeconds` defaults to 0, meaning fire the live direction — today's exact behaviour; a useful range to try first is roughly 60-120ms. The history is cleared on every fire, so a fast follow-up shot can't latch onto a direction recorded before the previous one. `FireAt` (editor tooling) and `DirectionOverride` (the auto-fire cheat) both bypass the latch entirely — they set the direction deliberately and fire it as-is.

Because firing now reads a moment in the past, the very last frame's prediction trace (drawn from the live direction) can differ slightly from where the shot actually goes — that's the intended trade: the player aimed at the pre-lift trace, not the post-lift one. A non-zero latch also delays mouse aiming's responsiveness by the same amount, since mouse input has no lift-off to correct for; at 60-120ms that delay is expected to be imperceptible against the reaction-time gains on touch.

### Rapid fire — several balls at once

Up to `IWeaponStats.MaxBallsInFlight` balls fly at the same time: `IProjectileFlightConfig.MaxBallsInFlight` (3 in the shipped asset) plus any Extra Pen cards (see `Game/Upgrades/README.md`). The thrower always holds a ball: `ThrowerController.EnsureLoaded` loads a fresh one right after a shot leaves, and only into an empty thrower, so a ball being aimed is never thrown away.

A freshly loaded ball does not fire straight away. It slides from the thrower's pivot out to the muzzle, in scaled time (so a freeze or slow-mo stretches it too), and how fast depends on what's in the air:

- **No ball flying:** the slide takes `IWeaponStats.IdleReloadSeconds` (`ProjectileLoadDuration`, 0.12 s in the shipped asset), so a player with nothing in the air never waits (but for a lance's sky light, below).
- **A ball flying:** it takes `IWeaponStats.ReloadSeconds`, which is `max(ProjectileLoadDuration, ReloadCooldownSeconds)` shortened by reload cards (2 s in the shipped asset, a little under the median flight of about 2.3 s). Firing again before a shot lands is possible but costs time; reload cards are what make it quick.
- A ball that dies mid-slide hands the rest of the slide to the idle pace: the slide keeps its progress, and only its speed changes.

`ThrowerReload` owns that slide:

- A ball given as a Snipe lance slides out no faster than the sky light announcing it falls (`Advance`'s `lightSeconds`, read each tick from `SnipeWhirlwindView.SkyLightSecondsLeft`), so it can't be fired before the light lands. This is what holds it at the start of a level, where nothing is in the air and the reload alone would be over in 0.12 s.
- It advances only while a slot under the cap is free. With the cap full the ball waits short of the muzzle, which is the player's "not yet" cue.
- Both reload times are taken at each `Restart` (one per loaded ball), so a card picked mid-slide applies from the next ball.
- The ease is `OutCubic`, which never overshoots: the ball cannot reach the muzzle before the reload has ended, so "ball at the muzzle" reliably means "a release fires".
- A release fires only when a ball is held, the slide is finished, a slot is free and the level is in the `Playing` phase. A release with nothing ready fires nothing and is not queued for later.
- `ThrowerReadyMessage` is published once per ball, on the tick it becomes ready (`CombatSoundRouter` plays the reload "cock" on it). Its `AfterCapWait` says whether the cap held that ball back: `ThrowerReload.WaitedAtCap` turns true on any tick since the ball loaded with every slot taken, and `Restart` clears it for the next ball.

`FireAt` skips the slide but still honours the cap and the phase (`ThrowerReload.CanLaunch`). The pool is pre-warmed with `2 * MaxBallsInFlight + 1` balls of the configured cap, because a dead ball stays out of the pool until its disappear animation finishes. A cap raised by a card is topped up (two more balls per extra slot) on the next load, which comes after the level-up's Ascent or a reset, so nothing Instantiates mid-play. Each loaded ball starts with `IWeaponStats.StartingShields`.

### Sharpshooter whirlwind

`LoadProjectile` asks `ISnipeChanceRoll` (`Item/Snipe/`) whether the ball it just loaded starts Snipe-armed:
the Sharpshooter card's chance (`IWeaponStats.SnipeChance`, see `Game/Upgrades/README.md`). It asks before
publishing `ProjectileLoadedMessage`, so every reader of that message sees the lance. On a hit the
controller tells the view to play it (`ThrowerView.PlaySnipeWhirlwind`), with the palette's `SnipeWhirlwind`
colour for the whirlwind and the `SnipeSkyLight` slot (white) for the light. The same load plays a gust of
wind (`GameSoundId.SnipeSkyLight`, from `Audio/Routing/ItemSoundRouter`, which hears the load with the ball
already piercing), swelling in over the fall and fading as the whirlwind ends. The aim line reads the
loaded ball's pierce too: `PredictionTraceCalculator.Calculate(..., startsPiercing)` draws it straight
through balloons, turning only at walls, instead of showing a bounce off the first tough.

First a bright scene light (a `FieldLight`) drops from `_skyLightHeight` (10 world units, above the board's top edge)
straight down onto the cannon, on an ease-in, so it leaves the sky slowly and lands fast. The roll comes as
the reload starts, so the light and the whirlwind only have the reload to play in: the fall takes what
`IWeaponStats.ReloadSeconds` (the reload while a shot flies, as the one just fired does: 2 s, less with Faster
Reload) leaves after the whirlwind's `_duration`, kept between `_skyLightMinSeconds` and `_skyLightMaxSeconds`
(0.4 and 1.4 s; `SkyLightSeconds`). So with the 2 s reload it falls for 1.4 s and the whirlwind ends just
before the ball is ready. Its intensity and radius lerp down with the distance it has come, from `_skyLightStartIntensity` /
`_skyLightStartRadius` (6, 3) to `_skyLightEndIntensity` / `_skyLightEndRadius` (1.5, 1). It falls down the
world, not along the aim. As it falls it trails white smoke (`Scenario/SmokeFieldService`, `PaintSource.SnipeSkyLight`,
whose profile paints the palette's `SnipeSkyLight` white: one stroke per `_smokeSpacing` of fall, each from the
last, so the trail is unbroken) and a downward wake through the disturbance field (`StampSource.SnipeSkyLight`,
one stamp per the profile's `Spacing`, via `DisturbanceTweenExtensions.StampAlong`), which shoves the clouds and
specks aside. Where it lands it goes out, a burst displaces the field around the cannon (the same profile at
`_landingStampRadiusScale` × its radius, ramped over `_landingStampSeconds`), and the whirlwind starts. Both
trails are distance-gated, so they don't thicken with the frame rate. A max of 0 skips the light and its
trails. The view gets all three fields through `ThrowerView`'s `[Inject]`.

The ball is armed from the load, but it can't be fired until the light lands: its slide to the muzzle is held
to the fall (see Rapid fire above), so the light always announces a lance the player still has. The whirlwind
may play on past a ball fired as the light lands. The whirlwind reuses the Snipe's pieces: a `Funnel` quad on
`SnipeWhirlwind.mat` (the Snipe pickup's `PierceConeSpiral` shader, wider, with more turns, its apex at the
muzzle) and a `Glitter` disc on `SnipeWhirlwindGlitter.mat` (the `GlitterSwirl` halo of the blue formation
unbreakables), which the view turns around the cannon. Both fade in, hold and fade out (`Envelope`) while
tightening from `_startScale` to `_endScale` of their authored size, over `_duration` (0.5 s, scaled time).
The tuning is on the prefab's `SnipeWhirlwindView`; the materials carry the look. A second armed ball
restarts the whole thing from the sky, and disabling the thrower puts the light out.

A lance the player is still holding when the level ends carries into the next level. The new level loads a
fresh ball (`LoadForNewLevel`), and the level-end kill of a held ball (`ForceDestroyProjectiles` with nothing in
flight) clears its pierce, so the controller notes the held ball's `IsPiercing` first (`_lanceCarried`), as it
does for a lance un-fired in the level-up frame while the next ball was already held. The new level's first
ball is armed through `ISnipeArmer` quietly: no roll (it doesn't start the card's cooldown), and no sky light,
whirlwind or gust, since the lance was already given and a second fall would read as a new one. Its
`ProjectileLoadedMessage` says so (`LanceCarried`), which keeps `ItemSoundRouter` from playing the gust. A run
reset, a game over or an abandoned level-up drops the carry.

## How it works

`ThrowerController` is a plain C# class registered as an entry point in `ThrowerLifetimeScope`. It delegates all visual operations *and pointer input* to `ThrowerView`, keeping the controller free of Unity engine APIs. On start it registers the projectile pool and pre-warms it (see Rapid fire for the size). It subscribes reactively to `Navigation.State` — when the state becomes `Game` (via `NavigationTrigger` on the Launch button), it plays the entrance animation. After the entrance animation completes, input is enabled.

Each frame (`Tick`), only when navigation state is `Game` and the entrance animation is complete, the controller:
- Updates its aim direction from the view's pointer read (`_view.IsAiming` / `TryGetAimDirection`)
- Tells the view to rotate to match that direction
- Slides the held projectile from the pivot toward the spawn point along `ThrowerReload.SlidePosition`, and publishes `ThrowerReadyMessage` once it is ready
- Updates the prediction trace line while the mouse button is held, mirroring it into `PredictionTraceProvider` (`Prediction/`) so other readers (e.g. a balloon's `TraceHitMarker`) can react to the same-frame trace without depending on the Thrower's view chain
- Fires on mouse-up, if `ThrowerReload` says a ball is ready

`Tick` is a no-op outside the `Game` navigation state or while any `PauseService` source is paused — the thrower cannot aim or fire during the level-up ceremony, or cinematics. The overflow pile no longer locks it.

`FireAt(Vector3 direction)` is an internal entry point bypassing mouse input entirely — it snaps the loaded shot to the spawn point, aims it at the given direction, and fires (subject to the cap and phase check above). It exists for editor tooling (the Shot Solver window and the Fire-Best-Shot cheat), which is why `ThrowerLifetimeScope` also registers the controller `.AsSelf()`.

When a `ProjectileDestroyedMessage` or a `LevelUpDismissedMessage` arrives, `ThrowerController` swaps the ball: the one the message names (looked up among the balls in flight, or the held one) plays its scale-away disappear animation and only returns to the pool once that finishes, while a fresh instance loads immediately — so the thrower never hands out a shot still mid-disappear. A ball that dies while a level is completing (`LevelUpPhase.Completing`) is held where it died, still visible, and scales away once the phase moves on (the level-up presenting, or the ceremony abandoned): the ceremony's slow-mo focus then finds the ball, not an empty wall. A `ScoreLevelUpMessage` (the level-up freeze) un-fires a shot that was fired the very same frame, before it ever took a physics step, so the dismissal swap doesn't scale-drift a phantom shot away from the muzzle. A `GameOverMessage` scales every ball (held and in flight) away without loading a replacement (the thrower only reloads on restart). Going to the launch screen (Quit, in the settings menu) returns the balls in flight to the pool at once, with no death, and keeps the held one: the run waits paused behind the launch screen, and a ball held mid-flight there would go on drawing its trail and the clearing lens over it. The launch screen's way out resets the run, which reloads. A `BoardClearMessage` or `RunResetMessage` triggers a synchronous reload (a reset before the entrance has played, as a run resumed on the launch screen is, reloads nothing: the entrance loads the first ball) — the old projectile returns to the pool immediately and a fresh one loads — so a fresh run or a cleared board starts with a fresh projectile (default shields and position). Projectiles are created through `ProjectilePoolChannel` (an `InjectingPoolChannel` — `[Inject]` fields resolved from the parent container, no child scope on the prefab). The pool key is derived from the prefab's name.

## Interactions

- **PoolManager / ProjectilePoolChannel** — registers and serves the projectile pool (pre-warmed with `2 * MaxBallsInFlight + 1` instances)
- **ProjectileDestroyedMessage / LevelUpDismissedMessage** — trigger the scale-away swap (spent shot returns to pool once its disappear finishes; a fresh one loads immediately)
- **ScoreLevelUpMessage** — un-fires a shot fired the same frame the level-up freeze lands, before the dismissal swap runs
- **GameOverMessage** — scales every held and in-flight ball away with no replacement load
- **BoardClearMessage / RunResetMessage** — trigger a synchronous reload so a cleared board or a fresh run starts with a fresh projectile
- **PauseService** — any paused source blocks `Tick` (aim/fire)
- **IProjectileRegistryWriter** (`Projectile/`) — the thrower is the registry's main writer: `Load` on each load, `Launch` on fire, `Unlaunch` when a ball fired in the level-up frame goes back to the muzzle, and `Retire`/`Clear` for every exit that publishes no `ProjectileDestroyedMessage` (game over, reset, board clear, leaving for the launch screen, a held ball replaced). A ball that dies in flight lands and retires itself in `ProjectileView`; the thrower only scales it away. See the Land/Retire rule in `Projectile/README.md`
- **ProjectileLoadedMessage** — published after each load so shield UI can self-bind
- **ThrowerReadyMessage** (`Shared/Messages/`) — published once per ball when it reaches the muzzle with a slot free, with `AfterCapWait` set when it had to wait at the ball cap first
- **TrailEndpointRegistry** (`Shared/Pool/`) — `ThrowerLifetimeScope` registers the cannon's pivot under `TrailEndpointKeys.Cannon`, so a heads-up or trail can anchor beside the cannon without knowing the thrower
- **IProjectileFlightConfig** — provides `LimitsClockwise`, `ProjectileSpeed`, `ProjectileStartingShields`, `ProjectileLoadDuration`, `ReloadCooldownSeconds`, `MaxBallsInFlight`, `AimAngleMinDegrees`/`AimAngleMaxDegrees` (5/175 by default, always in effect), `AimAngleStepDegrees` (0 = continuous aim, the default), `AimLatchSeconds` (0 = fire the live direction, the default); **IPredictionTraceConfig** — provides `LineColor` plus the optional capsule-light tuning (`LightingEnabled` and friends — see `Prediction/README.md`)
- **PredictionTraceCalculator / ThrowerView** — calculates and renders the aim trajectory line while the player holds the mouse button
- **PredictionTraceProvider** — written each `Tick` alongside the view (set on aim, cleared on fire/release/reload) so non-Thrower readers can find where the trace currently sits
- **PredictionTraceLights** (`Prediction/`) — mirrors the same trace into optional per-leg capsule scene-lights, off by default; see `Prediction/README.md`
- **ThrowerOriginProvider** — set once in `Start()` from the spawn point transform and the prefab's own collider-derived contact radius (`ContactRadius.FromCollider`, read off the prefab since nothing has been fired yet). Same shape as `ProjectileRegistry` and `PredictionTraceProvider`: a plain game-scope singleton a view in the thrower's own child scope fills in, so a system registered above `ThrowerLifetimeScope` — `ItemAssigner`, planning a shield chain — can read a launch point it could never inject directly. `IsAvailable` is false until `Start()` runs, and `ItemAssigner` treats that as "no thrower yet" rather than an error: any shield grant requested before the thrower has started falls back to the plain weighted draw instead of a planned chain. It is also the game's `IShotOrigin` (`Shared/`): the point the cannon turns about at rest (`RestingPivot`) and the ball's contact radius, the second of which the meadow's mushrooms are sized from; the resting pivot is what their layouts were baked for (`Slots/README.md`, *Mushroom placement*). The muzzle sits straight ahead of the pivot along the aim, so the line of every shot passes through the pivot whatever its angle. `Pivot` follows the cannon as it stands, half a unit low until its entrance has played and punched back by each shot's recoil; `RestingPivot` does not. `ThrowerController.Start()` captures it once, before the entrance is subscribed, as `ThrowerView.PositionAfterEntrance`: where the view stands in the scene plus the offset its entrance moves it by
