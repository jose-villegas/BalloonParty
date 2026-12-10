using System;
using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using BalloonParty.Localization;
using BalloonParty.Shared.Quality;
using UniRx;

namespace BalloonParty.Game
{
    /// <summary>
    ///     What every settings menu does with its settings, for the launch screen's controller and the game's: opens
    ///     with the player's volumes on the sliders and their graphics and language choices marked, sets a volume on
    ///     every slider move (<see cref="IAudioVolumes" />, which the mixer follows), the quality on every graphics
    ///     button (<see cref="IGraphicsQualitySelection" />) and the language on every step of the language stepper
    ///     (<see cref="ILanguageSelection" />, which rewrites the text at once; Auto, then each language in the tables'
    ///     order, round again), and keeps them all on the device as it closes.
    /// </summary>
    internal sealed class SettingsMenu : IDisposable
    {
        private readonly ISettingsMenuView _view;
        private readonly IAudioVolumes _volumes;
        private readonly IGraphicsQualitySelection _quality;
        private readonly ILanguageSelection _language;
        private readonly CompositeDisposable _subscriptions = new();

        internal SettingsMenu(ISettingsMenuView view, IAudioVolumes volumes, IGraphicsQualitySelection quality,
            ILanguageSelection language)
        {
            _view = view;
            _volumes = volumes;
            _quality = quality;
            _language = language;
            _view.EffectsChanged.Subscribe(level => _volumes.Set(AudioVolume.Effects, level)).AddTo(_subscriptions);
            _view.MusicChanged.Subscribe(level => _volumes.Set(AudioVolume.Music, level)).AddTo(_subscriptions);
            _view.QualityChosen.Subscribe(Choose).AddTo(_subscriptions);
            _view.LanguageStepped.Subscribe(Step).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
        }

        internal void Open()
        {
            _view.Show(_volumes.Of(AudioVolume.Effects).Value, _volumes.Of(AudioVolume.Music).Value);
            _view.ShowQuality(_quality.Choice, _quality.Detected);
            _view.ShowLanguage(_language.Choice, _language.Detected);
        }

        internal void Close()
        {
            _volumes.Save();
            _quality.Save();
            _language.Save();
            _view.Hide();
        }

        private void Choose(GraphicsQualityChoice choice)
        {
            _quality.Choose(choice);
            _view.ShowQuality(choice, _quality.Detected);
        }

        // The captions are written from the tables, so they are written again in the new language.
        private void Step(int step)
        {
            // Auto sits before the first language: index 0 is Auto, i + 1 the i-th language.
            var languages = _language.Languages;
            var count = languages.Count + 1;
            var index = _language.Choice == null ? 0 : IndexOf(languages, _language.Choice) + 1;
            index = ((index + step) % count + count) % count;
            var choice = index == 0 ? null : languages[index - 1];
            _language.Choose(choice);
            _view.ShowLanguage(choice, _language.Detected);
            _view.ShowQuality(_quality.Choice, _quality.Detected);
        }

        private static int IndexOf(IReadOnlyList<Language> languages, Language language)
        {
            for (var i = 0; i < languages.Count; i++)
            {
                if (languages[i] == language)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
