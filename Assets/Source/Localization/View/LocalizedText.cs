using System;
using TMPro;
using UniRx;
using UnityEngine;

namespace BalloonParty.Localization.View
{
    /// <summary>
    ///     A fixed label's text from the string tables: writes <see cref="_key" />'s text into the TMP text beside it when
    ///     enabled, and again whenever the language changes. Out of play (no app scope) the authored text stays, so the
    ///     label reads in English in the Editor. An empty key leaves the text alone, for a label in a prefab whose
    ///     instances each set their key as an override.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    internal sealed class LocalizedText : MonoBehaviour
    {
        [Tooltip("The string-table key whose text this label shows.")]
        [SerializeField] private string _key;

        private TMP_Text _text;
        private IDisposable _subscription;

        private void Awake()
        {
            _text = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            if (string.IsNullOrEmpty(_key))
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
