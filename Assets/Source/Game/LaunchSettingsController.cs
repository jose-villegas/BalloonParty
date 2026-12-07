using System;
using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The launch screen's settings menu. The Settings balloon, or its banner, opens it with the player's volumes
    ///     on its sliders, unless the screen is already on its way into the game. A slider's move sets its volume at
    ///     once (<see cref="IAudioVolumes" />, which the mixer follows); closing the menu keeps the volumes on the
    ///     device.
    /// </summary>
    internal sealed class LaunchSettingsController : IStartable, IDisposable
    {
        private readonly ILaunchChoiceView _choice;
        private readonly ILaunchSettingsView _view;
        private readonly ILaunchAscent _ascent;
        private readonly IAudioVolumes _volumes;
        private readonly CompositeDisposable _subscriptions = new();

        public LaunchSettingsController(
            ILaunchChoiceView choice,
            ILaunchSettingsView view,
            ILaunchAscent ascent,
            IAudioVolumes volumes)
        {
            _choice = choice;
            _view = view;
            _ascent = ascent;
            _volumes = volumes;
        }

        public void Start()
        {
            _view.Hide();
            _choice.SettingsPressed.Subscribe(_ => Open()).AddTo(_subscriptions);
            _view.EffectsChanged.Subscribe(level => _volumes.Set(AudioVolume.Effects, level)).AddTo(_subscriptions);
            _view.MusicChanged.Subscribe(level => _volumes.Set(AudioVolume.Music, level)).AddTo(_subscriptions);
            _view.Closed.Subscribe(_ => Close()).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
        }

        private void Open()
        {
            if (_ascent.Triggered)
            {
                return;
            }

            _view.Show(_volumes.Of(AudioVolume.Effects).Value, _volumes.Of(AudioVolume.Music).Value);
        }

        private void Close()
        {
            _volumes.Save();
            _view.Hide();
        }
    }
}
