using UnityEngine;

namespace BalloonParty.Configuration.Localization
{
    /// <summary>
    ///     The string tables, one text file per language, and the font Chinese is drawn in (see
    ///     <c>Plans/PLAN-Localization.md</c>).
    /// </summary>
    internal interface ILocalizationSettings
    {
        TextAsset English { get; }
        TextAsset Spanish { get; }
        TextAsset ChineseSimplified { get; }

        /// <summary>The CJK font every TMP font falls back to; null leaves Chinese to TMP's own fallbacks.</summary>
        Font CjkFont { get; }

        /// <summary>The size, in points, the CJK font's glyphs are rendered into its atlas at.</summary>
        int CjkSamplingPointSize { get; }

        /// <summary>Atlas pixels around each glyph: the room an outline or a dilation has to grow into.</summary>
        int CjkAtlasPadding { get; }

        /// <summary>The width and height of each of the CJK font's atlas pages; more pages are added as needed.</summary>
        int CjkAtlasSize { get; }
    }
}
