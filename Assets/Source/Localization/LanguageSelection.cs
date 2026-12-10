using System.Collections.Generic;
using BalloonParty.Shared.Diagnostics;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The player's language choice (Model): read from <see cref="ILanguageStore" /> when the app starts and laid on
    ///     the <see cref="Localizer" /> at once, so the first text written is in it; written back on every change. A kept
    ///     code no table has any more reads as Auto.
    /// </summary>
    internal sealed class LanguageSelection : ILanguageSelection
    {
        private const string LogTag = "Localization";

        private readonly Localizer _localizer;
        private readonly ILanguageStore _store;
        private readonly Language _detected;

        private Language _choice;

        public Language Choice => _choice;
        public Language Detected => _detected;
        public IReadOnlyList<Language> Languages => _localizer.Languages;

        internal LanguageSelection(Localizer localizer, ILanguageStore store, string deviceLocale)
        {
            _localizer = localizer;
            _store = store;
            _detected = localizer.Set.Match(deviceLocale) ?? localizer.Source;
            _choice = localizer.Set.Find(store.Read());
            _localizer.Use(_choice ?? _detected);
            Log.Info(LogTag, $"Device locale '{deviceLocale}' gives {_detected}; writing in {_localizer.Language.Value} " +
                             $"({(_choice == null ? "auto" : "chosen")})");
        }

        public void Choose(Language language)
        {
            _choice = language;
            _store.Write(language?.Code ?? string.Empty);
            _localizer.Use(language ?? _detected);
        }

        public void Save()
        {
            _store.Flush();
        }
    }
}
