using BalloonParty.Shared.Diagnostics;
using BalloonParty.UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Game
{
    [DefaultExecutionOrder(-5001)]
    public class LaunchLifetimeScope : LifetimeScope
    {
        [Tooltip("The launch screen's balloons: each one's press, and its banner's, goes through it: the big one's to " +
            "Play or Continue, the small one's to Start over, the top one's to the settings menu.")]
        [SerializeField] private LaunchChoiceView _choiceView;

        [Tooltip("The settings menu the top balloon opens.")]
        [SerializeField] private SettingsMenuView _settingsView;

        [Tooltip("The studio's logo, played over the launch screen as the app opens.")]
        [SerializeField] private StudioIntroView _introView;

        // AppLifetimeScope (the persistent project root) owns the display config, the ambient time-of-day, the
        // single shared camera pipeline, the run save and the player's volumes, all resolved from the parent. The
        // begin-screen's live clouds are driven by the app scope's fields and by static hand-offs; the balloons'
        // choice and the settings menu are the launch controls with injected logic of their own.
        protected override void Configure(IContainerBuilder builder)
        {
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
            builder.RegisterEntryPoint<LaunchChoiceController>();

            if (_settingsView == null)
            {
                Log.Error("Launch", "LaunchLifetimeScope has no SettingsMenuView: the settings balloon does nothing.",
                    this);
                return;
            }

            builder.RegisterComponent(_settingsView).As<ISettingsMenuView>();
            builder.RegisterEntryPoint<LaunchSettingsController>();
            builder.RegisterBuildCallback(InjectMenuLight);
        }

        // The menu's card takes the time-of-day light as the game-over card does. The game's scope injects the
        // tints and speculars it finds showing, and the menu is hidden then, so its own are injected here.
        private void InjectMenuLight(IObjectResolver resolver)
        {
            foreach (var tint in _settingsView.GetComponentsInChildren<TimeOfDayTint>(true))
            {
                resolver.Inject(tint);
            }

            foreach (var specular in _settingsView.GetComponentsInChildren<TimeOfDaySpecular>(true))
            {
                resolver.Inject(specular);
            }
        }
    }
}
