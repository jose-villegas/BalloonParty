# Game/Level

Owns everything about the player's climb through levels: the current level and per-colour
progress, the **level-up ceremony** (detection → popup → Ascent), and the **per-level
difficulty mix** each level resolves to. Level logic lives here, not in `ScoreController` —
scoring only tallies points and hands them to `ILevelProgress`.

## Components

| File | Responsibility |
|---|---|
| `LevelController.cs` | The progression owner (plain C# `IStartable`/`ITickable`/`IRunResettable`, implements `ILevelProgress`). Holds the current `Level`, per-colour confirmed + projected progress, and the `LevelUpPhase`. Detects a level-up at claim-time via projected progress (`TryBeginCompleting`), waits for `ProjectileDestroyedMessage` → `OnFlightEnded`, publishes `ScoreLevelUpMessage`, and drives the ceremony. An `ITimeScaleClaims` exclusive claim drives the slow-mo beat curve, followed by a non-exclusive ramp-up through the remainder of the flight. |
| `LevelUpPhase.cs` | The ceremony as one explicit state — `Playing → Completing → Pending → Transitioning → Playing`. Replaces the old scattered guard flags: a level-up is only *detected* in `Playing`, the projectile finishes its flight during `Completing`, and every out-of-phase input is rejected. |
| `ILevelProgress.cs` | Read surface of progression: `Level`, `Phase`, `GetRequiredPoints`/`GetProgress`, `WillLevelUp` (projected), `ClaimProgress` (the scoring write-back, capped per level, banking the excess), and `ExcessPoints`/`TotalExcessPoints` (the run-scoped banked excess). |
| `BonusLevelCue.cs` / `IBonusLevelCue.cs` | Says when a purple (extra-colour) level starts, so the screen can name it a bonus (`UI/CardReveal/CardRevealView` plays a `Bonus` ribbon off it): `Started` fires the level number once per level, as navigation reaches `Game` on it (after the level-up's ascent, or a retry). A run reset forgets the level, so a retry announces it again |
| `LevelDifficultyResolver.cs` | Resolves and caches the live per-level mix (implements `IActiveLevelParameters` + `ILevelThresholds`). On level-up it re-resolves `LevelParameters` for the new level, bridging the level's weights onto the balloon/item catalogs and computing the allowed-colour set. Also exposes the per-level points threshold, delegating to `ILevelPacingConfiguration.ThresholdForLevel` with whether the run rolls that level an extra-colour one (its points split over one more colour). |
| `IActiveLevelParameters.cs` | Single read surface for the live difficulty mix (`Current`), with the level it was resolved for (`Level`). Never read `ILevelPacingConfiguration` directly. Whatever must match what `Current` says reads `Level` here and not `ILevelProgress.Level`: the two are set by different messages, and between a level-up and its dismissal `Current` is already the next level's. |
| `ILevelThresholds.cs` | The per-level score goal (`PointsRequiredForLevel(level)`) for any level, not just the active one. |
| `LevelTransitionController.cs` | The **Ascent** — the level-transition cinematic. Phase-driven (see below); holds `PauseSource.LevelTransition` for the whole sequence. |
| `TimeOfDayCycle.cs` | Night-mode's time-of-day *policy*: picks the ambient light angle for the current level (level 1 = the authored rest direction, each further level adds a fixed step) and pushes it to `TimeOfDayService`, which owns the actual light globals (see `Shared/SceneLight/README.md`). Snaps to the level's angle on start and on a run reset; sweeps to the new angle only on `Phase → Transitioning`, over unscaled time so it plays through the transition pause. The angle is never wrapped, so the sweep always goes forward, even across the midnight→dawn seam. Its reset order deliberately runs *after* `LevelController`'s, so a restart's snap reads the run's actual start level (which can be > 1 via the dev cheat), not an assumed level 1. A no-op entirely when night mode is off. |
| `ScenarioController.cs` | Keeps the backdrop on the current level's scenario (`LevelBackdrop.BackdropForLevel`, for this run's `IRunSeed`: the scheduled sky, meadow or water, or paper on a bonus level), by writing the `ActiveScenario` model (`Scenario/`). Cuts on start and on `RunResetMessage` with the board reset (an immediate restart). Reveals through the mist on `LevelAscendStartedMessage`, when the level has already advanced, over the Ascent's length, and on `RestartRiseStartedMessage`, over the restart rise's: the loss cinematic sends it once the new scenery is placed, since the reveal scales the content root and scenery placed under a scaled root keeps the wrong offset. Both come after every `IRunResettable`, so the restart level and a fresh run's seed are in place. The end of either beat (`LevelTransitionCompletedMessage`, `RunRestartCompletedMessage`) cuts to the level's scenario, which settles a reveal that was skipped or never started. See `Scenario/README.md` and `Plans/PLAN-TerrainBiomes.md`. |

## The level-up ceremony (flag-then-orchestrate)

Progress lands via **score trails**: `ScoreController` publishes points, and each trail's arrival
fires `ScoreTrailArrivedMessage`. `LevelController.OnTrailArrived` confirms progress (capped at the
projected claim so a previous-level straggler can't re-inflate it).

The level does **not** advance the moment the bars fill — the ceremony is orchestrated so the shot
keeps flying and the animations have a stable state to play against:

1. **`Playing → Completing`** — detection is at **claim-time** (`TryBeginCompleting`): when `ClaimProgress`
   projects that all colours will reach threshold, it immediately flags `Completing` and claims an
   exclusive time-scale (`ITimeScaleClaims.ClaimExclusive`). The ball keeps flying — no pause.
   The exclusive claim drives the authored **beat curve** (evaluated in unscaled time over the curve's
   duration). When the curve completes (`t ≥ 1`), the exclusive claim is released and a **ramp-up**
   begins: time linearly interpolates from 1 → `LevelCompleteRampUpScale` over
   `LevelCompleteRampUpDuration` (both from `IRunConfig`), using a **non-exclusive** `Claim` — the
   min-wins rule means any freeze (e.g. a popup pause) still overrides. The flight continues at the
   ramping speed until the **last** ball in flight dies. A 15 s watchdog (diagnostic only — it logs and abandons,
   never force-destroys) fires if a ball still hasn't died. These clocks count a frame as at most
   `Time.maximumDeltaTime`: the first frame back from the background is as long as the time away, and counted whole
   it would run out the watchdog at once. A complete level whose ceremony was abandoned while the run goes on is
   detected again as the next flight ends, so it can't stay complete and unfinished. Separately, once the beat has played and `IRunConfig.LevelCompleteFlightGrace` more seconds have passed, any balls still flying are force-destroyed once (`ForceDestroyProjectileMessage`) so the level-up can present; a tough a piercing ball already plowed through still discharges and scores, and progress past the cap is banked.
2. **`Completing → Pending`** — `ProjectileDestroyedMessage` of the last ball in flight is the **sole trigger** for presenting the
   popup (`LevelController` asks `IProjectileRegistry.InFlightCount` whether balls are still flying; the ceremony waits for the last one, not the first to land). A last ball that dies while the beat is still playing (a Snipe lance whose discharge at its death wall completes the level dies in the same step) does not cut the beat short: `Tick` presents when the beat ends, so the slow-mo focus lands on the ball, which the thrower holds where it died until then. `OnFlightEnded` releases any remaining time-scale claims, then — if the run is still in
   `NavigationState.Game` — snapshots the completed colours, publishes
   `ScoreLevelUpMessage(newLevel, colours)`, transitions nav to `LevelUp`, and records the pending
   level. **The `Level` integer and progress have not changed yet.** While `Completing` the spawn wave,
   the thrower's reload, and loose pop-spawns are held (they see `Phase != Playing`).
3. **`Pending → Transitioning`** — the popup is dismissed (`LevelUpDismissedMessage`): by a card pick on a level-up that deals cards, or straight after the hit beat on one that doesn't (see `UI/LevelUp/README.md`). *Now*
   `Level` advances to the pending value and progress resets to zero.
4. **`Transitioning → Playing`** — the Ascent reports it has settled (`LevelTransitionCompletedMessage`),
   so scoring reopens. `LevelController.OnTransitionCompleted` also owns the nav return to
   `NavigationState.Game`, but only if nav is still `LevelUp`; a loss that reached `GameOver` during the
   transition is left untouched.

`Phase` is the cue the rest of the ceremony reads instead of inferring from nav/pause: the popup shows
on `ScoreLevelUpMessage`, and the Ascent (`LevelTransitionController`) starts on
`Phase → Transitioning` — deterministic, fires exactly once, no extra re-entrancy flag.

### Abort recovery

If the run leaves gameplay before the flight ends (loss committing, game-over nav), `OnFlightEnded`
calls `AbandonCeremony`, which resets `Phase` to `Playing` and publishes `LevelUpAbandonedMessage`.
The thrower uses this to perform the reload that was held during `Completing`. Similarly,
`LevelUpCinematic.AbortSession` (loss certain mid-pan-in) publishes `LevelUpAbortedMessage`;
`LevelController` treats that the same way while `Phase == Pending` — resets phase and returns nav
from `LevelUp` to `Game`. Because this happens before dismissal, the current `Level` and confirmed
progress stay on the pre-level-up state.

### Banked excess

`ClaimProgress` caps `granted` at one level's worth per colour — a pop landing a colour past its
threshold still only grants the remaining room, and progress still resets to zero at level-up. The
excess past the cap doesn't feed back into progress, but it isn't discarded either: it's banked
per colour (`_bankedExcess`, exposed as `ExcessPoints`/`TotalExcessPoints`) as a run-scoped running
total that accumulates across levels and is logged (editor/dev builds) as it accrues. The bank is
cleared only on a run reset (`ClearRunState`), never at level-up, and the dev cheat
(`CheatState.BlockLevelUp`) never banks because it doesn't advance real progress. Nothing in
gameplay or UI reads the bank today — it's reserved for a future per-level currency system
(Balatro-style) feeding the level-up popup.

## The Ascent (level transition)

`LevelTransitionController` subscribes to `Phase → Transitioning` and holds
`PauseSource.LevelTransition` for the whole run so the thrower and spawn-loss checks stay inert until
the reveal is ready. Its sequence (see the file for the full choreography): wait for any in-flight
cinematic + the overflow drain → float the old level's balloons away via the injected `IBoardEffect`
(bound to `BoardFloatAwayEffect`: each balloon rises on a curve while swaying side-to-side, tilting
into the sway — they *survive*, unlike the game-over's pop) → slide the **outgoing content** out the
bottom on a shared conveyor while the **new** scenario descends into place, then reopen scoring. The
Ascent moves the shared `ScenarioContentRoot`, not the camera; the camera un-zoom is driven earlier by
`LevelUpCinematic.EndPanIn` (via `CinematicCameraRig.RestoreCurveDriven`, using the `LevelCompleteRestore`
segment's curve while still following the projectile) — `LevelTransitionController` does not touch the
camera. Its tuning is `ICinematicsSettings.LevelAscend` — see `Game/Cinematics/README.md` and
`Configuration/README.md`.

## Difficulty resolution

`LevelDifficultyResolver` resolves `LevelParameters` for the current level on start, on level-up, and
on run reset (before the grid respawns, `RunResetOrder.Derived`). It asks
`ILevelPacingConfiguration.ParametersForLevel(level)` for the level's `RangedLevelParameters`. Every positive
level is **generated** (`LevelGenerator`, see `Configuration/Level/`); only a negative level, reached by the
start-level cheat, picks an authored debug preset. It then resolves the `RangedValue` bands with an rng seeded
from `SeedForLevel(level)` (xor a separate salt, so it doesn't share the generator's stream) rather than a
per-run one, so a retry of a level rolls the same counts. Finally it bridges the result onto the catalogs:
balloon/item **type gates** (a type absent or zero-weight in the level's set is excluded) with effective
weight `catalogEntry.Weight × levelWeight.Weight`, and the allowed-colour set from the level's colour mask.
Consumers read only `IActiveLevelParameters.Current` — see `Configuration/Level/` for the authored
config and `LevelParameters`.

What a level's scenario decides rides on the same parameters. They carry the scenario the level is scheduled in
(`ScheduledScenario`, read by `UnbreakableFormationService` to pick the formation templates the unbreakables stand
in: snakes only on the meadow), and on the meadow the level's mushroom count as a `GridActorType.Mushroom` gate;
elsewhere they carry no mushrooms.
