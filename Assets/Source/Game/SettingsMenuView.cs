using System;
using BalloonParty.Localization;
using BalloonParty.Shared.Quality;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The settings menu: a slider for the sound effects' volume and one for the music's, a row of graphics buttons
    ///     (Auto, Low, Medium, High) and a language stepper (the language in its own name between a back and a forward
    ///     arrow, Auto first), over a backdrop that closes it. The game's has the run's actions too, Restart level and
    ///     Quit. Wire each slider's On Value Changed to <see cref="EffectsChanged" /> or <see cref="MusicChanged" />,
    ///     each graphics button's On Click to <see cref="ChooseQuality" /> with its <see cref="GraphicsQualityChoice" />
    ///     as a number, the stepper's arrows to <see cref="StepLanguage" /> with -1 or 1 (and the name itself with 1),
    ///     Restart level's to <see cref="RestartLevel" />, Quit's to <see cref="Quit" />, and Done's and the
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

        [Tooltip("The language stepper's labels: each writes the chosen language's name, or Auto and the device's.")]
        [SerializeField] private TMP_Text[] _languageLabels = Array.Empty<TMP_Text>();

        [Inject] private ILocalizer _localizer;

        private readonly Subject<float> _effectsChanged = new();
        private readonly Subject<float> _musicChanged = new();
        private readonly Subject<GraphicsQualityChoice> _qualityPressed = new();
        private readonly Subject<int> _languageStepped = new();
        private readonly Subject<Unit> _restartPressed = new();
        private readonly Subject<Unit> _quitPressed = new();
        private readonly Subject<Unit> _closed = new();

        IObservable<float> ISettingsMenuView.EffectsChanged => _effectsChanged;

        IObservable<float> ISettingsMenuView.MusicChanged => _musicChanged;

        IObservable<GraphicsQualityChoice> ISettingsMenuView.QualityChosen => _qualityPressed;

        IObservable<int> ISettingsMenuView.LanguageStepped => _languageStepped;

        IObservable<Unit> ISettingsMenuView.RestartPressed => _restartPressed;

        IObservable<Unit> ISettingsMenuView.QuitPressed => _quitPressed;

        IObservable<Unit> ISettingsMenuView.Closed => _closed;

        private void OnDestroy()
        {
            _effectsChanged.Dispose();
            _musicChanged.Dispose();
            _qualityPressed.Dispose();
            _languageStepped.Dispose();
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
            MarkChosen(_qualityChosen, (int)choice);
            if (_qualityCaption != null)
            {
                _qualityCaption.text = _localizer.Format(LocalizationKeys.Settings.GraphicsAuto,
                    LocalizationArgs.Quality, _localizer.Get(LocalizationKeys.Settings.Quality(detected)));
            }
        }

        void ISettingsMenuView.ShowLanguage(Language choice, Language detected)
        {
            var text = choice != null
                ? choice.Name
                : _localizer.Format(LocalizationKeys.Settings.LanguageAuto, LocalizationArgs.Language, detected.Name);
            foreach (var label in _languageLabels)
            {
                if (label != null)
                {
                    label.text = text;
                }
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

        /// <summary>The language stepper: -1 back, 1 forward, round the list from Auto.</summary>
        public void StepLanguage(int step)
        {
            _languageStepped.OnNext(Math.Sign(step));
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

        private static void MarkChosen(GameObject[] chosenLooks, int chosen)
        {
            for (var i = 0; i < chosenLooks.Length; i++)
            {
                if (chosenLooks[i] != null)
                {
                    chosenLooks[i].SetActive(i == chosen);
                }
            }
        }
    }
}
