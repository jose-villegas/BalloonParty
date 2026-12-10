using System;
using System.Collections.Generic;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     One language's text, parsed from its table file: a line is <c>key = value</c>, <c>#</c> starts a comment
    ///     line, blank lines are skipped, and <c>\n</c> in a value is a line break. A line starting <c>@</c> is part of
    ///     the header that describes the language (<c>@code = pt-BR</c>, see <see cref="Language" />). Whitespace around
    ///     the key and the value is trimmed. A key given twice keeps the last value and is reported in
    ///     <see cref="Duplicates" />, and a line with no <c>=</c> in <see cref="Malformed" />, so a test can catch either.
    /// </summary>
    internal sealed class StringTable
    {
        private readonly Dictionary<string, string> _entries = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _header = new(StringComparer.Ordinal);
        private readonly List<string> _duplicates = new();
        private readonly List<int> _malformed = new();

        public IReadOnlyCollection<string> Keys => _entries.Keys;

        /// <summary>The header's fields, by name without the <c>@</c>.</summary>
        public IReadOnlyDictionary<string, string> Header => _header;
        public IReadOnlyList<string> Duplicates => _duplicates;

        /// <summary>The 1-based numbers of the lines that are neither blank, a comment nor <c>key = value</c>.</summary>
        public IReadOnlyList<int> Malformed => _malformed;

        public int Count => _entries.Count;

        private StringTable()
        {
        }

        public static StringTable Parse(string text)
        {
            var table = new StringTable();
            if (string.IsNullOrEmpty(text))
            {
                return table;
            }

            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                table.ParseLine(lines[i].Trim(), i + 1);
            }

            return table;
        }

        public bool TryGet(string key, out string value)
        {
            return _entries.TryGetValue(key, out value);
        }

        public bool Contains(string key)
        {
            return _entries.ContainsKey(key);
        }

        private void ParseLine(string line, int number)
        {
            if (line.Length == 0 || line[0] == '#')
            {
                return;
            }

            var split = line.IndexOf('=');
            var key = split > 0 ? line.Substring(0, split).Trim() : string.Empty;
            if (key.Length == 0)
            {
                _malformed.Add(number);
                return;
            }

            var entries = _entries;
            if (key[0] == '@')
            {
                key = key.Substring(1).Trim();
                entries = _header;
            }

            if (entries.ContainsKey(key))
            {
                _duplicates.Add(key);
            }

            entries[key] = line.Substring(split + 1).Trim().Replace("\\n", "\n");
        }
    }
}
