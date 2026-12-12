using System;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonParty.Game
{
    /// <summary>
    ///     One row of the settings menu's language list: Auto, or a language in its own words, drawn in its own script's
    ///     font, with the chosen look over it when it is the player's choice. <see cref="SettingsMenuView" /> copies a
    ///     template row for each choice.
    /// </summary>
    public class LanguageOptionView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _label;

        [Tooltip("Shown over the row when it is the choice; its label is written too.")]
        [SerializeField] private GameObject _chosen;

        [SerializeField] private TMP_Text _chosenLabel;

        private Face _labelFace;
        private Face _chosenFace;

        internal IObservable<Unit> Pressed => _button.OnClickAsObservable();

        /// <summary>The row's own font, whatever script font it shows now: the face a script font is picked for.</summary>
        internal TMP_FontAsset OwnFont => _labelFace.Font != null ? _labelFace.Font : _label != null ? _label.font : null;

        /// <summary>Writes the row. A null font leaves the row's own; a script font keeps the row's look on it.</summary>
        internal void Show(string text, TMP_FontAsset font, bool chosen)
        {
            Write(_label, ref _labelFace, text, font);
            Write(_chosenLabel, ref _chosenFace, text, font);
            _chosen.SetActive(chosen);
        }

        // A script font takes the label's own material's look (colour, outline) the way TMP gives it to a fallback
        // font, so a row in Korean is styled as one in English.
        private static void Write(TMP_Text label, ref Face face, string text, TMP_FontAsset font)
        {
            if (label == null)
            {
                return;
            }

            if (face.Font == null)
            {
                face = new Face(label.font, label.fontSharedMaterial, label.font);
            }

            var wanted = font != null ? font : face.Font;
            if (wanted != face.Shown)
            {
                label.font = wanted;
                label.fontSharedMaterial = font != null
                    ? TMP_MaterialManager.GetFallbackMaterial(face.Material, font.material)
                    : face.Material;
                face = new Face(face.Font, face.Material, wanted);
            }

            label.text = text;
        }

        // A label's own font and material, and the font it shows now.
        private readonly struct Face
        {
            internal readonly TMP_FontAsset Font;
            internal readonly Material Material;
            internal readonly TMP_FontAsset Shown;

            internal Face(TMP_FontAsset font, Material material, TMP_FontAsset shown)
            {
                Font = font;
                Material = material;
                Shown = shown;
            }
        }
    }
}
