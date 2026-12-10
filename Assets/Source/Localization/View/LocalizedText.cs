using System;
using TMPro;
using UniRx;
using UnityEngine;

namespace BalloonParty.Localization.View
{
    /// <summary>
    ///     The one component every TMP label in a scene or prefab carries, saying where its text comes from
    ///     (<see cref="LabelSource" />). A <see cref="LabelSource.Key" /> label shows its key's text from the string
    ///     tables, written when enabled and again on every language change; an empty key is left to each instance of
    ///     the prefab to set as an override. A <see cref="LabelSource.Code" /> label is written by a script from the
    ///     tables, and a <see cref="LabelSource.Verbatim" /> one holds no words (a number, a mark). Out of play the
    ///     authored English shows. Unless told not to, a worded label shrinks to fit its box (TMP auto-size, down to
    ///     <see cref="_minScale" /> of its authored size), so a long word in another language never spills or cuts.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    internal sealed class LocalizedText : MonoBehaviour
    {
        [Tooltip("Where the label's text comes from.")]
        [SerializeField] private LabelSource _source = LabelSource.Key;

        [Tooltip("The string-table key whose text this label shows (Key labels only; see LocalizationKeys).")]
        [SerializeField] private string _key;

        [Tooltip("Shrink the text to fit its box, rather than spill or cut, when a language's words run long. Off " +
                 "for a label whose size a script sets.")]
        [SerializeField] private bool _shrinkToFit = true;

        [Tooltip("The smallest the text shrinks to, as a share of its authored size.")]
        [SerializeField] [Range(0.3f, 1f)] private float _minScale = 0.6f;

        private TMP_Text _text;
        private IDisposable _subscription;

        private void Awake()
        {
            _text = GetComponent<TMP_Text>();
            if (_shrinkToFit && _source != LabelSource.Verbatim && !_text.enableAutoSizing)
            {
                var size = _text.fontSize;
                _text.fontSizeMax = size;
                _text.fontSizeMin = size * _minScale;
                _text.enableAutoSizing = true;
            }
        }

        private void OnEnable()
        {
            if (_source != LabelSource.Key || string.IsNullOrEmpty(_key))
            {
                return;
            }

            _subscription = LocalizerHost.Current
                .Where(localizer => localizer != null)
                .Select(localizer => localizer.Language.Select(_ => localizer))
                .Switch()
                .Subscribe(Write);
        }

        private void OnDisable()
        {
            _subscription?.Dispose();
            _subscription = null;
        }

        private void Write(ILocalizer localizer)
        {
            _text.text = localizer.Get(_key);
        }
    }
}
