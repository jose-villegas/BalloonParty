using BalloonParty.Configuration.HeadsUp;
using BalloonParty.Shared;
using BalloonParty.Shared.Quality;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The string-table keys the code writes from, and those the menu builders give the fixed labels they make.
    ///     Fixed labels in scenes and prefabs name theirs on their <see cref="View.LocalizedText" />; the EditMode
    ///     tests check both sets against every table.
    /// </summary>
    internal static class LocalizationKeys
    {
        internal const string LaunchPlay = "launch.play";
        internal const string LaunchContinue = "launch.continue";
        internal const string LaunchStartOver = "launch.start_over";
        internal const string LaunchSettings = "launch.settings";

        internal const string SettingsTitle = "settings.title";
        internal const string SettingsEffects = "settings.effects";
        internal const string SettingsMusic = "settings.music";
        internal const string SettingsGraphicsAuto = "settings.graphics_auto";
        internal const string SettingsLanguageAuto = "settings.language_auto";
        internal const string SettingsAuto = "settings.auto";
        internal const string SettingsDone = "settings.done";
        internal const string SettingsRestart = "settings.restart";
        internal const string SettingsQuit = "settings.quit";

        internal const string GameOverTitle = "gameover.title";
        internal const string GameOverStartOver = "gameover.start_over";
        internal const string GameOverBoost = "gameover.boost";
        internal const string GameOverAd = "gameover.ad";
        internal const string GameOverLevel = "gameover.level";
        internal const string GameOverPoints = "gameover.points";
        internal const string GameOverBest = "gameover.best";
        internal const string GameOverRetry = "gameover.retry";

        internal const string TooltipLevel = "tooltip.level";
        internal const string TooltipLevelCard = "tooltip.level_card";
        internal const string TooltipBonusCard = "tooltip.bonus_card";

        internal const string CardCapped = "card.capped";
        internal const string CardBonusRibbon = "card.bonus_ribbon";

        private const string HeadsUpPrefix = "headsup.";
        private const string DetailSuffix = ".detail";

        internal static string CardTitle(UpgradeKind kind)
        {
            return "card." + kind + ".title";
        }

        internal static string CardDescription(UpgradeKind kind)
        {
            return "card." + kind + ".description";
        }

        internal static string HeadsUp(HeadsUpStyleId id)
        {
            return HeadsUpPrefix + id;
        }

        internal static string HeadsUpDetail(HeadsUpStyleId id)
        {
            return HeadsUpPrefix + id + DetailSuffix;
        }

        /// <summary>A palette colour's name, as a heads-up writes it ("Green done").</summary>
        internal static string ColorName(string paletteId)
        {
            return "color." + paletteId;
        }

        /// <summary>A graphics quality's name, on its button and in the graphics caption.</summary>
        internal static string Quality(GraphicsQuality quality)
        {
            return "quality." + quality;
        }

        /// <summary>A language's own name for itself, the same in every table, so a player finds theirs in any.</summary>
        internal static string LanguageName(Language language)
        {
            return "language." + language;
        }
    }
}
