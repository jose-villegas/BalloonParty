using BalloonParty.Shared.Diagnostics;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Game
{
    [DefaultExecutionOrder(-5001)]
    public class LaunchLifetimeScope : LifetimeScope
    {
        [Tooltip("The launch screen's balloons: the big one's press, and the banner's, go through it to Play or " +
            "Continue, the small one's to Start over.")]
        [SerializeField] private LaunchChoiceView _choiceView;

        // AppLifetimeScope (the persistent project root) owns the display config, the ambient time-of-day, the
        // single shared camera pipeline and the run save, all resolved from the parent. The begin-screen's live
        // clouds are driven by the app scope's fields and by static hand-offs; the balloons' choice is the one
        // launch control with injected logic of its own.
        protected override void Configure(IContainerBuilder builder)
        {
            if (_choiceView == null)
            {
                Log.Error("Launch", "LaunchLifetimeScope has no LaunchChoiceView: the launch balloons do nothing.", this);
                return;
            }

            builder.RegisterComponent(_choiceView).As<ILaunchChoiceView>();
            builder.RegisterComponentInHierarchy<LaunchPlayTrigger>().As<ILaunchAscent>();
            builder.RegisterEntryPoint<LaunchChoiceController>();
        }
    }
}
