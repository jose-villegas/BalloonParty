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
    ///     Draws the scripts the game's own fonts lack (Cyrillic, kana, Han) in every font the game uses: makes a dynamic
    ///     TMP font from each <see cref="ILocalizationSettings.Fonts" /> entry and puts them at the end of TMP's global
    ///     fallback list, the current language's (its table's <c>@fonts</c>) first, so Japanese kanji are drawn in the
    ///     Japanese font and not in the Simplified Chinese one. When a language is first used it renders its table's
    ///     characters into the atlases at once, so its first line costs no hitch, and logs any character no font has.
    ///     Every language's name goes into its own fonts as it installs, for the language list, which names each
    ///     language in its own script's font (<see cref="IScriptFonts" />).
    ///     The global list is swapped for a copy, never edited, and put back on dispose, so play in the Editor never
    ///     leaves a runtime font in TMP's settings asset.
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
        private readonly List<(string Id, TMP_FontAsset Font)> _fonts = new();
        private readonly HashSet<Language> _filled = new();
        private readonly CompositeDisposable _subscriptions = new();

        private List<TMP_FontAsset> _originalFallbacks;
        private bool _installed;

        public ScriptFontFallback(ILocalizationSettings settings, ILocalizer localizer)
        {
            _settings = settings;
            _localizer = localizer;
        }

        public TMP_FontAsset FontOf(Language language)
        {
            foreach (var id in language.Fonts)
            {
                var font = FontFor(id);
                if (font != null)
                {
                    return font;
                }
            }

            return null;
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            if (!_installed)
            {
                return;
            }

            TMP_Settings.fallbackFontAssets = _originalFallbacks;
            foreach (var (_, font) in _fonts)
            {
                Object.Destroy(font);
            }

            _fonts.Clear();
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
                _fonts.Add((scriptFont.Id, font));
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
            var fallbacks = _originalFallbacks != null
                ? new List<TMP_FontAsset>(_originalFallbacks)
                : new List<TMP_FontAsset>();
            foreach (var id in language.Fonts)
            {
                var font = FontFor(id);
                if (font != null && !fallbacks.Contains(font))
                {
                    fallbacks.Add(font);
                }
            }

            // The rest still draw what the language's fonts lack: the language picker names every language in its own.
            foreach (var (_, font) in _fonts)
            {
                if (!fallbacks.Contains(font))
                {
                    fallbacks.Add(font);
                }
            }

            TMP_Settings.fallbackFontAssets = fallbacks;
            if (_filled.Add(language))
            {
                Fill(language);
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

        // Each character goes into the first of the language's fonts that has it, as TMP would look it up.
        private void AddCharacters(Language language, string characters)
        {
            var missing = characters;
            foreach (var id in language.Fonts)
            {
                var font = FontFor(id);
                if (font == null || missing.Length == 0)
                {
                    continue;
                }

                font.TryAddCharacters(missing, out var notAdded);
                missing = notAdded ?? string.Empty;
            }

            if (language.Fonts.Count > 0 && missing.Length > 0)
            {
                Log.Error(LogTag, $"No {language.Code} font can draw: {missing}");
            }
        }

        private TMP_FontAsset FontFor(string id)
        {
            foreach (var (fontId, font) in _fonts)
            {
                if (string.Equals(fontId, id, StringComparison.Ordinal))
                {
                    return font;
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
    }
}
