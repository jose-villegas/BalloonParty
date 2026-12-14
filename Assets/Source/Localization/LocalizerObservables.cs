using System;
using Shared.Localization;
using UniRx;

namespace BalloonParty.Localization
{
    /// <summary>The package's language event as an observable, so a subscriber joins the game's disposables.</summary>
    internal static class LocalizerObservables
    {
        /// <summary>Each language the localizer changes to, from the next change on.</summary>
        internal static IObservable<Language> LanguageChanges(this ILocalizer localizer)
        {
            return Observable.FromEvent<Language>(
                handler => localizer.LanguageChanged += handler,
                handler => localizer.LanguageChanged -= handler);
        }
    }
}
