namespace BalloonParty.Localization
{
    /// <summary>
    ///     Which plural form a count takes in each language, by the suffix its table key carries: <c>.one</c> or
    ///     <c>.other</c>. English and Spanish take one for exactly 1; Chinese has no plural, so always other.
    /// </summary>
    internal static class PluralRules
    {
        internal const string One = ".one";
        internal const string Other = ".other";

        internal static string SuffixFor(Language language, long count)
        {
            if (language == Language.ChineseSimplified)
            {
                return Other;
            }

            return count == 1 ? One : Other;
        }

        /// <summary>The key without a plural suffix, or the key itself if it carries none.</summary>
        internal static string BaseKey(string key)
        {
            if (key.EndsWith(One))
            {
                return key.Substring(0, key.Length - One.Length);
            }

            return key.EndsWith(Other) ? key.Substring(0, key.Length - Other.Length) : key;
        }
    }
}
