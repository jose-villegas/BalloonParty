#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
using BalloonParty.Cheats;
using BalloonParty.Cheats.Autoplay;
#endif

using System;
using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using BalloonParty.Audio.Routing;
using BalloonParty.Audio.View;
using BalloonParty.Balloon.Controller;
using BalloonParty.Balloon.Formation;
using BalloonParty.Balloon.Reward;
using BalloonParty.Balloon.Spawner;
using BalloonParty.Balloon.View;
using BalloonParty.Configuration;
using BalloonParty.Display;
using BalloonParty.Game.Assist;
using BalloonParty.Game.CardReveal;
using BalloonParty.Game.Cinematics;
using BalloonParty.Game.Danger;
using BalloonParty.Game.Flight;
using BalloonParty.Game.HeadsUp;
using BalloonParty.Game.HeadsUp.Routing;
using BalloonParty.Game.Health;
using BalloonParty.Game.Leaderboard;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Game.Score;
using BalloonParty.Game.Score.Behaviours;
using BalloonParty.Game.Telemetry;
using BalloonParty.Game.Upgrades;
using BalloonParty.Haptics;
using BalloonParty.Item;
using BalloonParty.Item.Bomb;
using BalloonParty.Item.Laser;
using BalloonParty.Item.Lightning;
using BalloonParty.Item.Paint;
using BalloonParty.Item.Preview;
using BalloonParty.Balloon;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Item.Shield;
using BalloonParty.Item.Snipe;
using BalloonParty.Nudge;
using BalloonParty.Prediction;
using BalloonParty.Projectile;
using BalloonParty.Projectile.Buffs;
using BalloonParty.Projectile.Controller;
using BalloonParty.Scenario;
using BalloonParty.Scenario.View;
using BalloonParty.Shared;
using BalloonParty.Shared.Cadence;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Shared.Disturbance;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Pause;
using BalloonParty.Shared.Pool;
using BalloonParty.Shared.Rendering;
using BalloonParty.Shared.Messages;
using BalloonParty.Shared.Quality;
using BalloonParty.Shared.Thermal;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Actor.Archetype;
using BalloonParty.Slots.Spawner;
using BalloonParty.UI.CardReveal;
using BalloonParty.UI.GameOver;
using BalloonParty.UI.HeadsUp;
using BalloonParty.UI.Tooltip;
using BalloonParty.Slots.Grid;
using BalloonParty.Thrower;
using BalloonParty.UI;
using MessagePipe;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Game
{
    /// <summary>
    ///     Per-section registration for <see cref="GameLifetimeScope"/> — call in the sequence declared here; VContainer starts entry points in registration order.
    /// </summary>
    internal static class GameScopeRegistration
    {
        // Audio coalescing tuning — device-audition feel values (Pixel 9). Consts for now because
        // the Step-1 SoundBankConfiguration is frozen; migrate onto the SO in Phase 2.
        private const float CoalesceWindowSeconds = 0.06f;
        private const int MaxBurstPerWindow = 4;

        // Hoisted to a field so the registration below binds one delegate instance rather than an
        // implicitly cached lambda whose overload resolution depends on WithParameter's Func<TParam>
        // overload picking float instead of Func<float>.
        private static readonly Func<float> UnscaledClock = () => Time.unscaledTime;

        internal static void RegisterMessages(this IContainerBuilder builder, MessagePipeOptions options)
        {
            builder.RegisterMessageBroker<BalanceBalloonsMessage>(options);
            builder.RegisterMessageBroker<SpawnBalloonLineMessage>(options);
            builder.RegisterMessageBroker<ProjectileDestroyedMessage>(options);
            builder.RegisterMessageBroker<ActorHitMessage>(options);
            builder.RegisterMessageBroker<BalloonDeflectedMessage>(options);
            builder.RegisterMessageBroker<NudgeMessage>(options);
            builder.RegisterMessageBroker<ScorePointsGroupMessage>(options);
            builder.RegisterMessageBroker<StreakChangedMessage>(options);
            builder.RegisterMessageBroker<StreakGrewMessage>(options);
            builder.RegisterMessageBroker<ProjectileBuffGainedMessage>(options);
            builder.RegisterMessageBroker<ScoreLevelUpMessage>(options);
            builder.RegisterMessageBroker<GameOverMessage>(options);
            builder.RegisterMessageBroker<OverflowHeartRequestedMessage>(options);
            builder.RegisterMessageBroker<WaveDamageMessage>(options);
            builder.RegisterMessageBroker<StrikethroughArrivedMessage>(options);
            builder.RegisterMessageBroker<EndRunRequestedMessage>(options);
            builder.RegisterMessageBroker<RunResetMessage>(options);
            builder.RegisterMessageBroker<RunRestartCompletedMessage>(options);
            builder.RegisterMessageBroker<BoardClearMessage>(options);
            builder.RegisterMessageBroker<BoardDepletedMessage>(options);
            builder.RegisterMessageBroker<ForceDestroyProjectileMessage>(options);
            builder.RegisterMessageBroker<ProjectileLoadedMessage>(options);
            builder.RegisterMessageBroker<ThrowerReadyMessage>(options);
            builder.RegisterMessageBroker<ProjectileFiredMessage>(options);
            builder.RegisterMessageBroker<ProjectileCruiseStartedMessage>(options);
            builder.RegisterMessageBroker<ProjectileCruiseEndedMessage>(options);
            builder.RegisterMessageBroker<ProjectileDoomedStartedMessage>(options);
            builder.RegisterMessageBroker<ProjectileDoomedEndedMessage>(options);
            builder.RegisterMessageBroker<SpeckSpawnRequestMessage>(options);
            builder.RegisterMessageBroker<ItemCheckMessage>(options);
            builder.RegisterMessageBroker<ItemActivatedMessage>(options);
            builder.RegisterMessageBroker<TransformCapturedMessage>(options);
            builder.RegisterMessageBroker<ShieldGainedMessage>(options);
            builder.RegisterMessageBroker<ShieldLostMessage>(options);
            builder.RegisterMessageBroker<WallHitMessage>(options);
            builder.RegisterMessageBroker<DeflectChainMessage>(options);
            builder.RegisterMessageBroker<MushroomBouncedMessage>(options);
            builder.RegisterMessageBroker<MushroomCutMessage>(options);
            builder.RegisterMessageBroker<MushroomRegrownMessage>(options);
            builder.RegisterMessageBroker<MushroomSwayedMessage>(options);
            builder.RegisterMessageBroker<MushroomLanceMessage>(options);
            builder.RegisterMessageBroker<SpeedTapMintedMessage>(options);
            builder.RegisterMessageBroker<PierceDischargedMessage>(options);
            builder.RegisterMessageBroker<PierceWallReachedMessage>(options);
            builder.RegisterMessageBroker<ScoreTrailArrivedMessage>(options);
            builder.RegisterMessageBroker<LevelUpAbortedMessage>(options);
            builder.RegisterMessageBroker<LevelUpAbandonedMessage>(options);
            builder.RegisterMessageBroker<LevelUpDismissedMessage>(options);
            builder.RegisterMessageBroker<TooltipMessage>(options);
            builder.RegisterMessageBroker<BonusCardDealtMessage>(options);
            builder.RegisterMessageBroker<DiscoWaveAdvancedMessage>(options);
            builder.RegisterMessageBroker<DiscoWaveReachedMessage>(options);
            builder.RegisterMessageBroker<NukeArmedMessage>(options);
            builder.RegisterMessageBroker<NukeCountdownMessage>(options);
            builder.RegisterMessageBroker<NukeDetonatedMessage>(options);
            builder.RegisterMessageBroker<NukeBreatherMessage>(options);
            builder.RegisterMessageBroker<ClearShotsInFlightMessage>(options);
            builder.RegisterMessageBroker<BubbleMergedMessage>(options);
            builder.RegisterMessageBroker<BubbleRipenedMessage>(options);
            builder.RegisterMessageBroker<RipeBubbleBurstMessage>(options);
            builder.RegisterMessageBroker<RipeFuseBeatMessage>(options);
            builder.RegisterMessageBroker<UpgradeCardHeldMessage>(options);
            builder.RegisterMessageBroker<GameOverDismissedMessage>(options);
            builder.RegisterMessageBroker<GameOverQuitMessage>(options);
            builder.RegisterMessageBroker<LevelTransitionCompletedMessage>(options);
            builder.RegisterMessageBroker<LevelAscendStartedMessage>(options);
            builder.RegisterMessageBroker<LevelDescendStartedMessage>(options);
            builder.RegisterMessageBroker<RestartRiseStartedMessage>(options);
            builder.RegisterMessageBroker<LevelUpFillTrailsMessage>(options);
            builder.RegisterMessageBroker<ProgressBarCompletedMessage>(options);
            builder.RegisterMessageBroker<PausedMessage>(options);
            builder.RegisterMessageBroker<ResumedMessage>(options);
        }

        internal static void RegisterCoreServices(this IContainerBuilder builder)
        {
            builder.Register<BalancePathHolder>(Lifetime.Singleton).AsSelf().As<IRunResettable>();
            builder.Register<SlotGrid>(Lifetime.Singleton);
            // Deflectors come from the grid, not from the balloon registry: statics deflect too, and
            // the grid is the one place that holds every actor regardless of family.
            builder.Register<SlotGridDeflectorField>(Lifetime.Singleton).As<IDeflectorField>();
            // Same reasoning, for pierce-arming item hosts (the aim telegraph's own use — see
            // PredictionTraceCalculator).
            builder.Register<SlotGridPierceItemField>(Lifetime.Singleton).As<IPierceItemField>();
            // The shield preference is attached rather than injected: ten call sites build a
            // MoveWeightEvaluator, including the shot simulator's board mirror, and only the live
            // board has a thrower to measure reachability from.
            builder.Register(resolver =>
            {
                var query = new GridBalanceQuery(resolver.Resolve<SlotGrid>());
                var runConfig = resolver.Resolve<IRunConfig>();
                if (runConfig.PlanShieldChains)
                {
                    query.Evaluator.ShieldPreference = new ShieldSlotPreference(
                        resolver.Resolve<ShieldReachabilityField>(), runConfig.ShieldChain);
                }

                return query;
            }, Lifetime.Singleton);

            builder.Register<ShieldReachabilityField>(Lifetime.Singleton);
            builder.Register(resolver => new BalloonContactRadii(
                    resolver.Resolve<IBalloonsConfiguration>(),
                    resolver.Resolve<ISlotGridConfig>().SlotSeparation.x),
                Lifetime.Singleton);
            // Recording is editor-only ([Conditional]); at runtime this is an inert empty instance.
            builder.Register<BalanceDebugRecorder>(Lifetime.Singleton);
            builder.Register<TrailEndpointRegistry>(Lifetime.Singleton);
            builder.Register<PauseService>(Lifetime.Singleton).AsSelf().As<IRunResettable>();
            builder.RegisterEntryPoint<TimeScaleService>().AsSelf().As<ITimeScaleClaims>().As<IRunResettable>();
            builder.RegisterEntryPoint<UnscaledClockTweens>();
            builder.RegisterEntryPoint<ProjectileDoomedTimeScaleController>();
            builder.Register<ProjectileRegistry>(Lifetime.Singleton)
                .As<IProjectileRegistry>().As<IProjectileRegistryWriter>();
            // Game scope, not the thrower's: ItemAssigner plans shield chains from it and cannot
            // reach into a child scope for ThrowerView.
            builder.Register<ThrowerOriginProvider>(Lifetime.Singleton).AsSelf().As<IShotOrigin>();

            // The meadow's mushrooms as the ball meets them, read off the grid, with the caps a lance has cut,
            // and the one rule for how a ball leaves a whole one. The rule itself falls back to the mirror
            // reflection when the settings turn the kick off.
            builder.Register<MushroomBoard>(Lifetime.Singleton).As<IBumperField, IMushroomRegrowth>();

            // What a bomb and a nuke do to the mushrooms' caps: told by the bomb's handler and the nuke's blast.
            builder.Register<IMushroomBlast, MushroomBlast>(Lifetime.Singleton);
            builder.Register<IBumperBounceRule, ForgivingKickRule>(Lifetime.Singleton);
            builder.Register<PredictionTraceProvider>(Lifetime.Singleton);
            builder.Register<ProjectileFacingSource>(Lifetime.Singleton).As<IProjectileFacingSource>();
            builder.Register<NudgeOverrideResolver>(Lifetime.Singleton);
            builder.Register<ColorStreakTracker>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<ShotPaintLedger>(Lifetime.Singleton);
            builder.Register<ProjectileHitResolver>(Lifetime.Singleton);
            builder.Register<ProjectileTapResolver>(Lifetime.Singleton);
            builder.RegisterEntryPoint<DeflectChainController>();
            builder.Register<ProjectileMotionResolver>(Lifetime.Singleton);
            builder.Register<INavigation, NavigationService>(Lifetime.Singleton);
            builder.Register<ICinematicState, CinematicStateService>(Lifetime.Singleton);
            builder.Register<RunMeta>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<RetryTracker>(Lifetime.Singleton)
                .As<IRetryState>().As<IRetryStaging>().As<IRunResumeStaging>().As<IRunResettable>();
            builder.Register<RunSeed>(Lifetime.Singleton).As<IRunSeed>().As<IRunResettable>();
            builder.Register<IFailureOffers, FailureOffers>(Lifetime.Singleton);
            builder.RegisterEntryPoint<RunUpgrades>()
                .As<IWeaponStats>().As<IShieldsPerBall>().As<IUpgradeDraft>().As<IBonusCardSource>()
                .As<IFreeCardGrant>().As<IHeldCards>().As<IRunResettable>();
            builder.RegisterEntryPoint<CardRevealController>().As<ICardReveals>().As<IRunResettable>();
            builder.RegisterEntryPoint<CardRevealBoardHold>().As<IRunResettable>();

#if UNITY_ANDROID && !UNITY_EDITOR
            builder.Register<IThermalSource, AndroidThermalSource>(Lifetime.Singleton);
#else
            builder.Register<IThermalSource, StubThermalSource>(Lifetime.Singleton);
#endif
            builder.RegisterEntryPoint<ThermalFrameRateGovernor>().AsSelf();
            builder.RegisterEntryPoint<GraphicsQualityWatcher>();

            builder.RegisterComponentInHierarchy<SlotGridView>();
#if UNITY_EDITOR
            // Scene-view debug overlay only; hierarchy registration throws if the component is absent,
            // so the guard keeps device builds independent of the debug object.
            builder.RegisterComponentInHierarchy<BalanceGizmos>();
            builder.RegisterComponentInHierarchy<BigScoreFormationGizmos>();
#endif
        }

        internal static bool PlaysItself()
        {
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            return !string.IsNullOrWhiteSpace(AutoplayLaunchArgument.Read());
#else
            return false;
#endif
        }

        // The composite is always registered (R28b) so a later consumer (GameplayMetricsService, W3)
        // can depend on ITelemetrySink unconditionally — only which leaf sinks it wraps is gated. An
        // empty array is the inert "no export configured" state; there is deliberately no
        // NullTelemetrySink. Same #if shape as RegisterCheats below, but the method itself is never
        // compiled out, only the JsonLinesTelemetrySink branch inside it.
        internal static void RegisterTelemetrySinks(this IContainerBuilder builder)
        {
#if UNITY_ENABLE_CHECKS
            builder.RegisterEntryPoint<JsonLinesTelemetrySink>().AsSelf();
            builder.Register<ITelemetrySink>(resolver =>
                new CompositeTelemetrySink(new ITelemetrySink[] { resolver.Resolve<JsonLinesTelemetrySink>() }),
                Lifetime.Singleton);
#else
            builder.Register<ITelemetrySink>(_ => new CompositeTelemetrySink(Array.Empty<ITelemetrySink>()), Lifetime.Singleton);
#endif
        }

        // Do not reorder or split — entry points start in registration order and the game depends on it.
        internal static void RegisterGameplaySystems(this IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<BalloonBalancer>().AsSelf().As<IRunResettable>().As<IBoardBeat>();
            builder.RegisterEntryPoint<NudgeService>();
            builder.Register<RipeRoom>(Lifetime.Singleton).AsSelf().As<IRunResettable>();
            builder.RegisterEntryPoint<BubbleMergeService>();
            builder.Register<RipeBubbleBurst>(Lifetime.Singleton);
            builder.RegisterEntryPoint<RipeBubbleService>().As<IRunResettable>();
            builder.RegisterComponentOnNewGameObject<BubbleMergeView>(Lifetime.Singleton, "BubbleMerge");
            // Nothing depends on these views: they only listen, so build them with the scope.
            builder.RegisterBuildCallback(resolver => resolver.Resolve<BubbleMergeView>());
            builder.RegisterComponentOnNewGameObject<RipeBubbleBurstView>(Lifetime.Singleton, "RipeBubbleBurst");
            builder.RegisterBuildCallback(resolver => resolver.Resolve<RipeBubbleBurstView>());
            builder.RegisterEntryPoint<UnbreakableFormationService>().AsSelf().As<IRunResettable>()
                .As<IToughSnakeBody>().As<ICoveredHosts>();
            builder.RegisterEntryPoint<NukeOdds>().As<INukeOdds>().As<IRunResettable>();
            builder.RegisterEntryPoint<RewardBalloonService>().As<IRewardBalloonRequests>().As<IPlatedRewardsOnBoard>()
                .As<IRunResettable>();
            builder.RegisterEntryPoint<RewardBalloonPayout>();
            builder.RegisterEntryPoint<RewardPopSlowMotion>().AsSelf().As<IRunResettable>();
            builder.RegisterEntryPoint<GoldenSpiral>().As<IRunResettable>();
            builder.RegisterComponentOnNewGameObject<GoldenSpiralView>(Lifetime.Singleton, "GoldenSpiral").As<IGoldenSpiralView>();
            builder.RegisterEntryPoint<HeartPulse>().As<IRunResettable>();
            builder.RegisterEntryPoint<DiscoWave>().As<IRunResettable>();
            builder.RegisterEntryPoint<LuckyWrapWave>().As<IRunResettable>();
            builder.RegisterComponentOnNewGameObject<LuckyWrapView>(Lifetime.Singleton, "LuckyWrap").As<ILuckyWrapView>();
            builder.RegisterComponentOnNewGameObject<WrapOrbitView>(Lifetime.Singleton, "WrapOrbits");
            builder.RegisterBuildCallback(resolver => resolver.Resolve<WrapOrbitView>());
            builder.RegisterEntryPoint<RainbowLines>().As<IRainbowLines>().As<IRunResettable>().AsSelf();
            builder.RegisterComponentOnNewGameObject<DiscoWaveView>(Lifetime.Singleton, "DiscoWave").As<IDiscoWaveView>();
            builder.RegisterEntryPoint<NukeBlast>().As<INukeDetonator>().As<IRunResettable>();
            builder.RegisterEntryPoint<NukeFuse>().As<IRunResettable>();
            builder.RegisterComponentOnNewGameObject<NukeBlastView>(Lifetime.Singleton, "NukeBlast").As<INukeBlastView>();
            builder.RegisterComponentOnNewGameObject<NukeCloudView>(Lifetime.Singleton, "NukeCloud").As<INukeCloudView>();
            builder.RegisterBuildCallback(WatchNukeCloud);

            // The blue ring round unbreakables in formation: their looks join the sources as they bind, and the
            // view, which nothing depends on, is built with the scope.
            builder.Register<FormationGlowSources>(Lifetime.Singleton);
            builder.RegisterComponentOnNewGameObject<FormationGlowView>(Lifetime.Singleton, "FormationGlow");
            builder.RegisterBuildCallback(resolver => resolver.Resolve<FormationGlowView>());
            builder.RegisterEntryPoint<GridActorHitController>();
            builder.Register<NavigationReadyGate>(Lifetime.Singleton).WithParameter(NavigationState.Game);
            builder.RegisterEntryPoint<GridSpawnerCoordinator>().AsSelf().As<IRunResettable>();
            // What the static spawner picks a meadow level's mushroom slots with: walls from the baked catalogue.
            builder.Register<IMushroomPlacementSource, MushroomPlacementSource>(Lifetime.Singleton);
            builder.Register<WallSlotSelectionStrategy>(Lifetime.Singleton);
            builder.RegisterEntryPoint<StaticActorSpawner>().AsSelf().As<IGridSpawner>();
            builder.RegisterEntryPoint<PuffClusterRegistry>().AsSelf();
            builder.RegisterEntryPoint<PuffCloudViewController>().As<ITransitionOutgoingContent>();
            builder.RegisterEntryPoint<BushClusterRegistry>().AsSelf();
            builder.RegisterEntryPoint<BushViewController>().AsSelf().As<ITransitionOutgoingContent>();
            builder.RegisterEntryPoint<SceneLightFieldDriver>();
            builder.RegisterEntryPoint<BalloonSwayTicker>().AsSelf();
            builder.RegisterEntryPoint<BalloonMotionTicker>().AsSelf();
            builder.RegisterEntryPoint<RejectedBalloonEffect>().AsSelf().As<IRunResettable>();
            builder.RegisterEntryPoint<BalloonControllerRegistry>().AsSelf().As<IBalloonPopper>();
            builder.Register<BalloonPopPresenter>(Lifetime.Singleton);
            builder.Register<BalloonControllerContext>(Lifetime.Singleton);
            builder.Register<BalloonPlacementResolver>(Lifetime.Singleton);
            builder.Register<BalloonFactory>(Lifetime.Singleton);
            builder.Register<CalledUnbreakables>(Lifetime.Singleton).As<IUnbreakableCaller>();
            // Ahead of everything that reads it: HitPipeline writes it, audio and the hold controller
            // read it. Its own counters reset on ProjectileLoadedMessage, so start order only has to
            // beat the first shot, but keeping it early makes the dependency direction obvious.
            builder.RegisterEntryPoint<FlightStatsService>()
                .As<IFlightScope>().As<IFlightStatsSource>().As<IFlightStatsWriter>();
            // Registered before BalloonSpawner, which reads IActiveLevelParameters during prewarm sizing.
            builder.RegisterEntryPoint<LevelDifficultyResolver>().AsSelf().As<IActiveLevelParameters>().As<ILevelThresholds>().As<IRunResettable>();
            builder.RegisterEntryPoint<BalloonSpawner>().As<IGridSpawner>().AsSelf().As<IRunResettable>();
            builder.Register<BoardFill>(Lifetime.Singleton).As<IBoardFill>();
            builder.RegisterEntryPoint<SpawnClock>().As<ISpawnClock>().As<IRunResettable>().As<IBreatherGrant>();
            builder.RegisterEntryPoint<ScoreController>().AsSelf().As<IRunScore>().As<IRunResettable>();
            builder.RegisterEntryPoint<LevelController>().AsSelf().As<ILevelProgress>().As<IRunResettable>();
            builder.RegisterEntryPoint<BonusLevelCue>().As<IBonusLevelCue>().As<IRunResettable>();
            builder.RegisterEntryPoint<TimeOfDayCycle>().As<IRunResettable>();
            builder.Register<ActiveScenario>(Lifetime.Singleton).AsSelf().As<IActiveScenario>();
            builder.Register<BackdropMix>(Lifetime.Singleton);
            builder.RegisterEntryPoint<ScenarioController>();
            builder.Register<HitPipeline>(Lifetime.Singleton).As<IHitDispatcher>();
            builder.RegisterEntryPoint<RunController>().AsSelf();
            // IRunSave and IRunResumeRequest come from AppLifetimeScope, so the launch screen shares them.
            builder.Register<IRunClockStore, PlayerPrefsRunClockStore>(Lifetime.Singleton);
            builder.RegisterEntryPoint<RunClock>().As<IRunClock>().As<IRunResettable>();
            builder.RegisterEntryPoint<RunSaveRecorder>().As<IRunResettable>();
            // A run that plays itself ranks nothing: the leaderboard is for players.
            if (!PlaysItself())
            {
                builder.RegisterEntryPoint<LevelReachedSubmitter>();
            }

            builder.RegisterEntryPoint<RunResumeController>().As<ILevelRestart>();
            builder.Register<BoardClearController>(Lifetime.Singleton).As<IRunResettable>();
            builder.RegisterEntryPoint<PlayerHealthController>().AsSelf().As<IRunResettable>().As<IPlayerHealth>()
                .As<IPlayerHealing>();
            builder.Register<ILossForecast, LossForecast>(Lifetime.Singleton);
            builder.RegisterEntryPoint<SpaceDanger>().AsSelf().As<IDangerLevel>();
            builder.Register<PlayerNeed>(Lifetime.Singleton).As<IPlayerNeed>();
            builder.RegisterEntryPoint<ArmourNeed>().As<IArmourNeed>().As<IRunResettable>();
            builder.RegisterEntryPoint<CoveredBombNeed>().As<ICoveredBombNeed>().As<IRunResettable>();
            builder.Register<ThreatEase>(Lifetime.Singleton);
            builder.Register<HeartTrailTracker>(Lifetime.Singleton).AsSelf().As<IRunResettable>();
            builder.Register<DefaultScoreTrailBehaviour>(Lifetime.Singleton).AsSelf();
            builder.RegisterEntryPoint<ShapeFormationTicker>().AsSelf().As<IScoreShapeCover>();
            builder.Register<BigScoreTrailBehaviour>(Lifetime.Singleton).AsSelf();
            builder.Register(BuildScoreTrailResolver, Lifetime.Singleton);
            builder.RegisterEntryPoint<ScoreTrailService>().AsSelf().As<IRunResettable>().As<ITransitionOutgoingContent>();
            builder.RegisterEntryPoint<BigItemPacer>().AsSelf().As<IRunResettable>();
            builder.RegisterEntryPoint<ItemAssigner>().As<IRunResettable>();
            builder.RegisterEntryPoint<ItemActivator>();
            builder.RegisterEntryPoint<ProjectileBuffService>().As<IProjectileBuffs>();
            builder.RegisterEntryPoint<ActiveProjectilePierce>().As<IActiveProjectilePierce>();
            builder.RegisterEntryPoint<PierceDischargeEffects>();

            // Last on purpose: it subscribes to everything above it and must never sit in front of a
            // gameplay system in the entry-point start order. Clocks sample Time.unscaledTime (not
            // realtimeSinceStartup — nothing here observes app backgrounding, so a pocket-suspend would
            // inflate that by the full background time), injected the same way SfxThrottleGate takes its.
            builder.RegisterEntryPoint<GameplayMetricsService>()
                .AsSelf()
                .As<IRunResettable>()
                .As<ILevelMetricsView>()
                .WithParameter(typeof(Func<float>), UnscaledClock);
        }

        internal static void RegisterItems(this IContainerBuilder builder)
        {
            builder.Register<ItemEffectPlayer>(Lifetime.Singleton);
            builder.Register<BalloonOverlapQuery>(Lifetime.Singleton);

            builder.Register<ShieldItemHandler>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<BombItemHandler>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<LaserItemHandler>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<LightningItemHandler>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<PaintItemHandler>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<SnipeItemHandler>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<SnipeLanceLines>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.RegisterEntryPoint<NukeAftermath>().As<INukeAftermath>().As<IRunResettable>();
            builder.Register<SnipeChanceRoll>(Lifetime.Singleton).As<ISnipeChanceRoll>().As<ISnipeGuarantee>()
                .As<IRunResettable>();
            builder.RegisterEntryPoint<GoldenSnipeGift>().As<IRunResettable>();
            builder.RegisterEntryPoint<BonusSnipeGift>().As<IRunResettable>();
            builder.RegisterEntryPoint<SharpshooterSnipeGift>().As<IRunResettable>();
            builder.RegisterEntryPoint<SnipeDischargeBloom>();

            // Pays the meadow's mushroom chain with the Snipe lance, through SnipeItemHandler's ISnipeArmer.
            builder.RegisterEntryPoint<MushroomChainController>();

            // Grows the caps a lance cut back on the board's beat.
            builder.RegisterEntryPoint<MushroomRegrowController>();
            builder.RegisterEntryPoint<ItemSightTracker>().AsSelf();

            RegisterItemRangePreviews(builder);
        }

        // The aim-time range telegraph (@ref plan_item_range_preview). One IItemRangePreview per item type,
        // resolved by Type exactly as ItemActivator resolves IBalloonItem — a new item's preview joins by
        // registering here, with no dispatch table to edit. Item types with no preview registered yet simply
        // show nothing.
        private static void RegisterItemRangePreviews(IContainerBuilder builder)
        {
            builder.Register<ShieldRangePreview>(Lifetime.Singleton).As<IItemRangePreview>();
            builder.Register<BombRangePreview>(Lifetime.Singleton).As<IItemRangePreview>();
            builder.Register<SnipeRangePreview>(Lifetime.Singleton).As<IItemRangePreview>();
            builder.Register<LaserRangePreview>(Lifetime.Singleton).As<IItemRangePreview>();
            builder.Register<PaintRangePreview>(Lifetime.Singleton).As<IItemRangePreview>();
            builder.Register<LightningRangePreview>(Lifetime.Singleton).As<IItemRangePreview>();

            builder.Register<ItemPreviewViewport>(Lifetime.Singleton).AsSelf();
            builder.RegisterEntryPoint<ItemPreviewTicker>().AsSelf();
            builder.RegisterEntryPoint<ItemRangePreviewController>();
            builder.RegisterEntryPoint<ItemPreviewPoolBootstrap>();
        }

        // The nuke cloud isn't pooled: it shows and hides by its renderer, so that's what the effects map watches.
        private static void WatchNukeCloud(IObjectResolver resolver)
        {
            if (resolver.Resolve<INukeCloudView>() is Component cloud)
            {
                LayerPresence.Watch(cloud.GetComponent<Renderer>());
            }
        }

        internal static void RegisterPresentation(this IContainerBuilder builder)
        {
            // The camera pipeline now lives on the single persistent camera owned by AppLifetimeScope; this
            // scope resolves those from the parent. Only the run-scoped shake CONTROLLER lives here — it
            // drives the App-owned CameraShakeView and holds the gameplay subscriptions that reset per run.
            builder.RegisterEntryPoint<CameraShakeController>();
            builder.RegisterEntryPoint<EffectsClearingController>();
            builder.RegisterComponentInHierarchy<SpeckField>();
            builder.RegisterComponentInHierarchy<WallNetView>();
            builder.RegisterComponentInHierarchy<SmokeFieldView>();
            builder.Register<SmokeFieldService>(Lifetime.Singleton)
                .AsImplementedInterfaces().AsSelf();
            builder.Register<CinematicCameraRig>(Lifetime.Singleton);
            builder.Register<EffectCadenceCoordinator>(Lifetime.Singleton).AsImplementedInterfaces();

            builder.Register<GameOverPresentationGate>(Lifetime.Singleton);
            builder.Register<BoardPopWave>(Lifetime.Singleton);
            builder.Register<BoardFloatAwayEffect>(Lifetime.Singleton).As<IBoardEffect>();

            builder.RegisterEntryPoint<CinematicDirector>().AsSelf();
            builder.RegisterEntryPoint<LevelUpCinematic>();
            builder.RegisterEntryPoint<HeartDrainCinematic>().As<IRunResettable>();
            builder.RegisterEntryPoint<GameOverLossCinematic>();
            builder.RegisterEntryPoint<LevelTransitionController>();
            builder.RegisterComponentInHierarchy<GameOverScreen>();
            builder.RegisterComponentInHierarchy<TooltipBanner>();
            builder.RegisterComponentInHierarchy<SettingsButtonView>().As<ISettingsButtonView>();
            builder.RegisterComponentInHierarchy<SettingsMenuView>().AsSelf().As<ISettingsMenuView>();
            builder.RegisterComponentInHierarchy<LaunchReturnView>().As<ILaunchReturn>();
            builder.RegisterEntryPoint<GameSettingsController>();
            builder.RegisterEntryPoint<GameOverQuitController>();

            builder.RegisterBuildCallback(InjectSceneViews);
            builder.RegisterBuildCallback(InjectUiSfxEmitters);
            return;

            // Found rather than registered: none is required in the scene, and RegisterComponentInHierarchy
            // throws on a missing one. The card reveal's canvas is placed in the Game scene by its editor tool.
            void InjectSceneViews(IObjectResolver resolver)
            {
                foreach (var reveal in UnityEngine.Object.FindObjectsByType<CardRevealView>())
                {
                    resolver.Inject(reveal);
                }

                foreach (var tint in UnityEngine.Object.FindObjectsByType<TimeOfDayTint>())
                {
                    resolver.Inject(tint);
                }

                foreach (var specular in UnityEngine.Object.FindObjectsByType<TimeOfDaySpecular>())
                {
                    resolver.Inject(specular);
                }

                // The settings menu is hidden at build, so the search above misses its card's light.
                var menu = resolver.Resolve<SettingsMenuView>();
                foreach (var tint in menu.GetComponentsInChildren<TimeOfDayTint>(true))
                {
                    resolver.Inject(tint);
                }

                foreach (var specular in menu.GetComponentsInChildren<TimeOfDaySpecular>(true))
                {
                    resolver.Inject(specular);
                }
            }
        }

        // The routers turn gameplay messages into requests; the service decides which show; the layer (built by
        // Tools > BalloonParty > HeadsUp > Build Heads-Up Layer) draws them. See Game/HeadsUp/README.md.
        internal static void RegisterHeadsUps(this IContainerBuilder builder)
        {
            builder.RegisterComponentInHierarchy<HeadsUpLayer>().As<IHeadsUpPresenter>();
            builder.RegisterEntryPoint<HeadsUpService>().As<IHeadsUps>();
            builder.RegisterEntryPoint<CombatHeadsUpRouter>();
            builder.RegisterEntryPoint<BounceHeadsUpRouter>();
            builder.RegisterEntryPoint<CannonHeadsUpRouter>();
            builder.RegisterEntryPoint<ProgressHeadsUpRouter>();
        }

        internal static void RegisterAudioCore(this IContainerBuilder builder, SoundBankConfiguration soundBank,
            AudioSourceVoice voicePrefab, AudioMixerSettings mixerSettings)
        {
            if (voicePrefab == null)
            {
                Log.Warn("Audio", "SfxVoice prefab unassigned — audio disabled.");
                return;
            }

            var bank = soundBank != null ? soundBank : ScriptableObject.CreateInstance<SoundBankConfiguration>();
            var mixer = mixerSettings != null ? mixerSettings : ScriptableObject.CreateInstance<AudioMixerSettings>();

            builder.RegisterInstance<ISoundBankConfiguration>(bank);
            builder.RegisterInstance(voicePrefab);
            builder.RegisterInstance<IAudioMixerSettings>(mixer);
            builder.Register<IAudioMixerRouter, AudioMixerRouter>(Lifetime.Singleton);
            builder.RegisterEntryPoint<AudioVolumeController>();

            builder.RegisterInstance(new VoiceLimiter(bank.GlobalVoiceCap));
            builder.RegisterInstance(new SfxThrottleGate(() => Time.unscaledTime, CoalesceWindowSeconds, MaxBurstPerWindow));
            builder.RegisterInstance(new VariationPicker(new System.Random(), bank.MelodicScale,
                bank.MelodicRootSemitone));

            builder.Register<SfxService>(Lifetime.Singleton)
                .As<IMelodicContext>().As<IRunResettable>().AsSelf();

            // Every sound cue goes through the haptics, which vibrate for the cues that have a pulse.
            builder.Register<ISoundPlayer>(resolver => new HapticSoundPlayer(resolver.Resolve<SfxService>(),
                resolver.Resolve<IHapticPlayer>(), resolver.Resolve<IHapticsSettings>()), Lifetime.Singleton);

            builder.RegisterEntryPoint<SfxVoicePoolBootstrap>();
        }

        /// <summary>Gives the loaded scenes' button sounds their player, the hidden menus' too. Each scene's scope calls
        /// it: the launch scene is loaded anew on every return to it.</summary>
        internal static void InjectUiSfxEmitters(IObjectResolver resolver)
        {
            foreach (var emitter in UnityEngine.Object.FindObjectsByType<UiSfxEmitter>(FindObjectsInactive.Include))
            {
                resolver.Inject(emitter);
            }
        }

        /// <summary>The device's haptics at the player's vibration strength, and the pulses the game plays.</summary>
        internal static void RegisterHaptics(this IContainerBuilder builder, HapticsSettings settings)
        {
            builder.RegisterInstance<IHapticsSettings>(settings != null
                ? settings
                : ScriptableObject.CreateInstance<HapticsSettings>());
            builder.RegisterInstance<IVibrationStore>(new PlayerPrefsVibrationStore());
            builder.Register<GameHaptics>(Lifetime.Singleton).As<IVibrationSetting, IHapticPlayer>();
        }

        internal static void RegisterAudioRouters(this IContainerBuilder builder)
        {
            builder.RegisterInstance(new ShotFocus(UnscaledClock));
            builder.RegisterEntryPoint<CombatSoundRouter>();
            builder.RegisterEntryPoint<ChainPopHaptics>();
            builder.RegisterEntryPoint<HeartLossHaptics>();
            builder.RegisterEntryPoint<ProgressionSoundRouter>();
            builder.RegisterEntryPoint<ItemSoundRouter>();
            builder.RegisterEntryPoint<DangerSoundRouter>();
            builder.RegisterEntryPoint<WindSoundRouter>();
            builder.RegisterEntryPoint<DisturbanceSoundRouter>();
            builder.RegisterEntryPoint<MusicSoundRouter>();
            builder.RegisterEntryPoint<AudioChannelController>();
            builder.RegisterEntryPoint<ItemSightSoundRouter>();
            builder.RegisterEntryPoint<DiscoSoundRouter>();
            builder.RegisterEntryPoint<NukeSoundRouter>();
            builder.RegisterEntryPoint<MushroomSoundRouter>();
            builder.RegisterEntryPoint<MushroomSporeRouter>().As<IRunResettable>();
        }

        // The dictionary is the choreography seam: the resolver maps each ScoreTrailBehaviourId to its handler.
        private static ScoreTrailBehaviourResolver BuildScoreTrailResolver(IObjectResolver container)
        {
            var handlers = new Dictionary<ScoreTrailBehaviourId, IScoreTrailBehaviour>
            {
                { ScoreTrailBehaviourId.DefaultScore, container.Resolve<DefaultScoreTrailBehaviour>() },
                { ScoreTrailBehaviourId.BigScore, container.Resolve<BigScoreTrailBehaviour>() },
            };
            return new ScoreTrailBehaviourResolver(container.Resolve<IScoreTrailBehaviourConfiguration>(), handlers);
        }

#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
        internal static void RegisterCheats(this IContainerBuilder builder)
        {
            builder.Register<SpawnBalloonLineCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<SpawnBalloonCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<TriggerLevelUpCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<RevealCardCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<NearLevelUpCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<AwardScorePopCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<BlockLevelUpCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<ToughSnakeSpringsCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<ForceGameOverCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<ForceRestartCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<FireBestShotCheat>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<StartFromLevelCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<JumpToScenarioCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<AddShieldCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<TimeOfDayCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<ScenarioGradeCheat>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.RegisterComponentOnNewGameObject<BalloonRemoverCheat>(Lifetime.Singleton, "BalloonRemoverCheat")
                .AsImplementedInterfaces()
                .AsSelf();
            builder.RegisterBuildCallback(resolver => resolver.Resolve<BalloonRemoverCheat>());

            builder.RegisterComponentOnNewGameObject<DisturbanceStampCheat>(Lifetime.Singleton, "DisturbanceStampCheat")
                .AsImplementedInterfaces()
                .AsSelf();
            builder.RegisterBuildCallback(resolver => resolver.Resolve<DisturbanceStampCheat>());

            builder.RegisterComponentOnNewGameObject<LightStampCheat>(Lifetime.Singleton, "LightStampCheat")
                .AsImplementedInterfaces()
                .AsSelf();
            builder.RegisterBuildCallback(resolver => resolver.Resolve<LightStampCheat>());

            builder.RegisterComponentOnNewGameObject<CheatConsoleView>(Lifetime.Singleton, "CheatConsole");
            builder.RegisterBuildCallback(resolver => resolver.Resolve<CheatConsoleView>());

            RegisterAutoplay(builder);
        }

        // Only for a launch that asks for it (Tools/playtest/device_bot.py, Tools/perf/device_perf.py); a normal
        // launch registers nothing. A release build with cheats plays itself too, for performance runs on the
        // code that ships; only a checked build writes the telemetry log the playtest report reads.
        private static void RegisterAutoplay(IContainerBuilder builder)
        {
            var spec = AutoplayLaunchArgument.Read();
            if (string.IsNullOrWhiteSpace(spec))
            {
                return;
            }

            if (!AutoplaySettings.TryParse(spec, out var settings))
            {
                Log.Warn("Autoplay", $"ignoring a malformed autoplay spec: '{spec}'.");
                return;
            }

            // Before any view starts, so each reads the switch from its first frame.
            CheatState.PerfOff = settings.Off;

            // The same levels and, as far as the frame timing allows, the same draws in every seeded session.
            if (settings.Seed.HasValue)
            {
                CheatState.PinnedRunSeed = settings.Seed.Value == 0 ? 1 : settings.Seed.Value;
                UnityEngine.Random.InitState(settings.Seed.Value);
            }
            builder.RegisterInstance(settings);
            builder.RegisterEntryPoint<AutoplayController>();
        }
#endif
    }
}
