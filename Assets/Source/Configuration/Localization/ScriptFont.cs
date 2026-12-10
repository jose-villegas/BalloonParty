using System;
using UnityEngine;

namespace BalloonParty.Configuration.Localization
{
    /// <summary>A font for scripts the game's own fonts lack, under the id the tables' <c>@fonts</c> name it by.</summary>
    [Serializable]
    internal sealed class ScriptFont
    {
        [Tooltip("The id a table's @fonts line names this font by.")]
        [SerializeField] private string _id;

        [Tooltip("A subset made by Tools/fonts/subset_fonts.py; its licence must allow bundling it in the game.")]
        [SerializeField] private Font _font;

        public string Id => _id;
        public Font Font => _font;

        internal ScriptFont(string id, Font font)
        {
            _id = id;
            _font = font;
        }
    }
}
