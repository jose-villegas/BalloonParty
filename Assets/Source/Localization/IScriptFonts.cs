using TMPro;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The script fonts as TMP fonts, for text that names a language in its own words whatever the current language
    ///     is: the language list draws each name in its own script's font, so 日本語 takes Japanese forms under Chinese.
    /// </summary>
    internal interface IScriptFonts
    {
        /// <summary>
        ///     The first of the language's fonts (its table's <c>@fonts</c>) that serves <paramref name="face" />, else
        ///     the first that serves every face; null when the game's own fonts draw it, or the face has its whole name.
        /// </summary>
        TMP_FontAsset FontOf(Language language, TMP_FontAsset face);
    }
}
