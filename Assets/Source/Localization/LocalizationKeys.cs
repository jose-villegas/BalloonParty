using BalloonParty.Configuration.HeadsUp;
using BalloonParty.Shared;
using BalloonParty.Shared.Quality;
using Shared.Localization;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The catalogue of string-table keys: one nested class per screen or feature, named for its folder, each key
    ///     <c>feature.thing</c> in lower snake case (README, Keys). Code names a key from here, never as a literal; a
    ///     fixed label names its key on its <see cref="LocalizedText" />. Keys that follow a game id (a card's
    ///     kind, a heads-up's style) are mapped one by one, so a new id fails the tests until it has its keys. The
    ///     EditMode tests check every key here and on every label against every table, and that each table key is
    ///     named by one of them.
    /// </summary>
    internal static class LocalizationKeys
    {
        /// <summary>The launch screen's balloon ribbons (<c>Game/LaunchChoiceController</c>).</summary>
        internal static class Launch
        {
            internal const string Play = "launch.play";
            internal const string Continue = "launch.continue";
            internal const string StartOver = "launch.start_over";
            internal const string Settings = "launch.settings";
            internal const string Scoreboard = "launch.scoreboard";
        }

        /// <summary>The launch screen's scoreboard (<c>Game/Leaderboard/Scoreboard</c>).</summary>
        internal static class Scoreboard
        {
            internal const string Title = "scoreboard.title";
            internal const string World = "scoreboard.world";
            internal const string Today = "scoreboard.today";
            internal const string Week = "scoreboard.week";
            internal const string AllTime = "scoreboard.all_time";

            /// <summary>
            ///     A row's place: the level reached, as <see cref="LocalizationArgs.Level" />, and the run clock then, as
            ///     <see cref="LocalizationArgs.Time" />.
            /// </summary>
            internal const string Reached = "scoreboard.reached";

            internal const string Loading = "scoreboard.loading";
            internal const string Offline = "scoreboard.offline";
            internal const string SignedOut = "scoreboard.signed_out";
            internal const string SignIn = "scoreboard.sign_in";
            internal const string Empty = "scoreboard.empty";
            internal const string Unavailable = "scoreboard.unavailable";
        }

        /// <summary>Both settings menus (<c>Game/SettingsMenuView</c>).</summary>
        internal static class Settings
        {
            internal const string Title = "settings.title";
            internal const string Effects = "settings.effects";
            internal const string Music = "settings.music";
            internal const string Vibration = "settings.vibration";

            /// <summary>The graphics caption: what Auto gives the device, as <see cref="LocalizationArgs.Quality" />.</summary>
            internal const string GraphicsAuto = "settings.graphics_auto";

            internal const string Language = "settings.language";

            /// <summary>The language on Auto: the device's language, as <see cref="LocalizationArgs.Language" />.</summary>
            internal const string LanguageAuto = "settings.language_auto";

            internal const string Auto = "settings.auto";
            internal const string Done = "settings.done";
            internal const string Restart = "settings.restart";
            internal const string Quit = "settings.quit";
            internal const string QualityLow = "settings.quality.low";
            internal const string QualityMedium = "settings.quality.medium";
            internal const string QualityHigh = "settings.quality.high";

            internal static string Quality(GraphicsQuality quality)
            {
                switch (quality)
                {
                    case GraphicsQuality.Low:
                        return QualityLow;
                    case GraphicsQuality.Medium:
                        return QualityMedium;
                    case GraphicsQuality.High:
                        return QualityHigh;
                    default:
                        return null;
                }
            }
        }

        /// <summary>The game-over screen (<c>UI/GameOver</c>).</summary>
        internal static class GameOver
        {
            internal const string Title = "gameover.title";

            /// <summary><see cref="LocalizationArgs.Level" />.</summary>
            internal const string Level = "gameover.level";

            /// <summary>Counted: the run's points.</summary>
            internal const string Points = "gameover.points";

            /// <summary><see cref="LocalizationArgs.Level" /> and <see cref="LocalizationArgs.Points" /> of the best run.</summary>
            internal const string Best = "gameover.best";

            /// <summary>Over the ways to retry, and on the plain one once it costs an ad.</summary>
            internal const string Retry = "gameover.retry";

            /// <summary>On the plain retry while it costs nothing.</summary>
            internal const string Free = "gameover.free";

            /// <summary>On the retry that comes with a bonus card.</summary>
            internal const string Bonus = "gameover.bonus";

            internal const string StartOver = "gameover.start_over";
            internal const string Quit = "gameover.quit";
            internal const string Restart = "gameover.restart";
            internal const string Ad = "gameover.ad";
        }

        /// <summary>The shared popup (<c>Prefabs/UI/Popup</c>).</summary>
        internal static class Popup
        {
            internal const string Continue = "popup.continue";
        }

        /// <summary>The level-up popup (<c>UI/LevelUp</c>).</summary>
        internal static class LevelUp
        {
            internal const string Title = "levelup.title";
            internal const string Deflects = "levelup.stats.deflects";
            internal const string Shields = "levelup.stats.shields";
            internal const string Shots = "levelup.stats.shots";
            internal const string Time = "levelup.stats.time";
            internal const string Bounces = "levelup.stats.bounces";
        }

        /// <summary>The on-screen tooltip (<c>UI/Tooltip</c>).</summary>
        internal static class Tooltip
        {
            /// <summary><see cref="LocalizationArgs.Level" />.</summary>
            internal const string Level = "tooltip.level";

            /// <summary><see cref="LocalizationArgs.Level" /> and the <see cref="LocalizationArgs.Card" /> taken.</summary>
            internal const string LevelCard = "tooltip.level_card";

            /// <summary>The <see cref="LocalizationArgs.Card" /> a rewarded retry deals.</summary>
            internal const string BonusCard = "tooltip.bonus_card";
        }

        /// <summary>Upgrade cards, wherever they are named (<c>Shared/UpgradeCardText</c>, <c>UI/CardReveal</c>).</summary>
        internal static class Cards
        {
            internal const string Capped = "cards.capped";
            internal const string BonusRibbon = "cards.bonus_ribbon";
            internal const string BallCapName = "cards.ball_cap.name";
            internal const string BallCapDescription = "cards.ball_cap.description";
            internal const string FasterReloadName = "cards.faster_reload.name";
            internal const string FasterReloadDescription = "cards.faster_reload.description";
            internal const string ShieldName = "cards.shield.name";
            internal const string ShieldDescription = "cards.shield.description";
            internal const string ItemOddsName = "cards.item_odds.name";
            internal const string ItemOddsDescription = "cards.item_odds.description";
            internal const string RaiseLimitsName = "cards.raise_limits.name";
            internal const string RaiseLimitsDescription = "cards.raise_limits.description";
            internal const string SnipeChanceName = "cards.snipe_chance.name";
            internal const string SnipeChanceDescription = "cards.snipe_chance.description";
            internal const string RewardOddsName = "cards.reward_odds.name";
            internal const string RewardOddsDescription = "cards.reward_odds.description";

            /// <summary>The card's name, or null for a kind with none yet (the tests fail on it).</summary>
            internal static string Name(UpgradeKind kind)
            {
                switch (kind)
                {
                    case UpgradeKind.BallCap:
                        return BallCapName;
                    case UpgradeKind.FasterReload:
                        return FasterReloadName;
                    case UpgradeKind.Shield:
                        return ShieldName;
                    case UpgradeKind.ItemOdds:
                        return ItemOddsName;
                    case UpgradeKind.RaiseLimits:
                        return RaiseLimitsName;
                    case UpgradeKind.SnipeChance:
                        return SnipeChanceName;
                    case UpgradeKind.RewardOdds:
                        return RewardOddsName;
                    default:
                        return null;
                }
            }

            internal static string Description(UpgradeKind kind)
            {
                switch (kind)
                {
                    case UpgradeKind.BallCap:
                        return BallCapDescription;
                    case UpgradeKind.FasterReload:
                        return FasterReloadDescription;
                    case UpgradeKind.Shield:
                        return ShieldDescription;
                    case UpgradeKind.ItemOdds:
                        return ItemOddsDescription;
                    case UpgradeKind.RaiseLimits:
                        return RaiseLimitsDescription;
                    case UpgradeKind.SnipeChance:
                        return SnipeChanceDescription;
                    case UpgradeKind.RewardOdds:
                        return RewardOddsDescription;
                    default:
                        return null;
                }
            }
        }

        /// <summary>The handwritten heads-ups (<c>UI/HeadsUp</c>): each style's line, counted by the event's number.</summary>
        internal static class HeadsUp
        {
            internal const string Ready = "headsup.ready";
            internal const string BouncePickup = "headsup.bounce_pickup";
            internal const string BounceWall = "headsup.bounce_wall";
            internal const string BounceWallLast = "headsup.bounce_wall_last";
            internal const string Ricochet = "headsup.ricochet";

            /// <summary>Counted: the shields a ricochet chain has paid, under its line.</summary>
            internal const string RicochetDetail = "headsup.ricochet.detail";

            internal const string Streak = "headsup.streak";
            internal const string SpeedTap = "headsup.speed_tap";
            internal const string Pierce = "headsup.pierce";
            internal const string Shattered = "headsup.shattered";
            internal const string HeartLost = "headsup.heart_lost";

            /// <summary>The <see cref="LocalizationArgs.Colour" /> whose bar filled.</summary>
            internal const string ColorDone = "headsup.color_done";

            internal const string Rainbow = "headsup.rainbow";
            internal const string SnipeReady = "headsup.snipe_ready";

            /// <summary>The style's line, or null for a style with none yet (the tests fail on it).</summary>
            internal static string Line(HeadsUpStyleId id)
            {
                switch (id)
                {
                    case HeadsUpStyleId.Ready:
                        return Ready;
                    case HeadsUpStyleId.BouncePickup:
                        return BouncePickup;
                    case HeadsUpStyleId.BounceWall:
                        return BounceWall;
                    case HeadsUpStyleId.BounceWallLast:
                        return BounceWallLast;
                    case HeadsUpStyleId.Ricochet:
                        return Ricochet;
                    case HeadsUpStyleId.Streak:
                        return Streak;
                    case HeadsUpStyleId.SpeedTap:
                        return SpeedTap;
                    case HeadsUpStyleId.Pierce:
                        return Pierce;
                    case HeadsUpStyleId.Shattered:
                        return Shattered;
                    case HeadsUpStyleId.HeartLost:
                        return HeartLost;
                    case HeadsUpStyleId.ColorDone:
                        return ColorDone;
                    case HeadsUpStyleId.Rainbow:
                        return Rainbow;
                    case HeadsUpStyleId.SnipeReady:
                        return SnipeReady;
                    default:
                        return null;
                }
            }

            /// <summary>The style's second line, for the styles that write one; null for the rest.</summary>
            internal static string Detail(HeadsUpStyleId id)
            {
                return id == HeadsUpStyleId.Ricochet ? RicochetDetail : null;
            }
        }

        /// <summary>The balloon colours' names (<c>Configuration/Palette</c>), keyed by palette id.</summary>
        internal static class Palette
        {
            private const string Prefix = "palette.";

            /// <summary>A palette colour's name, as a heads-up writes it ("Green done"): <c>palette.green</c>.</summary>
            internal static string ColorName(string paletteId)
            {
                return Prefix + paletteId.ToLowerInvariant();
            }
        }
    }
}
