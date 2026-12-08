@page style_guide Code Style Guide

# Code Style Guide

> This document is the authoritative reference for architecture, code standards, and framework usage across `Assets/Source/`. All new code must conform to the rules defined here.

---

## Architecture — MVC

The codebase follows a strict MVC split enforced at the type level:

| Layer | Type | Rules |
|---|---|---|
| **Model** | Plain C# class | Holds reactive state (`ReactiveProperty<T>`). No Unity dependencies, no `MonoBehaviour`. |
| **View** | `MonoBehaviour` | The only layer that touches Unity APIs (transforms, renderers, UI, physics). Reads model state via UniRx subscriptions. Publishes input/events via MessagePipe. |
| **Controller** | Plain C# class | Registered via `Register<T>` or `RegisterEntryPoint<T>`. Uses VContainer lifecycle interfaces (`IStartable`, `ITickable`, `IFixedTickable`) instead of Unity's `Start()` / `Update()`. No `MonoBehaviour`, no `transform`. |

When a controller needs engine interaction, split into a thin **View** (MonoBehaviour) + **Controller** (plain C# class). Wire them via a child `LifetimeScope` on the view's GameObject.

---

## Stack

| Library | Role |
|---|---|
| [VContainer](https://vcontainer.hadashikick.jp/) | Dependency injection — `LifetimeScope`, `[Inject]`, `IStartable` / `ITickable` |
| [UniRx](https://github.com/neuecc/UniRx) | Reactive state — `ReactiveProperty<T>`, `Subject<T>`, `.Subscribe()` |
| [MessagePipe](https://github.com/Cysharp/MessagePipe) | Pub/sub messaging — `IPublisher<T>` / `ISubscriber<T>` |
| [UniTask](https://github.com/Cysharp/UniTask) | Async — `async UniTask`, `async UniTaskVoid`, `UniTask.Delay`, `UniTask.Yield` |
| [DOTween](http://dotween.demigiant.com/) | Tweening — animations, sequences, paths |

---

## Dependency Injection — VContainer

### Scopes

Each self-contained feature or prefab owns its own child `LifetimeScope`. Child scopes inherit all parent registrations automatically.

```csharp
// GameLifetimeScope — composition root, runs at -5001
[DefaultExecutionOrder(-5001)]
public class GameLifetimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.Register<SlotGrid>(Lifetime.Singleton);
        builder.RegisterInstance<IProjectileFlightConfig>(_projectileFlightConfig);
        builder.RegisterEntryPoint<BalloonBalancer>();

        var options = builder.RegisterMessagePipe();
        builder.RegisterMessageBroker<ActorHitMessage>(options);
    }
}

```

**Current scope hierarchy:**

| Scope | Base | Lives on |
|---|---|---|
| `AppLifetimeScope` | `LifetimeScope` | The VContainer **project root** (`VContainerSettings.asset`) — a `DontDestroyOnLoad` prefab instantiated once for the whole session, before any scene scope builds. Parents both `LaunchLifetimeScope` and `GameLifetimeScope` |
| `LaunchLifetimeScope` | `LifetimeScope` | Launcher scene root (child of `AppLifetimeScope`) — essentially empty; the app root already provides everything the launch screen needs |
| `GameLifetimeScope` | `LifetimeScope` | Game scene root (child of `AppLifetimeScope`) |
| `ThrowerLifetimeScope` | `LifetimeScope` | Thrower GameObject |
| `ScoreUILifetimeScope` | `LifetimeScope` | Score HUD canvas root |
| `LevelUpLifetimeScope` | `LifetimeScope` | LevelUp popup root |
| `ShieldUILifetimeScope` | `LifetimeScope` | Shield HUD root |
| `HealthUILifetimeScope` | `LifetimeScope` | Hearts HUD root |
| `DangerUILifetimeScope` | `LifetimeScope` | Danger overlay root |
| `GameOverLifetimeScope` | `LifetimeScope` | Game-over screen root |

> **Note:** Balloon and projectile prefabs do not use child scopes. Their `[Inject]` fields are populated via `InjectingPoolChannel` (flat `IObjectResolver` injection without container creation).

`AppLifetimeScope` owns everything the single, persistent camera and the interactive backdrop need
regardless of navigation state: the display config, the ambient time-of-day owner
(`TimeOfDayService`/`TimeOfDayClock`), the whole camera pipeline (ortho sizing, scene capture,
screen-space light, background tint, cinematic view, camera-shake view), and the camera-independent
backdrop fields (disturbance, background cloud, the sky-scatter quad, the shared impact bus,
`ScenarioContentRoot`, and the launch finger-poke). Per-run gameplay — the local light field, smoke, and
everything under `GameScopeRegistration` — stays in `GameLifetimeScope`, resolving those singletons from
the parent.

**Configuration assets registered in `GameLifetimeScope`:**

| Asset | Type | Injected as |
|---|---|---|
| `ProjectileFlightConfig` | `ScriptableObject` | `IProjectileFlightConfig` |
| `SlotGridConfig` | `ScriptableObject` | `ISlotGridConfig` |
| `PredictionTraceConfig` | `ScriptableObject` | `IPredictionTraceConfig` |
| `RunConfig` | `ScriptableObject` | `IRunConfig` |
| `ProjectileVisualConfig` | `ScriptableObject` | `IProjectileVisualConfig` |
| `BalloonsConfiguration` | `ScriptableObject` | `IBalloonsConfiguration` |
| `GamePalette` | `ScriptableObject` | `IGamePalette` |
| `GameDisplayConfiguration` | `ScriptableObject` | `IGameDisplayConfiguration` (also registered by `AppLifetimeScope`, whose copy backs the persistent camera pipeline — both serialized fields must reference the same asset) |
| `ItemConfiguration` | `ScriptableObject` | `IItemConfiguration` |
| `GridActorConfiguration` | `ScriptableObject` | `IGridActorConfiguration` |
| `OverflowSettings` | `ScriptableObject` | `IOverflowSettings` |
| `CinematicsSettings` | `ScriptableObject` | `ICinematicsSettings` |
| `PuffCloudSettings` | `ScriptableObject` | `IPuffCloudSettings` |
| `BushSettings` | `ScriptableObject` | `IBushSettings` |
| `DisturbanceFieldSettings` | `ScriptableObject` | `IDisturbanceFieldSettings` |
| `SpeckFieldSettings` | `ScriptableObject` | `ISpeckFieldSettings` |
| `FlyingTrail` | Prefab instance | `FlyingTrail` (concrete) |
| `PauseService` | Singleton service | `PauseService` (concrete) |

### Instantiating prefabs with child scopes

| Scenario | Method |
|---|---|
| Prefab has a `LifetimeScope` with local registrations | `parentScope.CreateChildFromPrefab(prefab)` |
| Prefab has no `LifetimeScope`; single component needs injection | `resolver.Instantiate(prefab)` |

Never use plain `Object.Instantiate` for prefabs with a `LifetimeScope` — the scope's `FindParent()` races with sibling `Awake()` calls and may fail.

### Eager creation for `RegisterComponentOnNewGameObject`

VContainer singletons are lazy — the GameObject is only created when resolved. Use `RegisterBuildCallback` to force creation at scope build time:

```csharp
builder.RegisterBuildCallback(resolver => resolver.Resolve<CheatConsoleView>());
```

### Injection timing

`[Inject]` runs during `Build()` — inside the scope's `Awake()` — **before** Unity calls `Awake()` on the target. Do not rely on `Awake()`-initialized fields inside an `[Inject]` method.

---

## Reactive Programming — UniRx

```csharp
// Observe model state — auto-updates view on change
model.Color.Subscribe(c => _renderer.color = _config.BalloonColor(c)).AddTo(this);

// Pooled views: use CompositeDisposable instead of AddTo(this)
// AddTo(this) ties disposal to MonoBehaviour destruction, which never fires for pooled objects.
private readonly CompositeDisposable _bindDisposables = new();

void Bind(IBalloonModel model)
{
    _bindDisposables.Clear();
    model.Color.Subscribe(UpdateColor).AddTo(_bindDisposables);
}

void OnDespawned() => _bindDisposables.Clear();
```

---

## Messaging — MessagePipe

Use MessagePipe for communication between systems that should not hold direct references to one another.

```csharp
// Publisher
[Inject] private IPublisher<BalanceBalloonsMessage> _publisher;
_publisher.Publish(new BalanceBalloonsMessage());

// Subscriber
[Inject] private ISubscriber<ActorHitMessage> _subscriber;
_subscriber.Subscribe(msg => OnHit(msg)).AddTo(_disposable);
```

> **Exception — `ActorHitMessage` is never published directly.** Producers route hits
> through `IHitDispatcher` (`Game/HitPipeline`), which runs the order-dependent stages
> (score/streak recording) synchronously before broadcasting to the bus. Subscribing to
> `ActorHitMessage` is fine for order-independent observers; publishing it raw skips
> scoring.

### Message design rules

- **Carry relevant data.** If a subscriber needs the source object (model, position, etc.), include it in the message struct rather than forcing the subscriber to inject the producer.
- **Prefer decoupling over direct injection** between unrelated systems. A controller should not inject a UI component; instead publish a message that the UI subscribes to independently.
- **Empty structs are fine** for pure signals where no data is needed.
- **Messages always carry the read-only model interface** — never the writable one. Subscribers that need write access downcast explicitly at their own call site.

---

## Async — UniTask

All async work uses UniTask. No `StartCoroutine` / `IEnumerator` in new code.

```csharp
// Fire-and-forget (MonoBehaviour)
private async UniTaskVoid DoSomethingAsync()
{
    await UniTask.Delay(500, cancellationToken: destroyCancellationToken);
    await UniTask.WaitUntil(() => _ready, cancellationToken: destroyCancellationToken);
    await UniTask.Yield(cancellationToken: destroyCancellationToken);
}
SomeAsync().Forget(); // required at call site

// Fire-and-forget (plain C# class — manual CancellationTokenSource)
private readonly CancellationTokenSource _cts = new();
SpawnAsync(_cts.Token).Forget();

// Paused-game delays (Time.timeScale = 0)
await UniTask.Delay(1000, ignoreTimeScale: true, cancellationToken: destroyCancellationToken);
```

**Cancellation:**
- MonoBehaviours: use `destroyCancellationToken` — auto-cancels on destroy.
- Plain C# classes: use a `CancellationTokenSource` with manually controlled lifetime.
- Child components of pooled objects: `destroyCancellationToken` fires on actual destruction only (not on pool deactivation), so it is safe to use on pool-child MonoBehaviours.

---

## Navigation State

App-wide navigation is tracked via a static `Navigation` class (in `Shared/GameState/`) holding a `ReactiveProperty<NavigationState>`. Any system can observe or transition the current state without DI wiring across scene boundaries.

```csharp
using BalloonParty.Shared.GameState;

// Observe
Navigation.Current.Where(s => s == NavigationState.Game).Subscribe(...);

// Transition
Navigation.TransitionTo(NavigationState.LevelUp);
```

### States

| State | Meaning | Set by |
|---|---|---|
| `Launch` | App startup, Launcher UI visible | Default (initial value) |
| `Game` | Active gameplay, thrower and balloons active | `NavigationTrigger` on the Launch play button; `RunController.RestartRun` |
| `LevelUp` | Level-up popup visible, game paused | `ScoreController` on level threshold |
| `GameOver` | Run over, loss screen visible | `RunController.EndRun` when the HP pool empties (see `Game/Run/`) |

### Scene preloading flow

There is only **one** camera for the whole session (owned by `AppLifetimeScope`, the persistent app
root), so Launch and Game always render through the same camera and pipeline — no compositing pop at
Play. `SceneTransition` still additively preloads the Game scene ahead of time for prewarm (pools,
VContainer resolution), but the transition no longer swaps or suppresses a camera; it just reveals
gameplay on the one that's already rendering.

1. **Launcher `Start`** — `SceneTransition` loads the Game scene additively (rendering of its own cameras/canvases/listeners suppressed via `SuppressRendering`, since the Game scene still carries UI canvases that must not show yet). VContainer resolves, pools pre-warm asynchronously.
2. **Player taps Play** — `NavigationTrigger.Transition()` sets state to `Game`. `SceneTransition.Load()` restores the preloaded scene's suppressed components and unloads the Launcher. `NavigationCameraReveal` (`Display/`) reacts to the same `Navigation` state change by widening the persistent camera's culling mask from the Launch mask (backdrop + launch UI) to the full gameplay mask — the reveal, not a camera swap, is what makes gameplay visible.
3. **`GridSpawnerCoordinator`** — waits on `NavigationReadyGate(Game)` (`IReadyGate`), then runs all `IGridSpawner` implementations in `SpawnStage` order: `StaticActors(0)` → `DynamicActors(50)` → `BalloonActors(100)`. Spawners within the same stage run in parallel via `UniTask.WhenAll`.
4. **`ThrowerController`** — observes state reactively; plays entrance animation on `Game`, blocks input during `LevelUp`.

Quit, in the game's settings menu, runs this the other way without unloading the game: navigation goes back to `Launch`, `Game/LaunchReturnView` hides the game's canvases and loads the Launcher additively, and the Launcher's `SceneTransition` takes the loaded game as its preload (hiding a scene already hidden hands back the handle that holds it), so its way out shows the game again. See `Game/README.md`.

`CanvasCameraBinder` (`UI/`) binds each Screen Space - Camera canvas (Game/Launcher HUD) to the
persistent camera at runtime — that camera lives on a `DontDestroyOnLoad` prefab, so it doesn't exist
yet when a canvas would normally be wired to it at edit time.

### Editor standalone play

`EditorNavigationBootstrap` (editor-only) auto-transitions to `Game` when playing a scene directly, but only if the scene is the active scene (inert during additive preloading).

## Cinematic State

A static `Cinematic` class (in `Shared/GameState/`) tracks whether a cinematic sequence is playing. Mirrors the `Navigation` pattern — static reactive property, no DI required. Services that need to react to cinematic state changes query `Cinematic.IsPlaying` or subscribe to `Cinematic.Current`.

```csharp
using BalloonParty.Shared.GameState;

// Query
if (Cinematic.IsPlaying) return;

// Observe
Cinematic.Current.Where(s => s == CinematicState.None).Subscribe(...);

// Control (from the cinematic owner)
Cinematic.Begin(CinematicState.LevelCompleteHit);
Cinematic.End();
```

### States

| State | Meaning | Set by |
|---|---|---|
| `None` | No cinematic active | Default; `CinematicDirector.EndCinematic` |
| `LevelCompleteHit` | Hit phase — camera tracks the scoring projectile during the level-completing shot | `CinematicDirector.BeginCinematic` (via `LevelUpCinematic` at trail spawn) |
| `LevelCompleteRestore` | **Not played as a live cinematic state** — its segment's curve is read by `LevelUpCinematic.EndPanIn` to drive the curve-driven camera restore (`RestoreCurveDriven`); kept in the enum so appended values keep their serialized indices | — |
| `HeartDrain` | Overflow heart-drain beat — camera follows the in-flight hearts; does **not** block loss or camera shake | `CinematicDirector.BeginCinematic` (via `HeartDrainCinematic` on the first heart request) |
| `HeartDrainRestore` | The heart-drain's return to normal speed | `CinematicDirector.BeginCinematic` (via `HeartDrainCinematic` when the pile drains or the run ends) |

Per-state behaviour (traits, camera segment, tuning) lives in `CinematicsSettings` (`Configuration/`); see `Game/Cinematics/README.md`.

### Pause Integration

`PauseService` (in `Shared/Pause/`) provides logical pause coordination independently of `Time.timeScale`. It is a singleton registered in `GameLifetimeScope`.

```csharp
using BalloonParty.Shared.Pause;

// Signal
_pauseService.Pause(PauseSource.Cinematic);
_pauseService.Resume(PauseSource.Cinematic);

// Query
if (_pauseService.IsAnyPaused.Value) return;

// React via MessagePipe
_resumedSubscriber.Subscribe(msg => { if (msg.Source == PauseSource.Cinematic) ResumeWork(); });
```

During a level-up cinematic:
- **Projectile** checks `PauseService.IsAnyPaused` in `FixedUpdate`/`OnTriggerEnter2D` to freeze movement.
- **Trail spawning** is not explicitly gated — the projectile freeze prevents new pops, so no new trails are queued during the cinematic.
- **Balloon animators/particles** are frozen when the popup shows — the popup claims `TimeScaleSource.LevelUpPopup = 0` via `TimeScaleService` (visual freeze, separate from logical pause).
- **Score trails** (non-tipping) are never paused — they fly at normal speed during the cinematic.
- **Fill trails** — after the popup's appear animation finishes, `LevelUpPopUp` publishes `LevelUpFillTrailsMessage` to drain each `ColorProgressBar` slider in sync, then spawns decorative `FlyingTrail` orbs in unscaled time from bars to the level fill. These fly independently of `Time.timeScale` and `PauseService`.

See `Shared/Pause/README.md` for full documentation.

---

## Object Pooling

All pooling goes through `PoolManager` (singleton) and `PoolChannel<TItem>`. See `Shared/Pool/README.md` for full documentation.

Key rules:
- **The consumer that calls `Get()` is responsible for calling `Return()`** — items never self-return.
- Items signal completion via a callback passed into their `Play()` or `Setup()` call; the consumer bundles `Return()` into that callback.
- For effect VFX use `EffectView` / `SimplePoolChannel<EffectView>`. For particle-only effects use `PoolableParticle` / `ParticlePoolChannel`.
- Pooled `MonoBehaviour`s use `CompositeDisposable` instead of `AddTo(this)` for subscriptions — cleared on `OnDespawned()`.
- `OnDespawned()` must call `DOTween.Kill(transform)` and `tweenTracker.Kill()` to clean up any in-flight tweens before the instance is reused.

---

## Configuration — Single Source of Truth

Game data is split across focused ScriptableObjects, each registered as a singleton in `GameLifetimeScope` and injected via a read-only interface.

| Asset | Interface | What it holds |
|---|---|---|
| `ProjectileFlightConfig` | `IProjectileFlightConfig` | Projectile flight behavior — initial velocity, gravity, deflection, feel params |
| `SlotGridConfig` | `ISlotGridConfig` | Slot grid layout — play-area dimensions and slot positioning |
| `PredictionTraceConfig` | `IPredictionTraceConfig` | Prediction trace visualization — path rendering params and styling |
| `RunConfig` | `IRunConfig` | Run rules — starting hit points, max retries, the level-complete ramp-up curve, and two balance-experiment gates: `StreakGrantsShields` (off routes shields through items only) and `PlanShieldChains` (off restores the plain weighted item draw) plus its tuning block, `IShieldChainSettings`; and `DeflectChainShieldEvery`, the deflects in a row that pay a ball a shield (3; 0 = never) |
| `ProjectileVisualConfig` | `IProjectileVisualConfig` | Projectile visual tuning — glow, pierce spiral, scene light, shield-loss/pierce flash FX, death presentation |
| `BalloonsConfiguration` | `IBalloonsConfiguration` | Balloon prefab entries (weight, cap, nudge overrides, pop VFX), spawn line counts, animation range, balance delay, global nudge defaults |
| `GridActorConfiguration` | `IGridActorConfiguration` | Grid actor prefab entries (weight, max-count cap, `HitsToPop` for Gatekeeper) — read by procedural grid spawner (Phase 8.3) |
| `GamePalette` | `IGamePalette` | Named color entries — the single source for all balloon colors; `GetColor(name)` resolves to `UnityEngine.Color` |
| `GameDisplayConfiguration` | `IGameDisplayConfiguration` | Reference world dimensions and `GetOrthogonalSize()` for camera sizing |
| `ItemConfiguration` | `IItemConfiguration` | Per-item tuning — one `ItemSettings` entry per `ItemType`: activation frequency, weight, max cap, damage, type-specific params |
| `OverflowSettings` | `IOverflowSettings` | Overflow pile tuning — appear stagger, linger, pop interval, motion sharpness, arrival radius, heart-trail duration |
| `CinematicsSettings` | `ICinematicsSettings` | Cinematics tuning — one `CinematicStateEntry` per `CinematicState`: traits + camera-rig segment (timeScale curve, zoom/pan/followSpeed) + capability blocks |
| `PuffCloudSettings` | `IPuffCloudSettings` | Puff cloud visual tuning — noise animation speed, visual padding, sorting, `CloudPrefab` reference |
| `BushSettings` | `IBushSettings` | Bush visual tuning — prefab, variants, branch/leaf materials, sizes, sorting, animation speed |
| `DisturbanceFieldSettings` | `IDisturbanceFieldSettings` | Disturbance field tuning — RT resolution, diffusion, wind, displacement, performance thresholds, shader references, `StampProfile[]` |
| `SpeckFieldSettings` | `ISpeckFieldSettings` | Ambient speck-field tuning — motion/disturbance response, per-speck look, spawning/reduction (`SpeckProfile[]`, reduction curve). `SpeckField` keeps only its compute shader + material |
| `ThermalGovernorSettings` | `IThermalGovernorSettings` | Thermal frame-rate governor tuning — rate ladder, hysteresis thresholds/windows, poll cadence, `Enabled` flag. Null-safe: an unassigned asset falls back to a default instance so the governor works with no scene wiring (see `Shared/Thermal/README.md`) |

Rules:
- **Never hardcode** values that exist in a configuration asset.
- **Never duplicate** configuration data via `[SerializeField]` on individual systems. If a system needs a value, it injects the relevant configuration interface.
- **Always inject the read-only interface**, not the concrete SO type. Every SO implements an `I`-prefixed interface exposing only read-only properties. This prevents accidental mutation of SO fields at runtime.
- `IProjectileFlightConfig` / `ISlotGridConfig` / `IPredictionTraceConfig` / `IRunConfig` / `IScoreTrailConfig` live in `Shared/` (consumed by assemblies outside `Configuration`). All other interfaces live in `Configuration/` alongside their SO.
- New configuration fields are added to the appropriate asset type. If a new domain of settings grows large enough to stand alone, extract it into its own ScriptableObject rather than bloating an existing one.
- Collection properties on interfaces use `IReadOnlyList<T>` to prevent element assignment.

---

## Animation

All tween animations must reproduce the authored values **exactly**:

1. Read the target tween values from the relevant configuration interface (e.g. `IProjectileFlightConfig`, `IProjectileVisualConfig`) — never hardcode durations or distances.
2. Match the ease type. If no `SetEase` is specified, DOTween's default (`InOutQuad`) applies — do not add eases that weren't there.
3. `Time.timeScale = 0` freezes DOTween and physics. Animators that must play while paused need `updateMode = AnimatorUpdateMode.UnscaledTime`. UniTask delays that must resolve during pause need `ignoreTimeScale: true`.

> **Not everything is a tween.** High-frequency, many-instance motion runs through a central ticker instead of per-instance DOTween sequences — the balloon nudge out-and-back is driven by `BalloonMotionTicker` (`Balloon/Controller/`, pooled entries, zero per-nudge allocation). Ticker-driven motion escapes `transform.DOKill()`, so takeover/teardown must cancel it explicitly (`CancelNudge`). See `Nudge/README.md`.

---

## Unity Project Settings

**Never edit project settings files (`TagManager.asset`, `ProjectSettings/*.asset`) outside the Unity Editor.** These files contain internal IDs and cross-references that Unity manages. All changes to sorting layers, tags, and physics layers must be made through the Unity Editor's Project Settings window.

---

## Code Quality Constraints

### Comments

- **Only comment the *why***, never the *what* or *how*. If the code needs a comment to explain what it does, rename or refactor instead.
- **No redundant comments** — avoid `// inject dependencies`, `// constructor`, `// update position`.
- **No block comment headers** (e.g. `// ====== BalloonModel ======`).
- XML doc comments (`/// <summary>`) only on public API surfaces that are non-obvious to a consumer.

### Naming & Readability

- Code must be **self-explanatory through naming, namespaces, and context**.
- Prefer longer, descriptive names over short ambiguous ones (`FindOptimalEmptySlot` > `GetSlot`).
- Namespaces must reflect folder structure (`BalloonParty.Balloon.Model`, `BalloonParty.Slots`, etc.).
- Animator parameter names are cached as `private static readonly int Param = Animator.StringToHash("Param")` — never pass magic strings to `SetTrigger` / `SetBool`.
- Physics layer masks are cached as `private static readonly int Layer = LayerMask.NameToLayer("Name")` — never looked up per-frame. **Exception:** in `MonoBehaviour` subclasses, `NameToLayer` / `GetMask` cannot be called from a static field initializer (it runs in the static constructor, before the engine is ready). Use a lazy-init sentinel instead — initialize to `-1` in the field declaration and resolve once in `Awake`:

  ```csharp
  // MonoBehaviour — lazy-init (only safe option)
  private static int BalloonsLayer = -1;
  private void Awake()
  {
      if (BalloonsLayer == -1) BalloonsLayer = LayerMask.NameToLayer("Balloons");
  }

  // Plain C# class — static readonly is fine, no MonoBehaviour static-constructor restriction
  private static readonly int BalloonsLayer = LayerMask.NameToLayer("Balloons");
  ```

### Visibility

- **Default to `private`.** Only increase visibility when there is a concrete consumer.
- Expose only intentional service methods as `public`. Nothing is `public` "just in case".
- Prefer `internal` over `public` when the consumer is within the same assembly but outside the class.

### Architecture & Reuse

- **Before writing new code, check for existing methods** in the codebase that can be ported, extracted, or called directly.
- **Identify commonalities early** — if two controllers share a pattern, extract it.
- **Prefer generic implementations** over copy-paste specialisations.
- **Extension methods** over utility classes where possible — keep them in `Shared/Extensions/`.
- Keep classes **small and focused**. If a class is growing beyond one clear responsibility, split it.
- Avoid `static` state; prefer injected singleton services via VContainer.

### Formatting

- **Allman brace style** — every opening brace on its own line.
- **Braces are always required** for `if`, `else`, `for`, `foreach`, `while`, `using`, `lock`, and `fixed` — even single-line bodies.

---

## Member Ordering

Classes follow a strict top-to-bottom ordering across groups. Within a group, order by what reads most naturally — there is no alphabetical requirement.

### Fields & Properties

| # | Group | Example |
|---|---|---|
| 1 | **Constants** (`const`) | `private const float PickRadius = 0.25f;` |
| 2 | **Static readonly fields** | `private static readonly Color DefaultColor = Color.white;` |
| 3 | **`[SerializeField]` fields** | `[SerializeField] private SpriteRenderer _renderer;` — grouped by `[Header]` where useful |
| 4 | **`[Inject]` fields** | `[Inject] private SlotGrid _grid;` |
| 5 | **Readonly instance fields** | `private readonly List<Vector3> _path = new();` |
| 6 | **Mutable instance fields** | `private bool _active;` — always last among fields |
| 7 | **Auto-properties / expression-body properties** | `public string Name => "...";` |

**Key rule:** Fields decorated with an attribute (`[SerializeField]`, `[Inject]`) group by attribute, not by readonly/mutable.

### Methods

| # | Group | Notes |
|---|---|---|
| 1 | **Constructors** | Static constructors before instance constructors |
| 2 | **Unity lifecycle** | `Awake` → `OnEnable` → `Start` → `Update` → `FixedUpdate` → `LateUpdate` → `OnDisable` → `OnDestroy` → other callbacks |
| 3 | **`[Inject]` methods** | Immediately after lifecycle; injection wiring only |
| 4 | **Interface implementations** | `IStartable.Start()`, `ITickable.Tick()`, `IDisposable.Dispose()`, `IPoolable`, etc. |
| 5 | **Public methods** | |
| 6 | **Protected methods** | |
| 7 | **Private methods** | Helpers called only by one method may sit directly below their caller |

### Canonical Example

```csharp
public class BalloonRemoverCheat : MonoBehaviour, ICheat
{
    // 1. Constants
    private const float PickRadius = 0.25f;

    // 2. Static readonly fields
    private static readonly int CircleSegments = 32;

    // 4. [Inject] fields
    [Inject] private SlotGrid _grid;
    [Inject] private IHitDispatcher _hitDispatcher;

    // 5. Readonly instance fields
    private readonly List<Vector3> _path = new();

    // 6. Mutable instance fields
    private bool _active;
    private bool _dragging;

    // 7. Auto-properties
    public string Name => _active ? "Remove Balloons  [ON]" : "Remove Balloons";
    public string Section => "Grid";

    // Unity lifecycle
    private void Awake() { ... }
    private void Update() { ... }

    // Interface implementations
    public void Execute() { ... }

    // Private helpers
    private HashSet<Vector2Int> CollectHitSlots() { ... }
    private void RemoveBalloonsAlongPath() { ... }
}
```

---

## Model Interface Pattern — Read/Write Separation

Every model exposes two interfaces to enforce read/write separation at the type level:

| Type | Purpose | Typical consumer |
|---|---|---|
| `IModel` (e.g. `IBalloonModel`) | **Read-only** — `IReadOnlyReactiveProperty<T>` and read-only plain properties | Views, score controllers, messages |
| `IWriteableModel` (e.g. `IWriteableBalloonModel`) | **Mutable** — extends `IModel`; re-declares reactive properties with `new` to expose `ReactiveProperty<T>` | Controllers, spawners, any mutating code |
| `Model` (e.g. `BalloonModel`) | **Concrete class** — implements `IWriteableModel` | Construction sites only |

Rules:
1. **Use the narrowest interface.** Pass `IModel` unless mutation is required.
2. **Messages always carry the read-only interface.** If a subscriber needs write access, it downcasts explicitly.
3. **No view references on models.** Models must not hold back-references to views or `Transform`s. Reach the view via `SlotGrid.ViewAt(slotIndex)`.

```csharp
public interface IBalloonModel
{
    IReadOnlyReactiveProperty<string> Color { get; }
    IReadOnlyReactiveProperty<Vector2Int> SlotIndex { get; }
    IReadOnlyReactiveProperty<bool> IsStable { get; }
}

public interface IWriteableBalloonModel : IBalloonModel
{
    new ReactiveProperty<string> Color { get; }
    new ReactiveProperty<Vector2Int> SlotIndex { get; }
    new ReactiveProperty<bool> IsStable { get; }
}

public class BalloonModel : IWriteableBalloonModel
{
    public ReactiveProperty<string> Color { get; } = new();
    public ReactiveProperty<Vector2Int> SlotIndex { get; } = new();
    public ReactiveProperty<bool> IsStable { get; } = new(true);

    IReadOnlyReactiveProperty<string> IBalloonModel.Color => Color;
    IReadOnlyReactiveProperty<Vector2Int> IBalloonModel.SlotIndex => SlotIndex;
    IReadOnlyReactiveProperty<bool> IBalloonModel.IsStable => IsStable;
}
```

---

## UI Scope Architecture

Each self-contained UI panel or popup owns its own child `LifetimeScope`. Benefits: the popup resolves its dependencies from the game scope, keeps its registrations local, and can be opened in a standalone scene without the full game running.

**Rule:** Any UI element that is logically self-contained (a popup, a full-screen panel, a HUD section) gets its own `LifetimeScope`. Flat components that are always part of a larger panel stay registered in that panel's scope.

### Dynamically instantiated prefab scopes

Prefabs carrying multiple MonoBehaviours that need injection (e.g. projectile, balloon) use `LifetimeScope.CreateChildFromPrefab()`. The spawner injects the parent `LifetimeScope` and calls `parentScope.CreateChildFromPrefab(prefab)` — this deactivates the prefab before `Instantiate`, sets the parent reference, then reactivates so `Awake()` → `Build()` runs with the correct parent.

`RegisterComponentInHierarchy` scope boundary: for scene-based scopes, Unity searches the **entire scene**. For prefab-based scopes created via `CreateChildFromPrefab`, the search is limited to `GetComponentsInChildren`. Always confirm the component exists in the expected search space.

---

## Cheat Console

A runtime debug console in `Cheats/`. Press the **backtick** (`` ` ``) key to toggle. The entire system is wrapped in `#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE` and compiles out in ordinary release builds; **Tools → BalloonParty → Cheats In Release Builds** toggles the define to ship a release build with the console in (see `Cheats/README.md`).

**Adding a cheat:**
1. Implement `ICheat` — provide `Name`, `Section`, and `Tags[]`.
2. Inject whatever publishers or services it needs via the constructor.
3. Register in `GameLifetimeScope`: `builder.Register<YourCheat>(Lifetime.Singleton).AsImplementedInterfaces()`.

**Cheat ownership rule:** All logic specific to a cheat lives in the cheat class. Game systems must not expose methods solely to serve cheats. Cheats drive behaviour through the same messages and public APIs that gameplay uses.

---

## Logging

Use `Log` (`Shared/Diagnostics/`) instead of raw `Debug.Log` / `Debug.LogWarning` / `Debug.LogError`.

```csharp
Log.Info("Spawner", $"Spawned {count} actors");
Log.Warn("Grid",    "Row overflow");
Log.Error("Score",  "Negative attribution");
Log.Assert(hp > 0,  "Health", "HP went negative");
```

`Info` and `Assert` are `[Conditional]`-stripped from release builds — no `#if` guards needed at call sites. `Warn` and `Error` survive in all builds. The tag gives every call site a deterministic color in the Console and makes filtering easy.

---

## Gizmos & Editor Drawing

Two parallel drawing helpers provide identical method signatures and coordinate conventions across editor and runtime contexts:

| Helper | Location | API | Used by |
|---|---|---|---|
| `SceneDrawingHelper` | `Editor/` | `Handles` | Custom editors, `[InitializeOnLoad]` scene overlays |
| `GizmoDrawingHelper` | `Shared/Rendering/` | `Gizmos` | Any `MonoBehaviour.OnDrawGizmos` callback |

Both expose `DrawWorldRect(center, width, height, outlineColor, fillColor)` and `DrawWorldRectFromLimits(top, right, bottom, left, outlineColor, fillColor)` using the clockwise `Vector4` convention (top → right → bottom → left).

### Build-stripping rules

All gizmo-related code must be guarded with `#if UNITY_EDITOR` to compile out in builds:

1. **`GizmoDrawingHelper` itself** is wrapped entirely in `#if UNITY_EDITOR` / `#endif`. It lives in the runtime assembly (`Shared/Rendering/`) so runtime MonoBehaviours can reference it, but it compiles out completely in builds.

2. **Consumer MonoBehaviours** must wrap gizmo-only fields (`static readonly` colors, `[Inject]` dependencies) **and** the `OnDrawGizmos` method in `#if UNITY_EDITOR`. `OnDrawGizmos` is stripped automatically in builds, but fields and `[Inject]` decorations are **not** — they remain in the build, cause DI resolution overhead, and hold references that would otherwise not exist.

```csharp
public class SlotGridView : MonoBehaviour
{
#if UNITY_EDITOR
    private static readonly Color EmptySlotColor = new(1f, 1f, 1f, 0.2f);

    [Inject] private IProjectileFlightConfig _config;

    private void OnDrawGizmos()
    {
        // draw using _config and EmptySlotColor
    }
#endif
}
```

This ensures:
- No `[Inject]` resolution in builds for gizmo-only dependencies.
- No `static readonly` allocations for gizmo-only colors.
- The class compiles as an empty (or minimal) MonoBehaviour in release.

Fields shared between gizmo drawing **and** runtime logic (e.g. `SlotGrid _grid` used by both gameplay and `OnDrawGizmos`) should **not** be guarded — they are needed regardless.

---

## Living Documentation

Each feature folder contains a `README.md` describing its gameplay purpose, how it works, and how it interacts with other systems.

**Keep them current.** Update a folder's README whenever:
- A new mechanic is added or an existing one changes significantly.
- A system's responsibility shifts.
- Interactions with other systems are added, removed, or change in character.

**No implementation notes.** READMEs explain the current architecture as if it were always the intended design. They are written for a new developer reading the folder for the first time, not as a changelog.

---

## Enforcement Tooling

The style guide is enforced at multiple layers so violations are caught as early as possible:

| Layer | Tool | What it enforces |
|---|---|---|
| **IDE (real-time)** | `.editorconfig` | Allman braces, required braces, naming conventions (`_camelCase` fields, `PascalCase` members, `I`-prefixed interfaces), block-scoped namespaces, `var` usage, accessibility modifiers |
| **IDE (real-time)** | `BalloonParty.sln.DotSettings` | Rider/ReSharper-specific: member ordering warnings, modifier defaults, blank line rules, wrapping |
| **Git (per commit)** | `Tools/pre-commit` | Runs `style_audit.py` on staged `.cs` files; blocks commit when any **error** is found (relies on the auditor's exit code) |
| **CI (per PR/push)** | `.github/workflows/style-audit.yml` | Runs the linter self-tests then the full audit — pure Python, no Unity license. Fails on errors; warnings are printed for review |
| **Manual / CI** | `Tools/style_audit.py` | Field & method ordering, block/redundant comments, `StartCoroutine`/`IEnumerator`, magic strings (uncached animator/layer params), `AddTo(this)` in poolable classes, namespace mismatches, missing READMEs, and advisory checks (public-visibility, large/non-capturing lambdas, mutable params, **cognitive complexity** — methods over ~15 on an approximate SonarSource score) |

**Severity & exit code.** Findings are `[ERROR]` (hard rules — fail the run, exit 1, block commits/CI) or `[WARN]` (advisory/heuristic — printed but non-blocking). `--strict` promotes warnings to errors. The exit code is the contract: the hook and CI never parse stdout.

### Quick reference

```bash
# Full audit / single rule / single file
python3 Tools/style_audit.py
python3 Tools/style_audit.py --rule method-ordering
python3 Tools/style_audit.py --file BalloonView

python3 Tools/style_audit.py --fix       # auto-fix safe issues (braces, comments, namespace, blank lines)
python3 Tools/style_audit.py --strict    # treat warnings as errors

python3 Tools/test_style_audit.py        # linter's own fixture tests

# Install pre-commit hook (or: git config core.hooksPath Tools)
cp Tools/pre-commit .git/hooks/pre-commit && chmod +x .git/hooks/pre-commit
```

---


