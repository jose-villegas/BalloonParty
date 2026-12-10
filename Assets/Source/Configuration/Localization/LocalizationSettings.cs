using UnityEngine;

namespace BalloonParty.Configuration.Localization
{
    /// <summary>Inspector-authored <see cref="ILocalizationSettings" />.</summary>
    [CreateAssetMenu(menuName = "Configuration/Localization Settings", fileName = "LocalizationSettings")]
    internal sealed class LocalizationSettings : ScriptableObject, ILocalizationSettings
    {
        [Header("String tables")]
        [Tooltip("The English table: every key's source text, and what any other table falls back to.")]
        [SerializeField] private TextAsset _english;

        [SerializeField] private TextAsset _spanish;

        [Tooltip("Simplified Chinese.")]
        [SerializeField] private TextAsset _chineseSimplified;

        [Header("Chinese font")]
        [Tooltip("Made into a dynamic TMP font when the app starts and put in TMP's global fallback list, so every " +
                 "font in the game draws Chinese in it. Its licence must allow bundling it in the game.")]
        [SerializeField] private Font _cjkFont;

        [Tooltip("Points each glyph is rendered at in the atlas; near Patrick Hand's 90 keeps the edges as crisp.")]
        [SerializeField] [Min(8)] private int _cjkSamplingPointSize = 72;

        [Tooltip("Atlas pixels around each glyph, as a share of the sampling size near the game's other fonts'.")]
        [SerializeField] [Min(1)] private int _cjkAtlasPadding = 7;

        [Tooltip("Each atlas page's width and height; a full Chinese table takes a few pages at the sizes above.")]
        [SerializeField] [Min(256)] private int _cjkAtlasSize = 1024;

        public TextAsset English => _english;
        public TextAsset Spanish => _spanish;
        public TextAsset ChineseSimplified => _chineseSimplified;
        public Font CjkFont => _cjkFont;
        public int CjkSamplingPointSize => _cjkSamplingPointSize;
        public int CjkAtlasPadding => _cjkAtlasPadding;
        public int CjkAtlasSize => _cjkAtlasSize;
    }
}
