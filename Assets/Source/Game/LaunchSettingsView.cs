using System;
using BalloonParty.Shared.Quality;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The launch screen's settings menu: a slider for the sound effects' volume and one for the music's, a row of
    ///     graphics buttons (Auto, Low, Medium, High), over a backdrop that closes it. Wire each slider's On Value
    ///     Changed to <see cref="EffectsChanged" /> or <see cref="MusicChanged" />, each graphics button's On Click to
    ///     <see cref="ChooseQuality" /> with its <see cref="GraphicsQualityChoice" /> as a number, and Done's and the
    ///     backdrop's On Click to <see cref="Close" />. <see cref="LaunchSettingsController" /> opens it and keeps the
    ///     settings.
    /// </summary>
    public class LaunchSettingsView : MonoBehaviour, ILaunchSettingsView
    {
        [SerializeField] private Slider _effects;
        [SerializeField] private Slider _music;

        [Tooltip("Each graphics button's chosen look, in the order of GraphicsQualityChoice: shown on the chosen one.")]
        [SerializeField] private GameObject[] _qualityChosen = Array.Empty<GameObject>();

        [Tooltip("Over the graphics buttons; says what Auto gives this device.")]
        [SerializeField] private TMP_Text _qualityCaption;

        private readonly Subject<float> _effectsChanged = new();
        private readonly Subject<float> _musicChanged = new();
        private readonly Subject<GraphicsQualityChoice> _qualityPressed = new();
        private readonly Subject<Unit> _closed = new();

        IObservable<float> ILaunchSettingsView.EffectsChanged => _effectsChanged;

        IObservable<float> ILaunchSettingsView.MusicChanged => _musicChanged;

        IObservable<GraphicsQualityChoice> ILaunchSettingsView.QualityChosen => _qualityPressed;

        IObservable<Unit> ILaunchSettingsView.Closed => _closed;

        private void OnDestroy()
        {
            _effectsChanged.Dispose();
            _musicChanged.Dispose();
            _qualityPressed.Dispose();
            _closed.Dispose();
        }

        void ILaunchSettingsView.Show(float effects, float music)
        {
            _effects.SetValueWithoutNotify(effects);
            _music.SetValueWithoutNotify(music);
            gameObject.SetActive(true);
        }

        void ILaunchSettingsView.ShowQuality(GraphicsQualityChoice choice, GraphicsQuality detected)
        {
            for (var i = 0; i < _qualityChosen.Length; i++)
            {
                if (_qualityChosen[i] != null)
                {
                    _qualityChosen[i].SetActive(i == (int)choice);
                }
            }

            if (_qualityCaption != null)
            {
                _qualityCaption.text = $"Graphics (Auto: {detected})";
            }
        }

        void ILaunchSettingsView.Hide()
        {
            gameObject.SetActive(false);
        }

        public void EffectsChanged(float level)
        {
            _effectsChanged.OnNext(level);
        }

        public void MusicChanged(float level)
        {
            _musicChanged.OnNext(level);
        }

        public void ChooseQuality(int choice)
        {
            if (Enum.IsDefined(typeof(GraphicsQualityChoice), choice))
            {
                _qualityPressed.OnNext((GraphicsQualityChoice)choice);
            }
        }

        public void Close()
        {
            _closed.OnNext(Unit.Default);
        }
    }
}
