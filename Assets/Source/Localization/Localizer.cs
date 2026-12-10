using System;
using System.Collections.Generic;
using BalloonParty.Shared.Diagnostics;
using UniRx;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The string tables and the language they are read in (<see cref="ILocalizer" />). <see cref="LanguageSelection" />
    ///     sets the language. A lookup tries that language's table, then the tables it inherits from (Latin American
    ///     Spanish from Spanish), then the source's; reaching the source for a language that doesn't inherit from it is
    ///     logged once as a warning.
    /// </summary>
    internal sealed class Localizer : ILocalizer, IDisposable
    {
        private const string LogTag = "Localization";

        // A chain of inherited tables longer than this is a loop in the headers.
        private const int MaxInheritance = 8;

        private readonly LanguageSet _languages;
        private readonly ReactiveProperty<Language> _language;

        // Each missing key is reported once per language, so a heads-up written every shot can't flood the log.
        private readonly HashSet<string> _reported = new(StringComparer.Ordinal);

        public IReadOnlyReactiveProperty<Language> Language => _language;
        public IReadOnlyList<Language> Languages => _languages.All;
        public Language Source => _languages.Source;

        internal LanguageSet Set => _languages;

        internal Localizer(LanguageSet languages)
        {
            _languages = languages;
            _language = new ReactiveProperty<Language>(languages.Source);
        }

        public void Dispose()
        {
            LocalizerHost.Detach(this);
            _language.Dispose();
        }

        public string Get(string key)
        {
            return TryFind(key, null, out var text) ? text : Missing(key);
        }

        public bool TryGet(string key, out string text)
        {
            return TryFind(key, null, out text);
        }

        public string Format(string key, string name, object value)
        {
            return NamedFormat.Apply(_language.Value.Culture, Get(key), name, value);
        }

        public string Format(string key, string firstName, object firstValue, string secondName, object secondValue)
        {
            return NamedFormat.Apply(_language.Value.Culture, Get(key), firstName, firstValue, secondName,
                secondValue);
        }

        public string Plural(string key, long count)
        {
            var template = TryFind(key, count, out var text) ? text : Missing(key);
            return NamedFormat.Apply(_language.Value.Culture, template, LocalizationArgs.Count, count);
        }

        internal void Use(Language language)
        {
            _language.Value = language ?? _languages.Source;
        }

        private bool TryFind(string key, long? count, out string text)
        {
            var current = _language.Value;
            var language = current;
            for (var depth = 0; language != null && depth < MaxInheritance; depth++)
            {
                if (TryFindIn(language, key, count, out text))
                {
                    return true;
                }

                if (language == _languages.Source)
                {
                    return false;
                }

                language = _languages.ParentOf(language);
            }

            if (!TryFindIn(_languages.Source, key, count, out text))
            {
                return false;
            }

            ReportOnce(current, key, false);
            return true;
        }

        // A counted lookup takes the count's plural form by the table's own rule, then the plain key, then the other
        // form: a table may give one text for every count.
        private static bool TryFindIn(Language language, string key, long? count, out string text)
        {
            var table = language.Table;
            if (count.HasValue &&
                table.TryGet(key + PluralRule.Suffix(language.Plural.CategoryFor(count.Value)), out text))
            {
                return true;
            }

            return table.TryGet(key, out text) ||
                   (count.HasValue && table.TryGet(key + PluralRule.Suffix(PluralRule.Other), out text));
        }

        private string Missing(string key)
        {
            ReportOnce(_language.Value, key, true);
            return key;
        }

        private void ReportOnce(Language language, string key, bool inNoTable)
        {
            if (!_reported.Add(inNoTable ? key : language.Code + ":" + key))
            {
                return;
            }

            if (inNoTable)
            {
                Log.Error(LogTag, $"'{key}' is in no string table; writing the key");
            }
            else
            {
                Log.Warn(LogTag, $"'{key}' has no {language.Code} text; writing the {_languages.Source.Code}");
            }
        }
    }
}
