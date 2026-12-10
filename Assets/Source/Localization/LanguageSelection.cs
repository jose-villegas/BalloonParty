using BalloonParty.Shared.Diagnostics;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The player's language choice (Model): read from <see cref="ILanguageStore" /> when the app starts and laid on
    ///     the <see cref="Localizer" /> at once, so the first text written is in it; written back on every change.
    /// </summary>
    internal sealed class LanguageSelection : ILanguageSelection
    {
        private const string LogTag = "Localization";

        private readonly Localizer _localizer;
        private readonly ILanguageStore _store;
        private readonly Language _detected;

        private LanguageChoice _choice;

        public LanguageChoice Choice => _choice;
        public Language Detected => _detected;

        internal LanguageSelection(Localizer localizer, ILanguageStore store, Language device)
        {
            _localizer = localizer;
            _store = store;
            _detected = device;
            _choice = store.Read();
            _localizer.Use(DeviceLanguage.Resolve(_choice, _detected));
            Log.Info(LogTag, $"Device gives {_detected}; writing in {_localizer.Language.Value} ({_choice})");
        }

        public void Choose(LanguageChoice choice)
        {
            _choice = choice;
            _store.Write(choice);
            _localizer.Use(DeviceLanguage.Resolve(choice, _detected));
        }

        public void Save()
        {
            _store.Flush();
        }
    }
}
