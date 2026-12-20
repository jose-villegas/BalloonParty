# UI

All HUD and menu elements. Each sub-folder owns one distinct player-facing feature.

`RollingCounterDisplay` forwards values and placeholders to the shared odometer. Showing a placeholder cancels any active roll, and the next value appears immediately.

Each self-contained UI section has its own VContainer child scope, inheriting all game services from `GameLifetimeScope` while keeping its registrations local.

## Scopes

| Scope | GameObject | Registers |
|---|---|---|
| `ScoreUILifetimeScope` | Score UI Canvas root | Injects scene-placed `ColorProgressBar` instances via `RegisterBuildCallback`; binds `ScoreCounterLabel` and `LevelLabel` |
| `LevelUpLifetimeScope` | LevelUp popup root | `LevelUpPopUp`, `CinematicEndGate(LevelCompleteHit)` (by concrete type — the popup injects it directly, not `IReadyGate`) |
| `ShieldUILifetimeScope` | Shield HUD root | `ShieldCounterLabel[]`, `ShieldCounterAnimation` |
| `HealthUILifetimeScope` | Hearts HUD root | Binds `HealthCounterLabel`s to `IPlayerHealth.Current`; `HeartTrailController`, the `Heart` trail endpoint |
| `DangerUILifetimeScope` | Danger overlay root | Binds `DangerGradientView`s to `IDangerLevel.Level` |
| `GameOverLifetimeScope` | Game-over screen root | Empty child scope on the screen root (`GameOverScreen` itself is injected by `GameLifetimeScope`) |

## Feature folders

| Folder | What it owns | Scope |
|---|---|---|
| `Score/` | Progress bars, score trail orbs, floating notices, score/level labels, `ScoreUILifetimeScope` | `ScoreUILifetimeScope` (child of `GameLifetimeScope`) |
| `LevelUp/` | Full-screen level-up ceremony popup (`LevelUpPopUp`) | `LevelUpLifetimeScope` (child of `GameLifetimeScope`) |
| `Shields/` | The shields-per-ball counter and its animation | `ShieldUILifetimeScope` (child of `GameLifetimeScope`) |
| `Health/` | Hit-point counter label and heart trails to overflow pops | `HealthUILifetimeScope` (child of `GameLifetimeScope`) |
| `Danger/` | Space-danger gradient overlay (`DangerGradientView`) | `DangerUILifetimeScope` (child of `GameLifetimeScope`) |
| `GameOver/` | Loss screen (`GameOverScreen`) — see `GameOver/README.md` | `GameOverLifetimeScope` (child of `GameLifetimeScope`) |
| `Tooltip/` | The on-screen tooltip (`TooltipBanner`): shows each `TooltipMessage` briefly — see `Tooltip/README.md` | `GameLifetimeScope` (`RegisterComponentInHierarchy`) |
| `HeadsUp/` | Handwritten heads-ups (`PLAN-HeadsUp.md`); the view half: `HeadsUpLayer` draws what `Game/HeadsUp/` lets through as pooled `HandwrittenHeadsUp` lines, packed clear of each other (`HeadsUpPacking`) and written on as if by a pencil (`WriteOnText`) — see `HeadsUp/README.md` | `HeadsUpLayer`: required in the Game scene, `GameLifetimeScope` (`RegisterComponentInHierarchy`, as `IHeadsUpPresenter`) |
| `CardReveal/` | The card reveal on a level-up: a balloon pops and ribbons carry the won card — see `CardReveal/README.md` | `CardRevealView` on the Game scene's `CardRevealCanvas`, injected by `GameScopeRegistration`'s scene-view pass |
| `Telemetry/` | Catalog-driven stats labels — drop `MetricLabel` on a `TMP_Text`, author the format string, and pick a value from a dropdown generated out of `MetricCatalog`; no code needed per label. Any UI scope that wants labels must call `MetricLabelRegistration.RegisterMetricLabels(scope)` — see `Telemetry/README.md` | Already wired into `LevelUpLifetimeScope` and `GameOverLifetimeScope` |
| `ClothRibbon/` | A ribbon of cloth with writing on both faces, hanging from a spring line, simulated as points joined by springs (`RibbonCloth`); carried by the launch screen's balloons — see `ClothRibbon/README.md` | — (plain views, driven by their owner) |
| `Binding/` | Shared reactive binding helpers — `IReactiveBindable<T>`, `ICounterDisplay` (strategy interface for counter rendering), `ReactivePropertyBinder`, and the `RegisterBoundViews` scope extension used by the Health and Danger scopes | — |

