using Baiyuandian.BounceLight;
using BalloonParty.Configuration;
using BalloonParty.Configuration.Effects;
using BalloonParty.Display;
using BalloonParty.Game.Cinematics;
using BalloonParty.Game.Leaderboard;
using BalloonParty.Game.Run;
using BalloonParty.Localization;
using BalloonParty.Scenario;
using BalloonParty.Shared;
using BalloonParty.Shared.Cadence;
using BalloonParty.Shared.Disturbance;
using BalloonParty.Shared.Pool;
using BalloonParty.Shared.Quality;
using BalloonParty.Shared.Rendering;
using BalloonParty.Shared.TimeOfDay;
using BalloonParty.Slots.Actor;
using Shared.Leaderboards;
using Shared.Localization;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The persistent app root: the single VContainer scope that lives for the whole session
    ///     (DontDestroyOnLoad) and parents both the Launcher and Game scopes. It owns everything the ONE
    ///     shared camera needs to render the same look in every navigation state — so Launch and Game render
    ///     through the same camera + rendering pipeline instead of swapping cameras (which caused the
    ///     backdrop/lighting "jump" at Play). Set this prefab as the VContainer project root
    ///     (<c>VContainerSettings.RootLifetimeScope</c>); it is instantiated once, before any scene scope
    ///     builds, so scene scopes resolve its registrations as a parent.
    ///
    ///     Owns: the display config; the ambient time-of-day owner
    ///     (<see cref="TimeOfDayService" />/<see cref="TimeOfDayClock" />); the camera pipeline (ortho sizing,
    ///     scene capture, screen-space light, background tint, cinematic view, camera-shake view); and the
    ///     camera-independent, interactive backdrop fields (disturbance + background cloud, plus the launch
    ///     finger-poke), so the launch begin-screen's live clouds no longer depend on the Game scene's
    ///     preload. Per-run gameplay — the local light field, smoke, and everything under RegisterGameplaySystems
    ///     — stays in the Game scope, which resolves these singletons from this parent.
    /// </summary>
    public class AppLifetimeScope : LifetimeScope
    {
        [SerializeField] private GameDisplayConfiguration _displayConfiguration;
        [SerializeField] private SceneLightFieldSettings _sceneLightFieldSettings;
        [SerializeField] private DisturbanceFieldSettings _disturbanceFieldSettings;
        [SerializeField] private BackgroundFieldSettings _backgroundFieldSettings;
        [SerializeField] private SkyScatterSettings _skyScatterSettings;
        [SerializeField] private Audio.Configuration.SoundBankConfiguration _soundBank;
        [SerializeField] private Audio.View.AudioSourceVoice _sfxVoicePrefab;
        [SerializeField] private Audio.Configuration.AudioMixerSettings _audioMixerSettings;
        [SerializeField] private ProjectileFlightConfig _projectileFlightConfig;
        [SerializeField] private EffectsClearingSettings _effectsClearingSettings;
        [SerializeField] private GraphicsQualitySettings _graphicsQualitySettings;
        [SerializeField] private LocalizationSettings _localizationSettings;
        [SerializeField] private LeaderboardSettings _leaderboardSettings;
        [SerializeField] private Haptics.HapticsSettings _hapticsSettings;
        [SerializeField] private RunConfig _runConfig;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance<IGameDisplayConfiguration>(_displayConfiguration);

            // The text's language, before anything writes text: the launch screen and the game both do. An unassigned
            // asset leaves every table empty, so labels show their keys and the log says why.
            builder.RegisterLocalization(_localizationSettings != null
                ? _localizationSettings
                : ScriptableObject.CreateInstance<LocalizationSettings>());

            // The graphics quality, first: the camera pipeline below sizes its buffers by it from the first frame.
            // An unassigned asset falls back to the defaults the settings class carries.
            builder.RegisterInstance<IGraphicsQualitySettings, IGraphicsQualityWatchSettings>(
                _graphicsQualitySettings != null
                    ? _graphicsQualitySettings
                    : ScriptableObject.CreateInstance<GraphicsQualitySettings>());
            builder.RegisterInstance<IGraphicsQualityStore>(new PlayerPrefsGraphicsQualityStore());
            builder.RegisterInstance(DeviceProfile.Current());
            builder.Register<GraphicsQualityModel>(Lifetime.Singleton).As<IGraphicsQuality, IGraphicsQualitySelection>();
            builder.RegisterEntryPoint<GraphicsQualityController>();

            // The ambient (direction/colour/intensity) globals every camera and the backdrop read. A single
            // owner here replaces the two independent instances the Launch and Game roots each built — those
            // both wrote the same globals every frame (last-writer-wins), masked only because one scene's
            // camera was always disabled.
            builder.RegisterInstance<ISceneLightSettings>(_sceneLightFieldSettings);
            builder.RegisterInstance<ITimeOfDaySettings>(_sceneLightFieldSettings);

            // Registered AsImplementedInterfaces + AsSelf (not a bare entry point) so child-scope consumers
            // resolve it as ISceneLightRuntime and as the concrete type from this parent — matching how the
            // Game scope registered it. TimeOfDayCycle (Game) drives THIS single instance via SetDirection,
            // and the camera's tint/GI read it, so the camera follows the level sweep. It runs as an
            // IStartable via the dispatcher the TimeOfDayClock entry point sets up below.
            builder.Register<TimeOfDayService>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.RegisterEntryPoint<TimeOfDayClock>().AsSelf();

            // The single shared camera pipeline lives on the Main Camera nested in this prefab, so these
            // resolve here (found in the prefab hierarchy) and persist because this scope does. Scene scopes
            // resolve them from this parent instead of each owning a camera.
            builder.RegisterComponentInHierarchy<OrthogonalSizeCameraController>();
            builder.RegisterComponentInHierarchy<SceneCapture>();
            builder.RegisterComponentInHierarchy<BounceLight2D>();
            builder.RegisterEntryPoint<SceneCaptureDriver>();
            builder.RegisterComponentInHierarchy<CameraBackgroundTint>();
            builder.RegisterComponentInHierarchy<CinematicCameraView>();
            builder.RegisterComponentInHierarchy<CameraShakeView>();

            // The effects clearing (PLAN-EffectsLayerClearing): the mask on the main camera and an effects map on
            // each camera, injected below (nothing resolves them). The run-scoped controller that feeds the mask
            // from the balls in flight lives in the Game scope.
            builder.RegisterInstance<IEffectsClearingSettings>(_effectsClearingSettings);
            builder.RegisterComponentInHierarchy<EffectsClearingMaskView>();
            builder.RegisterBuildCallback(InjectEffectsMaps);

            // The interactive backdrop fields — camera-independent, global-shader-driven. Hoisted here (out of
            // the Game scope) so the launcher's live/pokeable clouds are a first-class app-root guarantee
            // rather than a side effect of the Game scene being preloaded. Gameplay consumers of these
            // (balloons, projectile, items) resolve them from this parent. ScenarioContentRoot moves too since
            // BackgroundFieldService reads its transform; ImpactEventBus, since the field reports impacts to it
            // and the bush rustle (Game) listens — one bus, resolved from this parent.
            builder.RegisterInstance<IDisturbanceFieldSettings>(_disturbanceFieldSettings);
            builder.RegisterInstance<IBackgroundFieldSettings>(_backgroundFieldSettings);
            builder.Register<ImpactEventBus>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<ScenarioContentRoot>(Lifetime.Singleton);
            builder.Register<DisturbanceFieldService>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<BackgroundFieldService>(Lifetime.Singleton).AsImplementedInterfaces();

            // The sky-scatter backdrop quad — behind BackgroundCloud/WallNet/SmokeField, right after the
            // camera's flat clear colour. App scope for the same reason as the fields above: visible from
            // the Launch begin-screen's first frame. Guarded (unlike its siblings above) because this
            // slot is new and, until someone assigns the asset on this prefab, RegisterInstance with a
            // null SO would NRE the whole app root at Configure time rather than degrading gracefully —
            // SkyScatterService itself already logs and no-ops on a missing material.
            if (_skyScatterSettings != null)
            {
                builder.RegisterInstance<ISkyScatterSettings>(_skyScatterSettings);
                builder.Register<SkyScatterService>(Lifetime.Singleton).AsImplementedInterfaces();
            }

            // App scope, not Game: a global shader uniform has no scene lifetime, and a material
            // opted into the unscaled clock would freeze at 0 anywhere this did not tick.
            builder.Register<ShaderTimeService>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.RegisterEntryPoint<LaunchDisturbanceStamp>();

            // Object pooling — app-wide so both Launch and Game consumers resolve from the same pool root.
            builder.Register<PoolManager>(Lifetime.Singleton);

            // Where progress is saved. Here, not in the Game scope: a store has one ISaves for as long as the app runs,
            // which knows what it last saw there.
            builder.RegisterProgressSaves();

            // The interrupted run's save, and the launch screen's Continue handed to the game. Here, not in the
            // Game scope, because the launch screen reads the save and makes the request.
            builder.Register<Run.IRunSave, Run.PlayerPrefsRunSave>(Lifetime.Singleton);
            builder.Register<Run.IRunResumeRequest, Run.RunResumeRequest>(Lifetime.Singleton);

            // The run's rules and its ads: the game-over screen and the launch screen's Continue both ask for one, and
            // here the first is loading from launch.
            builder.RegisterInstance<IRunConfig>(_runConfig);
            builder.RegisterInstance<IUpgradeSettings>(_runConfig.Upgrades);
            builder.RegisterInstance<IAssistSettings>(_runConfig.Assist);
            builder.RegisterAds(_runConfig, GameScopeRegistration.PlaysItself());

            // The leaderboard: the game sends to it, and the launch screen's scoreboard reads it.
            builder.RegisterLeaderboard(_leaderboardSettings, GameScopeRegistration.PlaysItself());

            // The player's volumes: set on the launch screen, laid on the mixer by the audio core below, which
            // registers without them when audio is off.
            builder.RegisterInstance<Audio.IAudioVolumeStore>(new Audio.PlayerPrefsAudioVolumeStore());
            builder.Register<Audio.AudioVolumes>(Lifetime.Singleton).As<Audio.IAudioVolumes>();

            // The vibration strength, set beside the volumes; the audio core's sound player plays the pulses.
            builder.RegisterHaptics(_hapticsSettings);

            // Session identity for telemetry (R22 of @ref plan_gameplay_telemetry). Here, not in the Game
            // scope: a restart rebuilds that scope, and a per-scene session id would shatter one play
            // session into several in the warehouse. The id is a per-launch Guid, never persisted.
            builder.Register<Telemetry.SessionTelemetryContext>(Lifetime.Singleton);

            // IProjectileFlightConfig is needed by SfxService for stereo pan boundaries. Registered here
            // so audio can resolve it; the game scope also uses it (resolved from this parent).
            builder.RegisterInstance<IProjectileFlightConfig>(_projectileFlightConfig);

            // Core audio (SfxService, voice pool, bank config) — app-wide so any scene can play sounds.
            builder.RegisterAudioCore(_soundBank, _sfxVoicePrefab, _audioMixerSettings);
        }

        private void InjectEffectsMaps(IObjectResolver resolver)
        {
            foreach (var compositor in GetComponentsInChildren<EffectsMapCompositor>(true))
            {
                resolver.Inject(compositor);
            }
        }
    }
}
