using BalloonParty.Configuration.Localization;
using VContainer;

namespace BalloonParty.Localization
{
    /// <summary>The app scope's localization: the tables, the player's language, and the Chinese font.</summary>
    internal static class LocalizationRegistration
    {
        internal static void RegisterLocalization(this IContainerBuilder builder, ILocalizationSettings settings)
        {
            builder.RegisterInstance(settings);
            builder.Register(_ => new Localizer(StringTables.Load(settings), Language.English), Lifetime.Singleton)
                .AsSelf()
                .As<ILocalizer>();
            builder.RegisterInstance<ILanguageStore>(new PlayerPrefsLanguageStore());
            builder.Register<ILanguageSelection>(resolver => new LanguageSelection(resolver.Resolve<Localizer>(),
                resolver.Resolve<ILanguageStore>(), DeviceLanguage.Current()), Lifetime.Singleton);
            builder.Register<CjkFontFallback>(Lifetime.Singleton);
            builder.RegisterBuildCallback(Install);
        }

        // At build, before any scene's label is enabled: the language first, so the first text is written in it, then
        // the font that draws it, then the localizer handed to the fixed labels.
        private static void Install(IObjectResolver resolver)
        {
            resolver.Resolve<ILanguageSelection>();
            resolver.Resolve<CjkFontFallback>().Install();
            LocalizerHost.Attach(resolver.Resolve<ILocalizer>());
        }
    }
}
