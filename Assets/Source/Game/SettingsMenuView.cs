using System;
using BalloonParty.Shared.Quality;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The settings menu: a slider for the sound effects' volume and one for the music's, a row of graphics buttons
    ///     (Auto, Low, Medium, High), over a backdrop that closes it. The game's has the run's actions too, Restart level
    ///     and Quit. Wire each slider's On Value Changed to <see cref="EffectsChanged" /> or <see cref="MusicChanged" />,
    ///     each graphics button's On Click to <see cref="ChooseQuality" /> with its <see cref="GraphicsQualityChoice" />
    ///     as a number, Restart level's to <see cref="RestartLevel" />, Quit's to <see cref="Quit" />, and Done's and the
    ///     backdrop's to <see cref="Close" />. <see cref="LaunchSettingsController" /> and
    ///     <see cref="GameSettingsController" /> open it and keep the settings.
    /// </summary>
    public class SettingsMenuView : MonoBehaviour, ISettingsMenuView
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
        private readonly Subject<Unit> _restartPressed = new();
        private readonly Subject<Unit> _quitPressed = new();
        private readonly Subject<Unit> _closed = new();

        IObservable<float> ISettingsMenuView.EffectsChanged => _effectsChanged;

        IObservable<float> ISettingsMenuView.MusicChanged => _musicChanged;

        IObservable<GraphicsQualityChoice> ISettingsMenuView.QualityChosen => _qualityPressed;

        IObservable<Unit> ISettingsMenuView.RestartPressed => _restartPressed;

        IObservable<Unit> ISettingsMenuView.QuitPressed => _quitPressed;

        IObservable<Unit> ISettingsMenuView.Closed => _closed;

        private void OnDestroy()
        {
            _effectsChanged.Dispose();
            _musicChanged.Dispose();
            _qualityPressed.Dispose();
            _restartPressed.Dispose();
            _quitPressed.Dispose();
            _closed.Dispose();
        }

        void ISettingsMenuView.Show(float effects, float music)
        {
            _effects.SetValueWithoutNotify(effects);
            _music.SetValueWithoutNotify(music);
            gameObject.SetActive(true);
        }

        void ISettingsMenuView.ShowQuality(GraphicsQualityChoice choice, GraphicsQuality detected)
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

        void ISettingsMenuView.Hide()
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

        public void RestartLevel()
        {
            _restartPressed.OnNext(Unit.Default);
        }

        public void Quit()
        {
            _quitPressed.OnNext(Unit.Default);
        }

        public void Close()
        {
            _closed.OnNext(Unit.Default);
        }
    }
}
