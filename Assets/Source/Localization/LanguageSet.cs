using System;
using System.Collections.Generic;
using BalloonParty.Configuration.Localization;
using BalloonParty.Shared.Diagnostics;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     Every language the game is written in, read from <see cref="ILocalizationSettings.Tables" />: the first table
    ///     is the source (English), which every other falls back to. Each table's header makes its <see cref="Language" />;
    ///     a table with no code or name is left out and logged, and an unknown plural rule reads as the source's.
    /// </summary>
    internal sealed class LanguageSet
    {
        internal const string CodeField = "code";
        internal const string NameField = "name";
        internal const string MatchesField = "matches";
        internal const string PluralField = "plural";
        internal const string FontsField = "fonts";
        internal const string InheritsField = "inherits";

        private const string LogTag = "Localization";

        private static readonly char[] ListSeparators = { ' ', ',' };

        private readonly List<Language> _languages = new();

        public IReadOnlyList<Language> All => _languages;

        /// <summary>The first table's language: every key's source text, and the last fallback.</summary>
        public Language Source => _languages[0];

        private LanguageSet()
        {
        }

        internal static LanguageSet Load(ILocalizationSettings settings)
        {
            var texts = new List<string>();
            var tables = settings.Tables;
            for (var i = 0; tables != null && i < tables.Count; i++)
            {
                if (tables[i] == null)
                {
                    Log.Error(LogTag, $"String table {i} is not assigned");
                    continue;
                }

                texts.Add(tables[i].text);
            }

            return Parse(texts);
        }

        /// <summary>The languages of these table texts, the first the source; an empty set gets an empty English.</summary>
        internal static LanguageSet Parse(IReadOnlyList<string> tableTexts)
        {
            var set = new LanguageSet();
            foreach (var text in tableTexts)
            {
                set.Add(StringTable.Parse(text));
            }

            if (set._languages.Count == 0)
            {
                set.Add(StringTable.Parse("@code = en\n@name = English\n@plural = one"));
            }

            return set;
        }

        /// <summary>The language with this code (case ignored), or null.</summary>
        public Language Find(string code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return null;
            }

            foreach (var language in _languages)
            {
                if (string.Equals(language.Code, code, StringComparison.OrdinalIgnoreCase))
                {
                    return language;
                }
            }

            return null;
        }

        /// <summary>The language a parent table names, or null for none or one not in the set.</summary>
        public Language ParentOf(Language language)
        {
            return language.InheritsCode == null ? null : Find(language.InheritsCode);
        }

        /// <summary>
        ///     The language a device locale (<c>pt-BR</c>, <c>zh-Hant-TW</c>, <c>es_MX</c>) is written in: the one with
        ///     the most specific matching pattern, earlier tables winning a tie, or null if none matches. A pattern matches
        ///     when its language is the locale's and each of its other parts (script, region) is among the locale's.
        /// </summary>
        public Language Match(string localeTag)
        {
            if (string.IsNullOrEmpty(localeTag))
            {
                return null;
            }

            var locale = Split(localeTag);
            Language best = null;
            var bestScore = 0;
            foreach (var language in _languages)
            {
                foreach (var pattern in language.Matches)
                {
                    var score = Score(Split(pattern), locale);
                    if (score > bestScore)
                    {
                        best = language;
                        bestScore = score;
                    }
                }
            }

            return best;
        }

        private static string[] Split(string tag)
        {
            return tag.Replace('_', '-').Split(new[] { '-' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static int Score(string[] pattern, string[] locale)
        {
            if (pattern.Length == 0 || locale.Length == 0 ||
                !string.Equals(pattern[0], locale[0], StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            for (var i = 1; i < pattern.Length; i++)
            {
                if (Array.FindIndex(locale, 1, part => string.Equals(part, pattern[i],
                        StringComparison.OrdinalIgnoreCase)) < 0)
                {
                    return 0;
                }
            }

            return pattern.Length;
        }

        private static IEnumerable<string> List(StringTable table, string field)
        {
            return table.Header.TryGetValue(field, out var value)
                ? value.Split(ListSeparators, StringSplitOptions.RemoveEmptyEntries)
                : Array.Empty<string>();
        }

        private void Add(StringTable table)
        {
            table.Header.TryGetValue(CodeField, out var code);
            table.Header.TryGetValue(NameField, out var name);
            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(name))
            {
                Log.Error(LogTag, "A string table has no @code or @name in its header; it is left out");
                return;
            }

            if (Find(code) != null)
            {
                Log.Error(LogTag, $"Two string tables are {code}; the second is left out");
                return;
            }

            table.Header.TryGetValue(PluralField, out var pluralId);
            if (!PluralRule.TryGet(pluralId, out var plural))
            {
                plural = _languages.Count > 0 ? Source.Plural : null;
                if (plural == null)
                {
                    PluralRule.TryGet("one", out plural);
                }

                Log.Error(LogTag, $"{code}'s plural rule '{pluralId}' is unknown; its counts read as the source's");
            }

            table.Header.TryGetValue(InheritsField, out var inherits);
            _languages.Add(new Language(code, name, List(table, MatchesField), plural, List(table, FontsField),
                string.IsNullOrEmpty(inherits) ? null : inherits, table));
        }
    }
}
