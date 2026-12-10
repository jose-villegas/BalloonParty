using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BalloonParty.Configuration.HeadsUp;
using BalloonParty.Configuration.Localization;
using BalloonParty.Configuration.Palette;
using BalloonParty.Localization;
using BalloonParty.Shared;
using BalloonParty.Shared.Quality;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TextCore.LowLevel;

namespace BalloonParty.Tests.Localization
{
    /// <summary>
    ///     Pins the shipped string tables: every key is in all three, with the plural forms its language reads and the
    ///     same placeholders as the English; every key the code, the builders and the scenes' and prefabs' fixed labels
    ///     ask for is there; and the Chinese font has a glyph for every Chinese character the tables write.
    /// </summary>
    [TestFixture]
    public class ShippedStringTablesTests
    {
        private const string SettingsPath = "Assets/Configuration/LocalizationSettings.asset";
        private const string HeadsUpPath = "Assets/Configuration/HeadsUpSettings.asset";
        private const string PalettePath = "Assets/Configuration/GamePalette.asset";
        private const string LocalizedTextMeta = "Assets/Source/Localization/View/LocalizedText.cs.meta";

        // Characters at or past the CJK radicals; the Latin fonts have none of these.
        private const char FirstCjk = '⺀';

        private static readonly Regex Placeholder = new(@"\{(\d+)(?:[,:][^}]*)?\}");

        private LocalizationSettings _settings;
        private IReadOnlyDictionary<Language, StringTable> _tables;

