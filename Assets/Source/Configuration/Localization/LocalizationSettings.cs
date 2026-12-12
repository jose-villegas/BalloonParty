using System.Collections.Generic;
using UnityEngine;

namespace BalloonParty.Configuration.Localization
{
    /// <summary>Inspector-authored <see cref="ILocalizationSettings" />.</summary>
    [CreateAssetMenu(menuName = "Configuration/Localization Settings", fileName = "LocalizationSettings")]
    internal sealed class LocalizationSettings : ScriptableObject, ILocalizationSettings
    {
        [Header("String tables")]
        [Tooltip("Every language's table. The first is the source (English): every key's text, and what any other " +
                 "table falls back to. A table's header says which language it is.")]
        [SerializeField] private TextAsset[] _tables;

        [Header("Script fonts")]
        [Tooltip("Made into dynamic TMP fonts when the app starts and put in TMP's global fallback list, or in the " +
                 "fallback lists of the faces an entry names, the current language's first, so every font in the " +
                 "game draws the scripts it lacks in them.")]
        [SerializeField] private ScriptFont[] _fonts;

        [Tooltip("Points each glyph is rendered at in the atlas; near Patrick Hand's 90 keeps the edges as crisp.")]
        [SerializeField] [Min(8)] private int _samplingPointSize = 72;

        [Tooltip("Atlas pixels around each glyph, as a share of the sampling size near the game's other fonts'.")]
        [SerializeField] [Min(1)] private int _atlasPadding = 7;

        [Tooltip("Each atlas page's width and height; more pages are added as a language needs them.")]
        [SerializeField] [Min(256)] private int _atlasSize = 1024;

        public IReadOnlyList<TextAsset> Tables => _tables ?? System.Array.Empty<TextAsset>();
        public IReadOnlyList<ScriptFont> Fonts => _fonts ?? System.Array.Empty<ScriptFont>();
        public int SamplingPointSize => _samplingPointSize;
        public int AtlasPadding => _atlasPadding;
        public int AtlasSize => _atlasSize;
    }
}
