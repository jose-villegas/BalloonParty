using BalloonParty.Game.Leaderboard;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.UI;
using Shared.IntroVideo;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Game
{
    [DefaultExecutionOrder(-5001)]
    public class LaunchLifetimeScope : LifetimeScope
    {
        [Tooltip("The launch screen's balloons: each one's press, and its banner's, goes through it: the big one's to " +
            "Play or Continue, the small one's to Start over, the top two's to the settings menu and the scoreboard.")]
        [SerializeField] private LaunchChoiceView _choiceView;

        [Tooltip("The settings menu the top balloon opens.")]
        [SerializeField] private SettingsMenuView _settingsView;

        [Tooltip("The scoreboard the Scoreboard balloon opens.")]
        [SerializeField] private ScoreboardView _scoreboardView;

        [Tooltip("The studio's logo, played over the launch screen as the app opens.")]
        [SerializeField] private StudioIntroView _introView;

        // AppLifetimeScope (the persistent project root) owns the display config, the ambient time-of-day, the
        // single shared camera pipeline, the run save and rules, the ads, the player's volumes and the leaderboard, all resolved from
        // the parent. The begin-screen's live clouds are driven by the app scope's fields and by static hand-offs;
        // the balloons' choice, the settings menu and the scoreboard are the launch controls with injected logic of
        // their own.
        protected override void Configure(IContainerBuilder builder)
        {
            IntroVideoLog.Warn = message => Log.Warn("Launch", message);
            builder.RegisterBuildCallback(GameScopeRegistration.InjectUiSfxEmitters);
            if (_introView != null)
            {
                builder.RegisterComponent(_introView);
            }

            if (_choiceView == null)
            {
                Log.Error("Launch", "LaunchLifetimeScope has no LaunchChoiceView: the launch balloons do nothing.", this);
                return;
            }

            builder.RegisterComponent(_choiceView).As<ILaunchChoiceView>();
            builder.RegisterComponentInHierarchy<LaunchPlayTrigger>().As<ILaunchAscent>();
            builder.Register<Run.IContinueGate, Run.ContinueGate>(Lifetime.Singleton);
            builder.RegisterEntryPoint<LaunchChoiceController>();

            if (_settingsView == null)
            {
                Log.Error("Launch", "LaunchLifetimeScope has no SettingsMenuView: the settings balloon does nothing.",
                    this);
                return;
            }

            builder.RegisterComponent(_settingsView).As<ISettingsMenuView>();
            builder.RegisterEntryPoint<LaunchSettingsController>();
            builder.RegisterBuildCallback(resolver => InjectMenuLight(resolver, _settingsView));

            if (_scoreboardView == null)
            {
                Log.Error("Launch", "LaunchLifetimeScope has no ScoreboardView: the scoreboard balloon does nothing.",
                    this);
                return;
            }

            builder.RegisterComponent(_scoreboardView).As<IScoreboardView>();
            builder.RegisterEntryPoint<LaunchScoreboardController>();
            builder.RegisterEntryPoint<LaunchTopScoresController>();
            builder.RegisterBuildCallback(resolver => InjectMenuLight(resolver, _scoreboardView));
        }

        // A menu's card takes the time-of-day light as the game-over card does. The game's scope injects the tints
        // and speculars it finds showing, and the menus are hidden then, so their own are injected here.
        private static void InjectMenuLight(IObjectResolver resolver, Component menu)
        {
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
}
