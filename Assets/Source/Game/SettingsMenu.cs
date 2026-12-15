using System;
using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using BalloonParty.Haptics;
using BalloonParty.Shared.Quality;
using Shared.Localization;
using UniRx;
using UnityEngine;

namespace BalloonParty.Game
{
    /// <summary>
    ///     What every settings menu does with its settings, for the launch screen's controller and the game's: opens
    ///     with the player's volumes and vibration on the sliders and their graphics and language choices marked, sets a
    ///     volume on every slider move (<see cref="IAudioVolumes" />, which the mixer follows), ticking at each tenth, the vibration's strength
    ///     on its slider's, with a pulse at the new strength (<see cref="IVibrationSetting" />), the quality on every graphics
    ///     button (<see cref="IGraphicsQualitySelection" />) and the language on a pick from the language list
    ///     (<see cref="ILanguageSelection" />, which rewrites the text at once; Auto, then each language in the tables'
    ///     order), and keeps them all on the device as it closes.
    /// </summary>
    internal sealed class SettingsMenu : IDisposable
    {
        private const float NotchesPerSlider = 10f;

        private readonly ISettingsMenuView _view;
        private readonly IAudioVolumes _volumes;
        private readonly IVibrationSetting _vibration;
        private readonly IGraphicsQualitySelection _quality;
        private readonly ILanguageSelection _language;
        private readonly CompositeDisposable _subscriptions = new();

        internal SettingsMenu(ISettingsMenuView view, IAudioVolumes volumes, IVibrationSetting vibration,
            IGraphicsQualitySelection quality, ILanguageSelection language)
        {
            _view = view;
            _volumes = volumes;
            _vibration = vibration;
            _quality = quality;
            _language = language;
            _view.EffectsChanged.Subscribe(level => SetVolume(AudioVolume.Effects, level)).AddTo(_subscriptions);
            _view.MusicChanged.Subscribe(level => SetVolume(AudioVolume.Music, level)).AddTo(_subscriptions);
            _view.VibrationChanged.Subscribe(Vibrate).AddTo(_subscriptions);
            _view.QualityChosen.Subscribe(Choose).AddTo(_subscriptions);
            _view.LanguagePicked.Subscribe(Pick).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
        }

        internal void Open()
        {
            _view.Show(_volumes.Of(AudioVolume.Effects).Value, _volumes.Of(AudioVolume.Music).Value);
            _view.ShowVibration(_vibration.Level.Value, _vibration.Supported);
            _view.ShowQuality(_quality.Choice, _quality.Detected);
            ShowLanguages();
        }

        internal void Close()
        {
            _volumes.Save();
            _vibration.Save();
            _quality.Save();
            _language.Save();
            _view.Hide();
        }

        private void SetVolume(AudioVolume volume, float level)
        {
            var before = _volumes.Of(volume).Value;
            _volumes.Set(volume, level);
            if (Mathf.RoundToInt(before * NotchesPerSlider) != Mathf.RoundToInt(level * NotchesPerSlider))
            {
                _vibration.Notch();
            }
        }

        private void Vibrate(float level)
        {
            _vibration.Set(level);
            _vibration.Preview();
        }

        private void Choose(GraphicsQualityChoice choice)
        {
            _quality.Choose(choice);
            _view.ShowQuality(choice, _quality.Detected);
        }

        // The list is Auto, then each language: row 0 is Auto, i + 1 the i-th language. The captions and Auto's row
        // are written from the tables, so they are written again in the new language.
        private void Pick(int row)
        {
            var languages = _language.Languages;
            if (row < 0 || row > languages.Count)
            {
                return;
            }

            _language.Choose(row == 0 ? null : languages[row - 1]);
            ShowLanguages();
            _view.ShowQuality(_quality.Choice, _quality.Detected);
        }

        private void ShowLanguages()
        {
            _view.ShowLanguages(_language.Languages, _language.Choice, _language.Detected);
        }
    }
}
