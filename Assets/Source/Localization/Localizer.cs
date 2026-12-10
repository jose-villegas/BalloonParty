using System;
using System.Collections.Generic;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Shared.Extensions;
using UniRx;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The string tables and the language they are read in (<see cref="ILocalizer" />). <see cref="LanguageSelection" />
    ///     sets the language; a lookup tries that language's table, then English's.
    /// </summary>
    internal sealed class Localizer : ILocalizer, IDisposable
    {
        private const string LogTag = "Localization";

        private readonly IReadOnlyDictionary<Language, StringTable> _tables;
        private readonly ReactiveProperty<Language> _language;

        // Each missing key is reported once per language, so a heads-up written every shot can't flood the log.
        private readonly HashSet<string> _reported = new(StringComparer.Ordinal);

        public IReadOnlyReactiveProperty<Language> Language => _language;

        internal Localizer(IReadOnlyDictionary<Language, StringTable> tables, Language language)
        {
            _tables = tables;
            _language = new ReactiveProperty<Language>(language);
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

        public string Format(string key, object arg)
        {
            return Get(key).FormatOrRaw(arg);
        }

        public string Format(string key, object first, object second)
        {
            return Get(key).FormatOrRaw(first, second);
        }

        public string Plural(string key, long count)
        {
            var template = TryFind(key, count, out var text) ? text : Missing(key);
            return template.FormatOrRaw(count);
        }

        internal void Use(Language language)
        {
            _language.Value = language;
        }

        private bool TryFind(string key, long? count, out string text)
        {
            var language = _language.Value;
            if (TryFindIn(language, key, count, out text))
            {
                return true;
            }

            if (language == Localization.Language.English
                || !TryFindIn(Localization.Language.English, key, count, out text))
            {
                return false;
            }

            ReportOnce(language, key, false);
            return true;
        }

        // A counted lookup takes the count's plural form, then the plain key, then the other form: a table may give
        // one text for every count, and an "other" alone still reads better than falling back to another language.
        private bool TryFindIn(Language language, string key, long? count, out string text)
        {
            text = null;
            if (!_tables.TryGetValue(language, out var table) || table == null)
            {
                return false;
            }

            if (count.HasValue && table.TryGet(key + PluralRules.SuffixFor(language, count.Value), out text))
            {
                return true;
            }

            return table.TryGet(key, out text) || (count.HasValue && table.TryGet(key + PluralRules.Other, out text));
        }

        private string Missing(string key)
        {
            ReportOnce(_language.Value, key, true);
            return key;
        }

        private void ReportOnce(Language language, string key, bool inNoTable)
        {
            if (!_reported.Add(inNoTable ? key : language + ":" + key))
            {
                return;
            }

            if (inNoTable)
            {
                Log.Error(LogTag, $"'{key}' is in no string table; writing the key");
            }
            else
            {
                Log.Warn(LogTag, $"'{key}' has no {language} text; writing the English");
            }
        }
    }
}
