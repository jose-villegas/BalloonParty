using TMPro;

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The script fonts as TMP fonts, for text that names a language in its own words whatever the current language
    ///     is: the language list draws each name in its own script's font, so 日本語 takes Japanese forms under Chinese.
    /// </summary>
    internal interface IScriptFonts
    {
        /// <summary>The first of the language's fonts (its table's <c>@fonts</c>), or null when the game's own draw it.</summary>
        TMP_FontAsset FontOf(Language language);
    }
}
