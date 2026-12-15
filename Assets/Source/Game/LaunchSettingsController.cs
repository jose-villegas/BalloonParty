using System;
using BalloonParty.Audio;
using BalloonParty.Haptics;
using BalloonParty.Shared.Quality;
using Shared.Localization;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The launch screen's settings menu. The Settings balloon, or its banner, opens it (<see cref="SettingsMenu" />:
    ///     the volumes and the graphics quality), unless the screen is already on its way into the game.
    /// </summary>
    internal sealed class LaunchSettingsController : IStartable, IDisposable
    {
        private readonly ILaunchChoiceView _choice;
        private readonly ISettingsMenuView _view;
        private readonly ILaunchAscent _ascent;
        private readonly SettingsMenu _menu;
        private readonly CompositeDisposable _subscriptions = new();

        public LaunchSettingsController(
            ILaunchChoiceView choice,
            ISettingsMenuView view,
            ILaunchAscent ascent,
            IAudioVolumes volumes,
            IVibrationSetting vibration,
            IGraphicsQualitySelection quality,
            ILanguageSelection language)
        {
            _choice = choice;
            _view = view;
            _ascent = ascent;
            _menu = new SettingsMenu(view, volumes, vibration, quality, language);
        }

        public void Start()
        {
            _view.Hide();
            _choice.SettingsPressed.Subscribe(_ => Open()).AddTo(_subscriptions);
            _view.Closed.Subscribe(_ => _menu.Close()).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            _menu.Dispose();
        }

        private void Open()
        {
            if (!_ascent.Triggered)
            {
                _menu.Open();
            }
        }
    }
}
