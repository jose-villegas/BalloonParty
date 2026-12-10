using System;
using System.Collections.Generic;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     Which plural form a whole-number count takes, by CLDR category, for one family of languages. A table names
    ///     its rule in its header (<c>@plural = one</c>) and gives a counted key one form per category its rule
    ///     produces (<c>key.one</c>, <c>key.few</c>, <c>key.many</c>, <c>key.other</c>), or the plain key for every count.
    /// </summary>
    internal sealed class PluralRule
    {
        internal const string One = "one";
        internal const string Few = "few";
        internal const string Many = "many";
        internal const string Other = "other";

        private static readonly string[] Suffixes = { ".zero", ".one", ".two", ".few", ".many", ".other" };

        private static readonly Dictionary<string, PluralRule> Rules = new(StringComparer.Ordinal)
        {
            // Japanese, Chinese, Korean, Vietnamese, Indonesian, Thai: no plural.
            ["none"] = new PluralRule("none", new[] { Other }, _ => Other),

            // English, German, Dutch, Italian, Spanish, European Portuguese, Finnish, Turkish: one for exactly 1.
            ["one"] = new PluralRule("one", new[] { One, Other }, n => n == 1 ? One : Other),

            // French, Brazilian Portuguese: one for 0 and 1.
            ["zero-one"] = new PluralRule("zero-one", new[] { One, Other }, n => n == 0 || n == 1 ? One : Other),

            // Russian, Ukrainian: 1, 21, 31 one; 2-4, 22-24 few; the rest many.
            ["east-slavic"] = new PluralRule("east-slavic", new[] { One, Few, Many }, EastSlavic),

            // Polish: 1 alone one; 2-4, 22-24 few; the rest many.
            ["polish"] = new PluralRule("polish", new[] { One, Few, Many }, Polish)
        };

        private readonly Func<long, string> _categoryFor;
        private readonly string[] _categories;

        public string Id { get; }

        /// <summary>The categories a whole-number count can take under this rule: the forms a counted key needs.</summary>
        public IReadOnlyList<string> Categories => _categories;

        private PluralRule(string id, string[] categories, Func<long, string> categoryFor)
        {
            Id = id;
            _categories = categories;
            _categoryFor = categoryFor;
        }

        internal static bool TryGet(string id, out PluralRule rule)
        {
            return Rules.TryGetValue(id ?? string.Empty, out rule);
        }

        /// <summary>The key without a plural suffix, or the key itself if it carries none.</summary>
        internal static string BaseKey(string key)
        {
            foreach (var suffix in Suffixes)
            {
                if (key.EndsWith(suffix, StringComparison.Ordinal))
                {
                    return key.Substring(0, key.Length - suffix.Length);
                }
            }

            return key;
        }

        /// <summary>Whether the key ends in a plural form's suffix.</summary>
        internal static bool IsForm(string key)
        {
            return !ReferenceEquals(BaseKey(key), key);
        }

        internal static string Suffix(string category)
        {
            return "." + category;
        }

        public string CategoryFor(long count)
        {
            return _categoryFor(count < 0 ? -count : count);
        }

        private static string EastSlavic(long n)
        {
            var units = n % 10;
            var tens = n % 100;
            if (units == 1 && tens != 11)
            {
                return One;
            }

            return units >= 2 && units <= 4 && (tens < 12 || tens > 14) ? Few : Many;
        }

        private static string Polish(long n)
        {
            if (n == 1)
            {
                return One;
            }

            var units = n % 10;
            var tens = n % 100;
            return units >= 2 && units <= 4 && (tens < 12 || tens > 14) ? Few : Many;
        }
    }
}
