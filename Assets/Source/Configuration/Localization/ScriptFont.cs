using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BalloonParty.Configuration.Localization
{
    /// <summary>
    ///     A font for scripts the game's own fonts lack, under the id the tables' <c>@fonts</c> name it by, for every
    ///     font in the game or only for some of them (<see cref="Faces" />).
    /// </summary>
    [Serializable]
    internal sealed class ScriptFont
    {
        [Tooltip("The id a table's @fonts line names this font by.")]
        [SerializeField] private string _id;

        [Tooltip("A subset made by Tools/fonts/subset_fonts.py; its licence must allow bundling it in the game.")]
        [SerializeField] private Font _font;

        [Tooltip("The game fonts it draws scripts for, in their own fallback lists, ahead of the fonts that serve " +
                 "every face: Rounds Black takes a heavy rounded Han and Hangul. Empty: every font, through TMP's " +
                 "global fallback list.")]
        [SerializeField] private TMP_FontAsset[] _faces;

        public string Id => _id;
        public Font Font => _font;
        public IReadOnlyList<TMP_FontAsset> Faces => _faces ?? Array.Empty<TMP_FontAsset>();

        internal ScriptFont(string id, Font font, params TMP_FontAsset[] faces)
        {
            _id = id;
            _font = font;
            _faces = faces;
        }
    }
}
