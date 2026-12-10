namespace BalloonParty.Localization
{
    /// <summary>
    ///     The player's choice of language in the settings menu: the device's, or one of the game's. Kept by name, and
    ///     the settings menu's buttons pass it as a number, so append new values at the end.
    /// </summary>
    internal enum LanguageChoice
    {
        Auto,
        English,
        Spanish,
        ChineseSimplified
    }
}
