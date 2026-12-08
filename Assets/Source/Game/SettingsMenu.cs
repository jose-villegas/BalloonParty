using System;
using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using BalloonParty.Shared.Quality;
using UniRx;

namespace BalloonParty.Game
{
    /// <summary>
    ///     What every settings menu does with its settings, for the launch screen's controller and the game's: opens
    ///     with the player's volumes on the sliders and their graphics choice marked, sets a volume on every slider move
    ///     (<see cref="IAudioVolumes" />, which the mixer follows) and the quality on every graphics button
    ///     (<see cref="IGraphicsQualitySelection" />), and keeps both on the device as it closes.
    /// </summary>
    internal sealed class SettingsMenu : IDisposable
    {
        private readonly ISettingsMenuView _view;
        private readonly IAudioVolumes _volumes;
        private readonly IGraphicsQualitySelection _quality;
        private readonly CompositeDisposable _subscriptions = new();

        internal SettingsMenu(ISettingsMenuView view, IAudioVolumes volumes, IGraphicsQualitySelection quality)
        {
            _view = view;
            _volumes = volumes;
            _quality = quality;
            _view.EffectsChanged.Subscribe(level => _volumes.Set(AudioVolume.Effects, level)).AddTo(_subscriptions);
            _view.MusicChanged.Subscribe(level => _volumes.Set(AudioVolume.Music, level)).AddTo(_subscriptions);
            _view.QualityChosen.Subscribe(Choose).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
        }

        internal void Open()
        {
            _view.Show(_volumes.Of(AudioVolume.Effects).Value, _volumes.Of(AudioVolume.Music).Value);
            _view.ShowQuality(_quality.Choice, _quality.Detected);
        }

        internal void Close()
        {
            _volumes.Save();
            _quality.Save();
            _view.Hide();
        }

        private void Choose(GraphicsQualityChoice choice)
        {
            _quality.Choose(choice);
            _view.ShowQuality(choice, _quality.Detected);
        }
    }
}
