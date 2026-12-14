using BalloonParty.Shared.Diagnostics;
using Shared.Localization;
using VContainer;

namespace BalloonParty.Localization
{
    /// <summary>The app scope's localization: the tables, the player's language, and the script fonts.</summary>
    internal static class LocalizationRegistration
    {
        private const string LogTag = "Localization";
        private const string LanguageKey = "Language";

        internal static void RegisterLocalization(this IContainerBuilder builder, ILocalizationSettings settings)
        {
            LocalizationLog.Info = message => Log.Info(LogTag, message);
            LocalizationLog.Warn = message => Log.Warn(LogTag, message);
            LocalizationLog.Error = message => Log.Error(LogTag, message);
            builder.RegisterInstance(settings);
            builder.Register(_ => new Localizer(LanguageSet.Load(settings)), Lifetime.Singleton)
                .AsSelf()
                .As<ILocalizer>();
            builder.RegisterInstance<ILanguageStore>(new PlayerPrefsLanguageStore(LanguageKey));
            builder.Register<ILanguageSelection>(resolver => new LanguageSelection(resolver.Resolve<Localizer>(),
                resolver.Resolve<ILanguageStore>(), DeviceLocale.Tag()), Lifetime.Singleton);
            builder.Register<ScriptFontFallback>(Lifetime.Singleton).AsSelf().As<IScriptFonts>();
            builder.RegisterBuildCallback(Install);
        }

        // At build, before any scene's label is enabled: the language first, so the first text is written in it, then
        // the fonts that draw it, then the localizer handed to the fixed labels.
        private static void Install(IObjectResolver resolver)
        {
            resolver.Resolve<ILanguageSelection>();
            resolver.Resolve<ScriptFontFallback>().Install();
            LocalizerHost.Attach(resolver.Resolve<ILocalizer>());
        }
    }
}
