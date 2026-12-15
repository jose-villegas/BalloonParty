using System;
using System.Collections.Generic;
using BalloonParty.Localization;
using BalloonParty.Shared.Quality;
using BalloonParty.UI;
using Shared.Localization;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The settings menu: a slider for the sound effects' volume, one for the music's and one for the vibration's
    ///     strength (hidden where the device can't vibrate), a row of graphics buttons
    ///     (Auto, Low, Medium, High) and the language (its name for itself, or Auto and the language Auto gives), over a
    ///     backdrop that closes it. It floats in and away (<see cref="PopupFloat" />). Pressing the language opens a list over the menu of Auto and every language, each
    ///     in its own words and its own script's font, the choice marked and across the middle; the list scrolls and
    ///     settles a row across the middle, and a tap on a row picks it and closes the list, as a tap beside it does.
    ///     The game's has the run's actions too, Restart level and Quit. Wire each slider's On Value Changed to
    ///     <see cref="EffectsChanged" />, <see cref="MusicChanged" /> or <see cref="VibrationChanged" />, each graphics
    ///     button's On Click to
    ///     <see cref="ChooseQuality" /> with its <see cref="GraphicsQualityChoice" /> as a number, the language's to
    ///     <see cref="OpenLanguages" />, the list's backdrop's to <see cref="CloseLanguages" />, Restart level's to
    ///     <see cref="RestartLevel" />, Quit's to <see cref="Quit" />, and Done's and the backdrop's to
    ///     <see cref="Close" />. <see cref="LaunchSettingsController" /> and <see cref="GameSettingsController" /> open
    ///     it and keep the settings.
    /// </summary>
    public class SettingsMenuView : MonoBehaviour, ISettingsMenuView
    {
        [SerializeField] private PopupFloat _float;

        [SerializeField] private Slider _effects;
        [SerializeField] private Slider _music;
        [SerializeField] private Slider _vibration;

        [Tooltip("The vibration's caption and slider, hidden where the device can't vibrate.")]
        [SerializeField] private GameObject[] _vibrationParts = Array.Empty<GameObject>();

        [Tooltip("Each graphics button's chosen look, in the order of GraphicsQualityChoice: shown on the chosen one.")]
        [SerializeField] private GameObject[] _qualityChosen = Array.Empty<GameObject>();

        [Tooltip("Over the graphics buttons; says what Auto gives this device.")]
        [SerializeField] private TMP_Text _qualityCaption;

        [Tooltip("The language's labels: each writes the chosen language's name, or Auto and the device's.")]
        [SerializeField] private TMP_Text[] _languageLabels = Array.Empty<TMP_Text>();

        [Tooltip("The list of languages over the menu, hidden until the language is pressed.")]
        [SerializeField] private GameObject _languageList;

        [SerializeField] private CarouselSnap _languageCarousel;

        [Tooltip("The list's row, hidden, copied for each choice: Auto, then each language.")]
        [SerializeField] private LanguageOptionView _languageOption;

        [Inject] private ILocalizer _localizer;
        [Inject] private IScriptFonts _scriptFonts;
        [Inject] private IObjectResolver _resolver;

        private readonly Subject<float> _effectsChanged = new();
        private readonly Subject<float> _musicChanged = new();
        private readonly Subject<float> _vibrationChanged = new();
        private readonly Subject<GraphicsQualityChoice> _qualityPressed = new();
        private readonly Subject<int> _languagePicked = new();
        private readonly Subject<Unit> _restartPressed = new();
        private readonly Subject<Unit> _quitPressed = new();
        private readonly Subject<Unit> _closed = new();
        private readonly List<LanguageOptionView> _languageOptions = new();
        private readonly CompositeDisposable _optionPresses = new();

        private int _chosenLanguage;

        IObservable<float> ISettingsMenuView.EffectsChanged => _effectsChanged;

        IObservable<float> ISettingsMenuView.MusicChanged => _musicChanged;

        IObservable<float> ISettingsMenuView.VibrationChanged => _vibrationChanged;

        IObservable<GraphicsQualityChoice> ISettingsMenuView.QualityChosen => _qualityPressed;

        IObservable<int> ISettingsMenuView.LanguagePicked => _languagePicked;

        IObservable<Unit> ISettingsMenuView.RestartPressed => _restartPressed;

        IObservable<Unit> ISettingsMenuView.QuitPressed => _quitPressed;

        IObservable<Unit> ISettingsMenuView.Closed => _closed;

        private void OnDestroy()
        {
            _optionPresses.Dispose();
            _effectsChanged.Dispose();
            _musicChanged.Dispose();
            _vibrationChanged.Dispose();
            _qualityPressed.Dispose();
            _languagePicked.Dispose();
            _restartPressed.Dispose();
            _quitPressed.Dispose();
            _closed.Dispose();
        }

        void ISettingsMenuView.Show(float effects, float music)
        {
            _effects.SetValueWithoutNotify(effects);
            _music.SetValueWithoutNotify(music);
            gameObject.SetActive(true);
            _float.Enter();
        }

        void ISettingsMenuView.ShowVibration(float level, bool supported)
        {
            if (_vibration != null)
            {
                _vibration.SetValueWithoutNotify(level);
            }

            foreach (var part in _vibrationParts)
            {
                if (part != null)
                {
                    part.SetActive(supported);
                }
            }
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

        void ISettingsMenuView.ShowLanguages(IReadOnlyList<Language> languages, Language choice, Language detected)
        {
            var auto = _localizer.Format(LocalizationKeys.Settings.LanguageAuto, LocalizationArgs.Language,
                detected.Name);
            foreach (var label in _languageLabels)
            {
                if (label != null)
                {
                    label.text = choice != null ? choice.Name : auto;
                }
            }

            if (_languageOption == null)
            {
                return;
            }

            // Auto's row is in the current language, drawn as the menu is; each language's in its own script's font.
            _chosenLanguage = 0;
            Option(0).Show(auto, null, choice == null);
            for (var i = 0; i < languages.Count; i++)
            {
                var chosen = languages[i] == choice;
                var option = Option(i + 1);
                option.Show(languages[i].Name, _scriptFonts?.FontOf(languages[i], option.OwnFont), chosen);
                if (chosen)
                {
                    _chosenLanguage = i + 1;
                }
            }

            for (var i = languages.Count + 1; i < _languageOptions.Count; i++)
            {
                _languageOptions[i].gameObject.SetActive(false);
            }
        }

        void ISettingsMenuView.Hide()
        {
            CloseLanguages();
            if (gameObject.activeSelf)
            {
                _float.Leave(() => gameObject.SetActive(false));
            }
        }

        public void EffectsChanged(float level)
        {
            _effectsChanged.OnNext(level);
        }

        public void MusicChanged(float level)
        {
            _musicChanged.OnNext(level);
        }

        public void VibrationChanged(float level)
        {
            _vibrationChanged.OnNext(level);
        }

        public void ChooseQuality(int choice)
        {
            if (Enum.IsDefined(typeof(GraphicsQualityChoice), choice))
            {
                _qualityPressed.OnNext((GraphicsQualityChoice)choice);
            }
        }

        /// <summary>Opens the language list with the choice across its middle.</summary>
        public void OpenLanguages()
        {
            if (_languageList == null)
            {
                return;
            }

            _languageList.SetActive(true);
            if (_languageCarousel != null)
            {
                _languageCarousel.Centre(_chosenLanguage);
            }
        }

        public void CloseLanguages()
        {
            if (_languageList != null)
            {
                _languageList.SetActive(false);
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

        // The list's rows, copied from the template as the list first needs them: as many as there are languages.
        private LanguageOptionView Option(int row)
        {
            while (_languageOptions.Count <= row)
            {
                var index = _languageOptions.Count;
                var option = Instantiate(_languageOption, _languageOption.transform.parent);
                option.name = _languageOption.name + " " + index;
                // A copy doesn't keep what was injected into the template: its press sound's player.
                _resolver.InjectGameObject(option.gameObject);
                option.Pressed.Subscribe(_ => Pick(index)).AddTo(_optionPresses);
                _languageOptions.Add(option);
            }

            var shown = _languageOptions[row];
            shown.gameObject.SetActive(true);
            return shown;
        }

        private void Pick(int row)
        {
            _languagePicked.OnNext(row);
            CloseLanguages();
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
