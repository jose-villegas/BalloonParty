using System;
using System.Collections.Generic;
using System.Text;
using BalloonParty.Configuration.Localization;
using BalloonParty.Shared.Diagnostics;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     Draws Chinese in every font the game uses: makes a dynamic TMP font from
    ///     <see cref="ILocalizationSettings.CjkFont" /> and puts it at the end of TMP's global fallback list, which every
    ///     font asset falls back to for a character it lacks. While Chinese is the language it renders the whole Chinese
    ///     table's characters into the atlas at once, so the first Chinese line costs no hitch, and logs any character
    ///     the font can't draw. The global list is swapped for a copy, not added to, and put back on dispose, so play
    ///     in the Editor never leaves the runtime font in TMP's settings asset.
    /// </summary>
    internal sealed class CjkFontFallback : IDisposable
    {
        private const string LogTag = "Localization";

        private readonly ILocalizationSettings _settings;
        private readonly ILocalizer _localizer;
        private readonly CompositeDisposable _subscriptions = new();

        private TMP_FontAsset _font;
        private List<TMP_FontAsset> _originalFallbacks;
        private bool _filled;

        public CjkFontFallback(ILocalizationSettings settings, ILocalizer localizer)
        {
            _settings = settings;
            _localizer = localizer;
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            if (_font == null)
            {
                return;
            }

            TMP_Settings.fallbackFontAssets = _originalFallbacks;
            Object.Destroy(_font);
            _font = null;
        }

        /// <summary>Called as the app scope builds, before any label is written, so none is drawn without it.</summary>
        internal void Install()
        {
            if (_settings.CjkFont == null)
            {
                Log.Warn(LogTag, "No CJK font assigned; Chinese text is left to TMP's own fallbacks");
                return;
            }

            var size = _settings.CjkAtlasSize;
            _font = TMP_FontAsset.CreateFontAsset(_settings.CjkFont, _settings.CjkSamplingPointSize,
                _settings.CjkAtlasPadding, GlyphRenderMode.SDFAA, size, size);
            if (_font == null)
            {
                Log.Error(LogTag, $"Couldn't make a TMP font from {_settings.CjkFont.name}; Chinese won't draw");
                return;
            }

            _font.name = _settings.CjkFont.name + " (CJK fallback)";
            _originalFallbacks = TMP_Settings.fallbackFontAssets;
            var fallbacks = _originalFallbacks != null
                ? new List<TMP_FontAsset>(_originalFallbacks)
                : new List<TMP_FontAsset>();
            fallbacks.Add(_font);
            TMP_Settings.fallbackFontAssets = fallbacks;

            _localizer.Language
                .Where(language => language == Language.ChineseSimplified)
                .Subscribe(_ => FillOnce())
                .AddTo(_subscriptions);
        }

        private void FillOnce()
        {
            if (_filled)
            {
                return;
            }

            _filled = true;
            var characters = ChineseCharacters(StringTables.AssetFor(_settings, Language.ChineseSimplified));
            if (!_font.TryAddCharacters(characters, out var missing) && !string.IsNullOrEmpty(missing))
            {
                Log.Error(LogTag, $"{_settings.CjkFont.name} can't draw these Chinese characters: {missing}");
            }
        }

        // Every character above Latin in the table (CJK and its punctuation): the Latin ones are the game's own fonts'.
        private static string ChineseCharacters(TextAsset table)
        {
            if (table == null)
            {
                return string.Empty;
            }

            var seen = new HashSet<char>();
            var characters = new StringBuilder();
            foreach (var character in table.text)
            {
                if (character >= '⺀' && seen.Add(character))
                {
                    characters.Append(character);
                }
            }

            return characters.ToString();
        }
    }
}