Root-level helpers: `TimeOfDayTurn` (turns a shine drawn facing right to face the time-of-day light, for a shine with a direction of its own, such as the settings cog's arc; `TimeOfDayOrbit` moves a highlight round a centre without turning it), `ReactiveCounterLabel` (abstract base for counter labels — subscribes a reactive `int` property and delegates rendering to an `ICounterDisplay` sibling resolved via `GetComponent`), `RollingCounterDisplay` (rolling-odometer `ICounterDisplay` backed by `RollingTextAnimator`), `PlainCounterDisplay` (plain thousands-formatted `ICounterDisplay`), `FormattedLabel` (captures a label's authored text as a `{0}` template), `RectAnchorMath` (static `RectTransform` position math), `CameraFittedCanvas` (keeps a World Space canvas over the main camera's view each frame, sized as the `CanvasScaler` sizes a screen canvas, so UI laid out for the screen is drawn in the scene and lit with it; it follows the camera's zoom and pan — the card reveal's canvas, `CardReveal/README.md`), `CanvasLeastHeight` (beside a `CanvasScaler` that matches between width and height: keeps the canvas at least so many units tall by leaning the match toward the height on a squarer screen, so what is stacked on it still fits; on the launch canvas, 346 units, a 3:4 tablet's height), `CardFit` (between a pop-up and its card, stretched over the pop-up: scales the card down, never up, so that it, its title plaque and its shadow stay on the screen less a margin, on a 16:9 phone or the area a phone leaves around its camera cutout; it measures the card in the card's own space, so the card can animate its own scale on top, and refits when the card or the screen changes size; every card `Editor/UiTheme` builds has one), `TapRelay` (passes a tap on its object to a `ScaleDownButton` elsewhere, so that button's press plays and its actions run: each launch balloon's banner, its ribbon, presses that balloon; a hidden button isn't pressed), and `CanvasCameraBinder` (binds a Screen Space - Camera canvas's root at runtime to the persistent camera's HUD overlay, `Display/HudCamera`, found under `Camera.main`, so the HUD draws after the scene's tonemapping; that camera lives on a `DontDestroyOnLoad` prefab and can't be wired to a canvas at edit time — place it alongside each HUD's root `Canvas`).

### How a pop-up comes and goes

`PopupFloat` moves a pop-up like a balloon, always up. It fades in rising to its place from a little below, growing to
its size, goes slightly past it and settles back; closed, it leaves the same way, up from its place and gathering speed
as it fades. Its backdrop fades with it, and at rest nothing moves or runs. Every pop-up uses it: the settings menus, the
language list over them, the scoreboard and the game-over screen. A new one gets it from `Editor/UiTheme.Floats`.
(The level-up pop-up, switched off by its `_pickScreen`, has an Animator of its own.)

- **One tuning for all.** Every pop-up shares `Configuration/PopupFloatTuning.asset`: how long each way
  takes, how far it travels and its first size.
- **`Open` and `Close`** are for a pop-up whose object is inactive while it is closed: it goes inactive once it has
  faded. `Enter` and `Leave` are for one that stays active, as the game-over screen must. Either way it takes no taps
  from the moment it is let go.
- **It moves the layer round the panel** (`CardFit`'s), not the panel, whose place `CardFit` reads to fit it to the
  screen. Only the scale is the panel's own.
- **It runs on real time**, as the settings menu stops the game's.

## Game start

Scene loading is handled by `SceneTransition` (in `Shared/`) — a MonoBehaviour wired directly to the start button's `onClick` in the Inspector. No dedicated start-screen component is needed.

## Interactions

- **ScoreController / LevelController** — all score UI subscribes to `TotalScore` / `Level` reactive properties and `ScorePointsGroupMessage` (from `ScoreController`) / `ScoreLevelUpMessage` (from `LevelController`) events; `ColorProgressBar` reads the current streak via `ScoreController.GetStreak` for displaying streak notices
- **ScoreTrailService** — `ColorProgressBar` registers trail target providers and subscribes to `ScoreTrailArrivedMessage`; `LevelUpPopUp` reads target positions for fill trail origins
- **LevelUpPopUp ↔ ColorProgressBar** — popup publishes `LevelUpFillTrailsMessage` to drain bars in sync with fill trails, and `LevelUpDismissedMessage` to apply the new max and reset
- **RunUpgrades** — `IShieldsPerBall`: the shields every new ball starts with. `ShieldCounterAnimation` binds the shield labels to it once; each ball shows its own shields in flight (`ProjectileShieldView`)
- **ILevelThresholds / IScoreTrailConfig** — read for point thresholds and trail animation timing