        private static IEnumerable<Language> Languages => (Language[])Enum.GetValues(typeof(Language));

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            _settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsPath);
            Assert.IsNotNull(_settings, $"{SettingsPath} should load");
            _tables = StringTables.Load(_settings);
        }

        [Test]
        public void TheSettings_HoldEveryLanguagesTableAndTheChineseFont()
        {
            foreach (var language in Languages)
            {
                Assert.IsNotNull(StringTables.AssetFor(_settings, language), $"{language} should have a table");
            }

            Assert.IsNotNull(_settings.CjkFont, "the Chinese fallback font should be assigned");
        }

        [Test]
        public void EveryTable_HasNoDuplicateOrMalformedLines()
        {
            foreach (var language in Languages)
            {
                CollectionAssert.IsEmpty(_tables[language].Duplicates, $"{language} keys given twice");
                CollectionAssert.IsEmpty(_tables[language].Malformed, $"{language} lines with no key");
            }
        }

        [Test]
        public void EveryKey_IsInAllThreeTables()
        {
            var english = BaseKeys(_tables[Language.English]);
            foreach (var language in Languages.Where(l => l != Language.English))
            {
                var keys = BaseKeys(_tables[language]);
                CollectionAssert.IsEmpty(english.Except(keys), $"keys {language} is missing");
                CollectionAssert.IsEmpty(keys.Except(english), $"keys only {language} has");
            }
        }

        [Test]
        public void EveryCountedKey_HasTheFormsItsLanguageReads()
        {
            foreach (var language in Languages)
            {
                var table = _tables[language];
                foreach (var key in table.Keys.Where(k => k.EndsWith(PluralRules.One)))
                {
                    Assert.IsTrue(table.Contains(PluralRules.BaseKey(key) + PluralRules.Other),
                        $"{language} '{key}' has no other form for every count that isn't one");
                }

                foreach (var key in table.Keys.Where(k => k.EndsWith(PluralRules.Other)))
                {
                    Assert.IsFalse(table.Contains(PluralRules.BaseKey(key)),
                        $"{language} gives '{PluralRules.BaseKey(key)}' both plain and counted");
                }
            }
        }

        [Test]
        public void EveryTranslation_HasTheEnglishPlaceholders()
        {
            var english = _tables[Language.English];
            foreach (var baseKey in BaseKeys(english))
            {
                var expected = Placeholders(english, baseKey);
                foreach (var language in Languages.Where(l => l != Language.English))
                {
                    CollectionAssert.AreEquivalent(expected, Placeholders(_tables[language], baseKey),
                        $"{language} '{baseKey}' placeholders");
                }
            }
        }

        [Test]
        public void EveryKeyTheCodeWrites_IsInTheTables()
        {
            var keys = new List<string>();
            keys.AddRange(typeof(LocalizationKeys)
                .GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string) && !f.IsPrivate)
                .Select(f => (string)f.GetRawConstantValue()));
            foreach (UpgradeKind kind in Enum.GetValues(typeof(UpgradeKind)))
            {
                keys.Add(LocalizationKeys.CardTitle(kind));
                keys.Add(LocalizationKeys.CardDescription(kind));
            }

            var headsUp = AssetDatabase.LoadAssetAtPath<HeadsUpSettings>(HeadsUpPath);
            Assert.IsNotNull(headsUp, $"{HeadsUpPath} should load");
            foreach (HeadsUpStyleId id in Enum.GetValues(typeof(HeadsUpStyleId)))
            {
                keys.Add(LocalizationKeys.HeadsUp(id));
                if (!string.IsNullOrEmpty(headsUp.Style(id)?.DetailWrap))
                {
                    keys.Add(LocalizationKeys.HeadsUpDetail(id));
                }
            }

            foreach (GraphicsQuality quality in Enum.GetValues(typeof(GraphicsQuality)))
            {
                keys.Add(LocalizationKeys.Quality(quality));
            }

            keys.AddRange(Languages.Select(LocalizationKeys.LanguageName));
            AssertInEnglish(keys, "the code");
        }

        [Test]
        public void EveryProgressColour_HasAName()
        {
            var palette = AssetDatabase.LoadAssetAtPath<GamePalette>(PalettePath);
            Assert.IsNotNull(palette, $"{PalettePath} should load");
            CollectionAssert.IsNotEmpty(palette.ProgressColorNames);
            AssertInEnglish(palette.ProgressColorNames.Select(LocalizationKeys.ColorName), "the palette");
        }

        [Test]
        public void EveryFixedLabelsKey_IsInTheTables()
        {
            var guid = Regex.Match(File.ReadAllText(LocalizedTextMeta), @"guid: (\w+)").Groups[1].Value;
            var component = new Regex(@"m_Script: \{fileID: 11500000, guid: " + guid + @", type: 3\}\n" +
                                      @"(?:  .*\n)*?  _key: (.*)\n");
            var overrideKey = new Regex(@"propertyPath: _key\n\s+value: (.*)\n");
            var keys = new List<string>();
            var labels = 0;
            foreach (var path in Directory.GetFiles("Assets", "*.prefab", SearchOption.AllDirectories)
                         .Concat(Directory.GetFiles("Assets", "*.unity", SearchOption.AllDirectories)))
            {
                var text = File.ReadAllText(path).Replace("\r\n", "\n");
                foreach (Match match in component.Matches(text))
                {
                    labels++;
                    keys.Add(match.Groups[1].Value.Trim());
                }

                keys.AddRange(overrideKey.Matches(text).Cast<Match>().Select(m => m.Groups[1].Value.Trim()));
            }

            Assert.Greater(labels, 0, "the scan should find the fixed labels");
            AssertInEnglish(keys.Where(k => k.Length > 0 && k != "''"), "a fixed label");
        }

        [Test]
        public void TheChineseFont_HasEveryChineseCharacterTheTablesWrite()
        {
            var path = AssetDatabase.GetAssetPath(_settings.CjkFont);
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(path), $"{path} should load");
            var characters = new SortedSet<char>();
            foreach (var language in Languages)
            {
                foreach (var key in _tables[language].Keys)
                {
                    _tables[language].TryGet(key, out var text);
                    characters.UnionWith(text.Where(c => c >= FirstCjk));
                }
            }

            CollectionAssert.IsNotEmpty(characters);
            var missing = characters.Where(c => !FontEngine.TryGetGlyphIndex(c, out _)).ToArray();
            CollectionAssert.IsEmpty(missing, $"{path} has no glyph for: {new string(missing)}");
        }

        private void AssertInEnglish(IEnumerable<string> keys, string asker)
        {
            var known = BaseKeys(_tables[Language.English]);
            var missing = keys.Where(k => !known.Contains(PluralRules.BaseKey(k))).Distinct().ToArray();
            CollectionAssert.IsEmpty(missing, $"keys {asker} asks for that the tables don't have");
        }

        private static HashSet<string> BaseKeys(StringTable table)
        {
            return new HashSet<string>(table.Keys.Select(PluralRules.BaseKey), StringComparer.Ordinal);
        }

        // The placeholder numbers a key's text uses, across all its forms: a form may drop the count ("a point").
        private static HashSet<string> Placeholders(StringTable table, string baseKey)
        {
            var numbers = new HashSet<string>();
            foreach (var key in new[] { baseKey, baseKey + PluralRules.One, baseKey + PluralRules.Other })
            {
                if (table.TryGet(key, out var text))
                {
                    numbers.UnionWith(Placeholder.Matches(text).Cast<Match>().Select(m => m.Groups[1].Value));
                }
            }

            return numbers;
        }
    }
}
