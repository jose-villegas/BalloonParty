using System.Collections.Generic;
using BalloonParty.Configuration.Localization;
using BalloonParty.Shared.Diagnostics;
using UnityEngine;

namespace BalloonParty.Localization
{
    /// <summary>Parses the tables <see cref="ILocalizationSettings" /> holds, one per <see cref="Language" />.</summary>
    internal static class StringTables
    {
        private const string LogTag = "Localization";

        internal static IReadOnlyDictionary<Language, StringTable> Load(ILocalizationSettings settings)
        {
            return new Dictionary<Language, StringTable>
            {
                [Language.English] = Parse(settings.English, Language.English),
                [Language.Spanish] = Parse(settings.Spanish, Language.Spanish),
                [Language.ChineseSimplified] = Parse(settings.ChineseSimplified, Language.ChineseSimplified)
            };
        }

        /// <summary>The TextAsset a language's table is read from.</summary>
        internal static TextAsset AssetFor(ILocalizationSettings settings, Language language)
        {
            switch (language)
            {
                case Language.Spanish:
                    return settings.Spanish;
                case Language.ChineseSimplified:
                    return settings.ChineseSimplified;
                default:
                    return settings.English;
            }
        }

        private static StringTable Parse(TextAsset asset, Language language)
        {
            if (asset == null)
            {
                Log.Error(LogTag, $"No {language} string table assigned; its text falls back to English");
                return StringTable.Parse(string.Empty);
            }

            return StringTable.Parse(asset.text);
        }
    }
}
