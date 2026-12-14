using Shared.Localization;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The names a table's templates fill (<c>{level}</c>), so each language puts each value where its grammar wants
    ///     it. A translation uses the same names as the source; the tests check it.
    /// </summary>
    internal static class LocalizationArgs
    {
        /// <summary>The number a counted key is picked by (<see cref="ILocalizer.Plural" />).</summary>
        internal const string Count = Localizer.CountName;

        internal const string Level = "level";
        internal const string Points = "points";

        /// <summary>A card's name, its icon in front.</summary>
        internal const string Card = "card";

        /// <summary>A balloon colour's name.</summary>
        internal const string Colour = "colour";

        /// <summary>A graphics quality's name.</summary>
        internal const string Quality = "quality";

        /// <summary>A language's name for itself.</summary>
        internal const string Language = "language";

        /// <summary>A time of play, written as numbers (<c>12:31</c>), the same in every language.</summary>
        internal const string Time = "time";
    }
}
