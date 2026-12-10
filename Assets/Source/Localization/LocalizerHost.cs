using UniRx;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The app's <see cref="ILocalizer" /> for <see cref="View.LocalizedText" />: fixed labels sit in many scenes and
    ///     prefabs that no scope injects, and the language is app-wide, as navigation is. <c>AppLifetimeScope</c> attaches
    ///     its localizer when it builds and detaches it when it goes; code that is injected takes the localizer from its
    ///     scope instead.
    /// </summary>
    internal static class LocalizerHost
    {
        private static readonly ReactiveProperty<ILocalizer> CurrentLocalizer = new();

        /// <summary>The app's localizer; null until the app scope builds, as in the Editor out of play.</summary>
        internal static IReadOnlyReactiveProperty<ILocalizer> Current => CurrentLocalizer;

        internal static void Attach(ILocalizer localizer)
        {
            CurrentLocalizer.Value = localizer;
        }

        internal static void Detach(ILocalizer localizer)
        {
            if (CurrentLocalizer.Value == localizer)
            {
                CurrentLocalizer.Value = null;
            }
        }
    }
}
