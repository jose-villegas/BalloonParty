namespace BalloonParty.Localization.View
{
    /// <summary>Where a label's text comes from (<see cref="LocalizedText" />).</summary>
    internal enum LabelSource
    {
        /// <summary>A string-table key on the label: fixed text, written in the player's language.</summary>
        Key = 0,

        /// <summary>A script writes it from the string tables (a score line, a card's name, a caption).</summary>
        Code = 1,

        /// <summary>No words to translate: a number, a mark, a symbol.</summary>
        Verbatim = 2
    }
}
