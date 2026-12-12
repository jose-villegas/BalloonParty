using System.Collections.Generic;
using UnityEngine;

namespace BalloonParty.Configuration.Localization
{
    /// <summary>
    ///     The string tables, one text file per language, and the fonts the scripts the game's own fonts lack are drawn
    ///     in (see <c>Localization/README.md</c>).
    /// </summary>
    internal interface ILocalizationSettings
    {
        /// <summary>Every language's table; the first is the source (English), which every other falls back to.</summary>
        IReadOnlyList<TextAsset> Tables { get; }

        /// <summary>
        ///     The script fonts a table's <c>@fonts</c> names by id, each made into a TMP fallback at startup: for every
        ///     font, or for the faces it names.
        /// </summary>
        IReadOnlyList<ScriptFont> Fonts { get; }

        /// <summary>The size, in points, the script fonts' glyphs are rendered into their atlases at.</summary>
        int SamplingPointSize { get; }

        /// <summary>Atlas pixels around each glyph: the room an outline or a dilation has to grow into.</summary>
        int AtlasPadding { get; }

        /// <summary>The width and height of each atlas page; more pages are added as needed.</summary>
        int AtlasSize { get; }
    }
}
