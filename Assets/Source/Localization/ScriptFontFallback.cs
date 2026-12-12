using System;
using System.Collections.Generic;
using System.Text;
using BalloonParty.Configuration.Localization;
using BalloonParty.Shared.Diagnostics;
using TMPro;
using UniRx;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     Draws the scripts the game's own fonts lack (Cyrillic, kana, Han, Hangul): makes a dynamic TMP font from each
    ///     <see cref="ILocalizationSettings.Fonts" /> entry. One that serves every face goes at the end of TMP's global
    ///     fallback list; one that serves some faces (<see cref="ScriptFont.Faces" />) goes in those font assets' own
    ///     fallback lists, which TMP looks in first, so Rounds Black's menus draw Han in a heavy rounded face while
    ///     Patrick Hand's lines keep the handwritten one. In each list the current language's fonts (its table's
    ///     <c>@fonts</c>) come first, so Japanese kanji are drawn in the Japanese font and not in the Simplified Chinese
    ///     one. When a language is first used it renders its table's characters into the atlases at once, so its first
    ///     line costs no hitch, and logs any character a list of its fonts lacks. Every language's name goes into its
    ///     own fonts as it installs, for the language list, which names each language in its own script's font
    ///     (<see cref="IScriptFonts" />).
    ///     Each list is swapped for a copy, never edited, and put back on dispose, so play in the Editor never leaves a
    ///     runtime font in TMP's settings asset or in a font asset; every font's fallback lookups are forgotten with each
    ///     swap.
    /// </summary>
    internal sealed class ScriptFontFallback : IScriptFonts, IDisposable
    {
        private const string LogTag = "Localization";

        // Latin, its accents and Vietnamese are the game's own fonts' (and TMP's default font's), never a script font's.
        private const char FirstScriptCharacter = 'Ͱ';
        private const char FirstVietnamese = 'Ḁ';
        private const char LastVietnamese = 'ỿ';

        private readonly ILocalizationSettings _settings;
        private readonly ILocalizer _localizer;
        private readonly List<Installed> _fonts = new();
        private readonly Dictionary<TMP_FontAsset, List<TMP_FontAsset>> _originalFaceFallbacks = new();
        private readonly HashSet<Language> _filled = new();
        private readonly CompositeDisposable _subscriptions = new();

        private List<TMP_FontAsset> _originalFallbacks;
        private bool _installed;

        public ScriptFontFallback(ILocalizationSettings settings, ILocalizer localizer)
        {
            _settings = settings;
            _localizer = localizer;
        }

        public TMP_FontAsset FontOf(Language language, TMP_FontAsset face)
        {
            // A face that has the whole name already draws it in its own letters: Русский in Rounds Black.
            if (face != null && language.Fonts.Count > 0 && face.HasCharacters(language.Name, out List<char> _))
            {
                return null;
            }

            return First(language, face) ?? First(language, null);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            if (!_installed)
            {
                return;
            }

            TMP_Settings.fallbackFontAssets = _originalFallbacks;
            foreach (var (face, original) in _originalFaceFallbacks)
            {
                face.fallbackFontAssetTable = original;
            }

            ForgetFallbackLookups();
            foreach (var installed in _fonts)
            {
                Object.Destroy(installed.Font);
            }

            _fonts.Clear();
            _originalFaceFallbacks.Clear();
            _installed = false;
        }

        /// <summary>Called as the app scope builds, before any label is written, so none is drawn without them.</summary>
        internal void Install()
        {
            foreach (var scriptFont in _settings.Fonts)
            {
                if (scriptFont?.Font == null)
                {
                    Log.Warn(LogTag, $"Script font '{scriptFont?.Id}' has no font assigned; its scripts are left to TMP");
                    continue;
                }

                var size = _settings.AtlasSize;
                var font = TMP_FontAsset.CreateFontAsset(scriptFont.Font, _settings.SamplingPointSize,
                    _settings.AtlasPadding, GlyphRenderMode.SDFAA, size, size);
                if (font == null)
                {
                    Log.Error(LogTag, $"Couldn't make a TMP font from {scriptFont.Font.name}; its scripts won't draw");
                    continue;
                }

                font.name = scriptFont.Font.name + " (script fallback)";
                var faces = new List<TMP_FontAsset>();
                foreach (var face in scriptFont.Faces)
                {
                    if (face != null)
                    {
                        faces.Add(face);
                        if (!_originalFaceFallbacks.ContainsKey(face))
                        {
                            _originalFaceFallbacks.Add(face, face.fallbackFontAssetTable);
                        }
                    }
                }

                _fonts.Add(new Installed(scriptFont.Id, font, faces));
            }

            _originalFallbacks = TMP_Settings.fallbackFontAssets;
            _installed = true;
            foreach (var language in _localizer.Languages)
            {
                AddCharacters(language, ScriptCharacters(language.Name));
            }

            _localizer.Language.Subscribe(Use).AddTo(_subscriptions);
        }

        /// <summary>The characters of a text a script font draws: past Latin and its accents.</summary>
        internal static bool IsScriptCharacter(char character)
        {
            return character >= FirstScriptCharacter && (character < FirstVietnamese || character > LastVietnamese);
        }

        private void Use(Language language)
        {
            TMP_Settings.fallbackFontAssets = Fallbacks(language, null, _originalFallbacks);
            foreach (var (face, original) in _originalFaceFallbacks)
            {
                face.fallbackFontAssetTable = Fallbacks(language, face, original);
            }

            ForgetFallbackLookups();
            if (_filled.Add(language))
            {
                Fill(language);
            }
        }

        // A list's own fonts, then the language's that serve it, then the rest that do: the language picker names
        // every language in its own.
        private List<TMP_FontAsset> Fallbacks(Language language, TMP_FontAsset face, List<TMP_FontAsset> original)
        {
            var fallbacks = original != null ? new List<TMP_FontAsset>(original) : new List<TMP_FontAsset>();
            foreach (var id in language.Fonts)
            {
                var installed = Find(id);
                if (installed != null && installed.Serves(face) && !fallbacks.Contains(installed.Font))
                {
                    fallbacks.Add(installed.Font);
                }
            }

            foreach (var installed in _fonts)
            {
                if (installed.Serves(face) && !fallbacks.Contains(installed.Font))
                {
                    fallbacks.Add(installed.Font);
                }
            }

            return fallbacks;
        }

        // TMP keeps each character it finds in a fallback in the lookup of the label's font, which would go on drawing
        // the last language's forms (Japanese kanji under Chinese), and in the Editor would point at fonts destroyed
        // with play mode; rebuilding a font's lookup from its own characters forgets them.
        private static void ForgetFallbackLookups()
        {
            foreach (var font in UnityEngine.Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                font.ReadFontAssetDefinition();
            }
        }

        private void Fill(Language language)
        {
            var characters = new StringBuilder();
            foreach (var key in language.Table.Keys)
            {
                language.Table.TryGet(key, out var text);
                characters.Append(text);
            }

            AddCharacters(language, ScriptCharacters(characters.ToString()));
        }

        // Each list the language's fonts make, the global one and each face's, takes every character: each goes into
        // the first of the list's fonts that has it, as TMP would look it up.
        private void AddCharacters(Language language, string characters)
        {
            AddCharacters(language, null, characters);
            foreach (var face in _originalFaceFallbacks.Keys)
            {
                AddCharacters(language, face, characters);
            }
        }

        private void AddCharacters(Language language, TMP_FontAsset face, string characters)
        {
            var missing = characters;
            var any = false;
            foreach (var id in language.Fonts)
            {
                var installed = Find(id);
                if (installed == null || !installed.Serves(face))
                {
                    continue;
                }

                any = true;
                if (missing.Length > 0)
                {
                    missing = AddTo(installed.Font, missing);
                }
            }

            if (any && missing.Length > 0)
            {
                Log.Error(LogTag, $"No {language.Code} font for {(face != null ? face.name : "every face")} can draw: {missing}");
            }
        }

        // The characters the font still can't draw. TMP's own list of those it didn't add holds every character when
        // it added none, so a font serving two faces would report the second face's characters, already drawn, missing.
        private static string AddTo(TMP_FontAsset font, string characters)
        {
            font.TryAddCharacters(characters, out _);
            if (!font.HasCharacters(characters, out List<char> missing))
            {
                return missing != null ? new string(missing.ToArray()) : characters;
            }

            return string.Empty;
        }

        private TMP_FontAsset First(Language language, TMP_FontAsset face)
        {
            foreach (var id in language.Fonts)
            {
                var installed = Find(id);
                if (installed != null && installed.Serves(face))
                {
                    return installed.Font;
                }
            }

            return null;
        }

        private Installed Find(string id)
        {
            foreach (var installed in _fonts)
            {
                if (string.Equals(installed.Id, id, StringComparison.Ordinal))
                {
                    return installed;
                }
            }

            return null;
        }

        private static string ScriptCharacters(string text)
        {
            var seen = new HashSet<char>();
            var characters = new StringBuilder();
            foreach (var character in text)
            {
                if (IsScriptCharacter(character) && seen.Add(character))
                {
                    characters.Append(character);
                }
            }

            return characters.ToString();
        }

        // A script font made into a TMP font, and the faces it serves: none for every face.
        private sealed class Installed
        {
            private readonly List<TMP_FontAsset> _faces;

            internal string Id { get; }
            internal TMP_FontAsset Font { get; }

            internal Installed(string id, TMP_FontAsset font, List<TMP_FontAsset> faces)
            {
                Id = id;
                Font = font;
                _faces = faces;
            }

            // Whether it belongs in a list: the global one (face null) takes those that serve every face.
            internal bool Serves(TMP_FontAsset face)
            {
                return face == null ? _faces.Count == 0 : _faces.Contains(face);
            }
        }
    }
}
