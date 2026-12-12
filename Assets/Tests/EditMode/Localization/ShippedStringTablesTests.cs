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
using BalloonParty.Localization.View;
using BalloonParty.Shared;
using BalloonParty.Shared.Quality;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace BalloonParty.Tests.Localization
{
    /// <summary>
    ///     Pins the shipped string tables as data: every table in the folder is in the settings and reads as a language;
    ///     every key the source has is in every table (or the table it inherits from), with the plural forms its rule
    ///     reads and the source's placeholder names; the catalogue (<see cref="LocalizationKeys" />) and every fixed
    ///     label name only keys the source has, and the source has no key neither names; every TMP label in a scene or
    ///     prefab says where its text comes from; and each table's script characters are in its fonts. Adding a
    ///     language is adding a table: these tests cover it with no change.
    /// </summary>
    [TestFixture]
    public class ShippedStringTablesTests
    {
        private const string SettingsPath = "Assets/Configuration/LocalizationSettings.asset";
        private const string TablesFolder = "Assets/Configuration/Localization";
        private const string HeadsUpPath = "Assets/Configuration/HeadsUpSettings.asset";
        private const string PalettePath = "Assets/Configuration/GamePalette.asset";

        private static readonly string[] SkippedFolders = { "/TextMesh Pro/", "/Plugins/", "/Samples/" };

        private LocalizationSettings _settings;
        private LanguageSet _languages;

        private Language Source => _languages.Source;
        private IEnumerable<Language> Translations => _languages.All.Skip(1);

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            _settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsPath);
            Assert.IsNotNull(_settings, $"{SettingsPath} should load");
            _languages = LanguageSet.Load(_settings);
        }

        [Test]
        public void EveryTableInTheFolder_IsInTheSettings_AndReadsAsALanguage()
        {
            var listed = _settings.Tables.Select(AssetDatabase.GetAssetPath).ToList();
            CollectionAssert.AllItemsAreNotNull(_settings.Tables, "an unassigned table");
            foreach (var path in Directory.GetFiles(TablesFolder, "*.txt"))
            {
                CollectionAssert.Contains(listed, path.Replace('\\', '/'), "a table the settings don't list");
            }

            Assert.AreEqual(_settings.Tables.Count, _languages.All.Count, "every table has a code, a name, and its own code");
            Assert.AreEqual("en", Source.Code, "English is the source, first in the settings");
        }

        [Test]
        public void EveryTable_HasNoDuplicateOrMalformedLines_AndAKnownPluralRule()
        {
            foreach (var language in _languages.All)
            {
                CollectionAssert.IsEmpty(language.Table.Duplicates, $"{language} keys given twice");
                CollectionAssert.IsEmpty(language.Table.Malformed, $"{language} lines with no key");
                Assert.IsTrue(PluralRule.TryGet(language.Table.Header[LanguageSet.PluralField], out _),
                    $"{language}'s @plural");
            }
        }

        [Test]
        public void EveryInheritingTable_NamesATableThatIsNotItself()
        {
            foreach (var language in _languages.All.Where(l => l.InheritsCode != null))
            {
                var parent = _languages.ParentOf(language);
                Assert.IsNotNull(parent, $"{language} inherits from {language.InheritsCode}, which no table is");
                Assert.AreNotSame(language, parent, $"{language} inherits from itself");
            }
        }

        [Test]
        public void EverySourceKey_IsInEveryTable_OrTheTableItInherits()
        {
            var source = BaseKeys(Source.Table);
            foreach (var language in Translations)
            {
                var keys = new HashSet<string>(StringComparer.Ordinal);
                for (var l = language; l != null && l != Source; l = _languages.ParentOf(l))
                {
                    keys.UnionWith(BaseKeys(l.Table));
                }

                CollectionAssert.IsEmpty(source.Except(keys), $"keys {language} is missing");
                CollectionAssert.IsEmpty(BaseKeys(language.Table).Except(source), $"keys only {language} has");
            }
        }

        [Test]
        public void EveryCountedKey_HasTheFormsItsLanguagesRuleReads()
        {
            foreach (var language in _languages.All)
            {
                var table = language.Table;
                var counted = table.Keys.Where(PluralRule.IsForm).Select(PluralRule.BaseKey).Distinct();
                foreach (var baseKey in counted)
                {
                    Assert.IsFalse(table.Contains(baseKey), $"{language} gives '{baseKey}' both plain and counted");
                    foreach (var category in language.Plural.Categories)
                    {
                        Assert.IsTrue(table.Contains(baseKey + PluralRule.Suffix(category)),
                            $"{language} '{baseKey}' has no {category} form, which its rule reads");
                    }
                }
            }
        }

        [Test]
        public void EveryTranslation_HasTheSourcesPlaceholderNames()
        {
            foreach (var baseKey in BaseKeys(Source.Table))
            {
                var expected = Placeholders(Source.Table, baseKey);
                foreach (var language in Translations.Where(l => BaseKeys(l.Table).Contains(baseKey)))
                {
                    CollectionAssert.AreEquivalent(expected, Placeholders(language.Table, baseKey),
                        $"{language} '{baseKey}' placeholders");
                }
            }
        }

        [Test]
        public void EveryPlaceholderName_IsALocalizationArg()
        {
            var args = Constants(typeof(LocalizationArgs));
            foreach (var key in BaseKeys(Source.Table))
            {
                CollectionAssert.IsSubsetOf(Placeholders(Source.Table, key), args, $"'{key}' fills a name no code gives");
            }
        }

        [Test]
        public void EveryKeyTheCodeAsksFor_IsInTheSource()
        {
            var missing = CatalogueKeys().Where(k => k == null || !BaseKeys(Source.Table).Contains(k)).ToArray();
            CollectionAssert.IsEmpty(missing, "keys the catalogue names that the source table doesn't have");
        }

        [Test]
        public void EveryLabelsKey_IsInTheSource()
        {
            var missing = LabelKeys().Where(k => !BaseKeys(Source.Table).Contains(k)).Distinct().ToArray();
            CollectionAssert.IsEmpty(missing, "keys a fixed label names that the source table doesn't have");
        }

        [Test]
        public void EverySourceKey_IsNamedByTheCatalogueOrALabel()
        {
            var named = new HashSet<string>(CatalogueKeys().Concat(LabelKeys()), StringComparer.Ordinal);
            var orphans = BaseKeys(Source.Table).Where(k => !named.Contains(k)).ToArray();
            CollectionAssert.IsEmpty(orphans, "keys nothing reads: add them to LocalizationKeys or drop them");
        }

        [Test]
        public void EveryTmpLabelInAScene_SaysWhereItsTextComesFrom()
        {
            var unlabelled = new List<string>();
            foreach (var path in AssetPaths("*.unity"))
            {
                var text = File.ReadAllText(path).Replace("\r\n", "\n");
                var labelled = new HashSet<string>(ComponentObjects(text, ScriptGuid(typeof(LocalizedText))));
                unlabelled.AddRange(TmpGuids().SelectMany(guid => ComponentObjects(text, guid))
                    .Where(go => !labelled.Contains(go)).Select(go => $"{path} object {go}"));
            }

            CollectionAssert.IsEmpty(unlabelled, "TMP labels with no LocalizedText");
        }

        [Test]
        public void EveryTmpLabelInAPrefab_SaysWhereItsTextComesFrom_AndAKeyedOneHasAKey()
        {
            var problems = new List<string>();
            foreach (var path in RootPrefabs())
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                    {
                        var where = $"{path}: {PathOf(label.transform)}";
                        if (!label.TryGetComponent<LocalizedText>(out var localized))
                        {
                            problems.Add(where + " has no LocalizedText");
                            continue;
                        }

                        var fields = new SerializedObject(localized);
                        if (fields.FindProperty("_source").enumValueIndex == (int)LabelSource.Key &&
                            string.IsNullOrEmpty(fields.FindProperty("_key").stringValue))
                        {
                            problems.Add(where + " is keyed but names no key");
                        }
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            CollectionAssert.IsEmpty(problems);
        }

        [Test]
        public void EveryFontATableNames_IsInTheSettings()
        {
            var ids = _settings.Fonts.Select(f => f.Id).ToList();
            CollectionAssert.AllItemsAreUnique(ids);
            foreach (var font in _settings.Fonts)
            {
                Assert.IsNotNull(font.Font, $"script font '{font.Id}' has no font assigned");
            }

            foreach (var language in _languages.All)
            {
                CollectionAssert.IsSubsetOf(language.Fonts, ids, $"{language}'s @fonts");
            }
        }

        [Test]
        public void EveryScriptCharacter_AndEveryLanguagesName_IsInItsLanguagesFonts()
        {
            var glyphs = _settings.Fonts.Where(f => f.Font != null)
                .ToDictionary(f => f.Id, f => FontCharacters(f.Font, AllScriptCharacters()));
            var anyFont = new HashSet<char>(glyphs.Values.SelectMany(g => g));
            var missing = new List<string>();
            foreach (var language in _languages.All)
            {
                var own = language.Fonts.Count == 0
                    ? anyFont
                    : new HashSet<char>(language.Fonts.Where(glyphs.ContainsKey).SelectMany(id => glyphs[id]));
                // The language list draws each name in its own language's font.
                var lacking = ScriptCharacters(language.Table)
                    .Concat(language.Name.Where(ScriptFontFallback.IsScriptCharacter))
                    .Where(c => !own.Contains(c)).Distinct().ToArray();
                if (lacking.Length > 0)
                {
                    missing.Add($"{language}: {new string(lacking)}");
                }
            }

            CollectionAssert.IsEmpty(missing, "characters no font draws: run Tools/fonts/subset_fonts.py");
        }

        [Test]
        public void EveryScriptCharacter_IsInItsLanguagesFontsForEachFaceTheyServe()
        {
            var glyphs = _settings.Fonts.Where(f => f.Font != null)
                .ToDictionary(f => f.Id, f => FontCharacters(f.Font, AllScriptCharacters()));
            var missing = new List<string>();
            foreach (var language in _languages.All)
            {
                var fonts = _settings.Fonts.Where(f => language.Fonts.Contains(f.Id) && glyphs.ContainsKey(f.Id))
                    .ToList();
                // A face's own fallback list holds only the fonts that serve it, ahead of those for every face.
                foreach (var face in fonts.SelectMany(f => f.Faces).Distinct())
                {
                    var own = new HashSet<char>(fonts.Where(f => f.Faces.Contains(face)).SelectMany(f => glyphs[f.Id]));
                    var lacking = ScriptCharacters(language.Table)
                        .Concat(language.Name.Where(ScriptFontFallback.IsScriptCharacter))
                        .Where(c => !own.Contains(c)).Distinct().ToArray();
                    if (lacking.Length > 0)
                    {
                        missing.Add($"{language} in {face.name}: {new string(lacking)}");
                    }
                }
            }

            CollectionAssert.IsEmpty(missing, "characters a face's script fonts lack: run Tools/fonts/subset_fonts.py");
        }

        private static IEnumerable<string> AssetPaths(string pattern)
        {
            return Directory.GetFiles("Assets", pattern, SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/'))
                .Where(p => !SkippedFolders.Any(p.Contains));
        }

        // Prefabs no other prefab nests: a nested one's labels may leave a key to the prefab around it, so each is
        // checked inside its outermost prefab, with every override applied.
        private static IEnumerable<string> RootPrefabs()
        {
            var prefabs = AssetPaths("*.prefab").ToList();
            var nested = new HashSet<string>(prefabs
                .SelectMany(p => AssetDatabase.GetDependencies(p, false).Where(d => d != p && d.EndsWith(".prefab"))));
            var tmp = TmpGuids().ToArray();
            return prefabs.Where(p => !nested.Contains(p) && AssetDatabase.GetDependencies(p, true)
                .Where(d => d.EndsWith(".prefab"))
                .Any(d => tmp.Any(File.ReadAllText(d).Contains)));
        }

        private static IEnumerable<string> TmpGuids()
        {
            return new[] { ScriptGuid(typeof(TextMeshProUGUI)), ScriptGuid(typeof(TextMeshPro)) };
        }

        private static string ScriptGuid(Type type)
        {
            var script = AssetDatabase.FindAssets("t:MonoScript " + type.Name)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<MonoScript>)
                .FirstOrDefault(s => s != null && s.GetClass() == type);
            Assert.IsNotNull(script, $"{type.Name}'s script should be found");
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(script, out var guid, out long _);
            return guid;
        }

        // The game objects that carry a component of this script, as a scene's YAML writes them.
        private static IEnumerable<string> ComponentObjects(string yaml, string scriptGuid)
        {
            var component = new Regex(@"m_GameObject: \{fileID: (-?\d+)\}\n(?:  .*\n)*?  m_Script: \{fileID: 11500000, guid: " +
                                      scriptGuid + ", type: 3\\}");
            return component.Matches(yaml).Cast<Match>().Select(m => m.Groups[1].Value);
        }

        private static string PathOf(Transform transform)
        {
            return transform.parent == null ? transform.name : PathOf(transform.parent) + "/" + transform.name;
        }

        private IEnumerable<string> LabelKeys()
        {
            var keyed = new Regex(@"^  _key: (.+)$", RegexOptions.Multiline);
            var overridden = new Regex(@"propertyPath: _key\n\s+value: (.+)\n");
            foreach (var path in AssetPaths("*.prefab").Concat(AssetPaths("*.unity")))
            {
                var text = File.ReadAllText(path).Replace("\r\n", "\n");
                foreach (Match match in keyed.Matches(text).Cast<Match>().Concat(overridden.Matches(text).Cast<Match>()))
                {
                    var key = match.Groups[1].Value.Trim();
                    if (key.Length > 0 && key != "''")
                    {
                        yield return key;
                    }
                }
            }
        }

        // Every key the catalogue names: its constants, and each key a game id maps to.
        private static IEnumerable<string> CatalogueKeys()
        {
            var keys = new List<string>(Constants(typeof(LocalizationKeys)));
            foreach (UpgradeKind kind in Enum.GetValues(typeof(UpgradeKind)))
            {
                keys.Add(LocalizationKeys.Cards.Name(kind));
                keys.Add(LocalizationKeys.Cards.Description(kind));
            }

            var headsUp = AssetDatabase.LoadAssetAtPath<HeadsUpSettings>(HeadsUpPath);
            Assert.IsNotNull(headsUp, $"{HeadsUpPath} should load");
            foreach (HeadsUpStyleId id in Enum.GetValues(typeof(HeadsUpStyleId)))
            {
                keys.Add(LocalizationKeys.HeadsUp.Line(id));
                if (!string.IsNullOrEmpty(headsUp.Style(id)?.DetailWrap))
                {
                    keys.Add(LocalizationKeys.HeadsUp.Detail(id));
                }
            }

            foreach (GraphicsQuality quality in Enum.GetValues(typeof(GraphicsQuality)))
            {
                keys.Add(LocalizationKeys.Settings.Quality(quality));
            }

            var palette = AssetDatabase.LoadAssetAtPath<GamePalette>(PalettePath);
            Assert.IsNotNull(palette, $"{PalettePath} should load");
            CollectionAssert.IsNotEmpty(palette.ProgressColorNames);
            keys.AddRange(palette.ProgressColorNames.Select(LocalizationKeys.Palette.ColorName));
            return keys;
        }

        private static HashSet<string> Constants(Type type)
        {
            var values = new HashSet<string>(StringComparer.Ordinal);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            foreach (var field in type.GetFields(flags).Where(f => f.IsLiteral && f.FieldType == typeof(string) &&
                                                                    !f.IsPrivate))
            {
                values.Add((string)field.GetRawConstantValue());
            }

            foreach (var nested in type.GetNestedTypes(flags))
            {
                values.UnionWith(Constants(nested));
            }

            return values;
        }

        private static HashSet<string> BaseKeys(StringTable table)
        {
            return new HashSet<string>(table.Keys.Select(PluralRule.BaseKey), StringComparer.Ordinal);
        }

        // The names a key's text fills, across all its forms.
        private static HashSet<string> Placeholders(StringTable table, string baseKey)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var key in table.Keys.Where(k => PluralRule.BaseKey(k) == baseKey))
            {
                table.TryGet(key, out var text);
                names.UnionWith(NamedFormat.Names(text));
            }

            return names;
        }

        private static IEnumerable<char> ScriptCharacters(StringTable table)
        {
            return table.Keys.SelectMany(k =>
            {
                table.TryGet(k, out var text);
                return text;
            }).Where(ScriptFontFallback.IsScriptCharacter).Distinct();
        }

        private HashSet<char> AllScriptCharacters()
        {
            return new HashSet<char>(_languages.All.SelectMany(l =>
                ScriptCharacters(l.Table).Concat(l.Name.Where(ScriptFontFallback.IsScriptCharacter))));
        }

        private static HashSet<char> FontCharacters(Font font, IEnumerable<char> candidates)
        {
            var path = AssetDatabase.GetAssetPath(font);
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(path), $"{path} should load");
            return new HashSet<char>(candidates.Where(c => FontEngine.TryGetGlyphIndex(c, out _)));
        }
    }
}
