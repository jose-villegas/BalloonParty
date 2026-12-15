using System;
using BalloonParty.Audio;
using BalloonParty.Haptics;
using BalloonParty.Game.Run;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Pause;
using BalloonParty.Shared.Quality;
using Shared.Localization;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The settings menu in play. The cog on the score bar opens it (<see cref="SettingsMenu" />: the volumes
    ///     and the graphics quality, with the run's actions under them) while the game is in play: not over a
    ///     level's end, a cinematic other than a heart drain, or any other pause. A heart drain is play, and losing
    ///     hearts is when a player most wants to stop. Open, it pauses the game and holds the world still; closing
    ///     it lets go of both. Restart level begins the level again as it began (<see cref="ILevelRestart" />).
    ///     Quit leaves the run for the launch screen (<see cref="ILaunchReturn" />), still paused behind it, until
    ///     the return to the launch screen puts the game back as it is at boot, which lets go of every pause;
    ///     Continue there begins the level again.
    /// </summary>
    internal sealed class GameSettingsController : IStartable, IDisposable
    {
        private readonly ISettingsButtonView _button;
        private readonly ISettingsMenuView _view;
        private readonly INavigation _navigation;
        private readonly ICinematicState _cinematic;
        private readonly PauseService _pause;
        private readonly ITimeScaleClaims _timeScale;
        private readonly ILevelRestart _levelRestart;
        private readonly ILaunchReturn _launchReturn;
        private readonly SettingsMenu _menu;
        private readonly CompositeDisposable _subscriptions = new();

        private bool _open;

        public GameSettingsController(
            ISettingsButtonView button,
            ISettingsMenuView view,
            IAudioVolumes volumes,
            IVibrationSetting vibration,
            IGraphicsQualitySelection quality,
            ILanguageSelection language,
            INavigation navigation,
            ICinematicState cinematic,
            PauseService pause,
            ITimeScaleClaims timeScale,
            ILevelRestart levelRestart,
            ILaunchReturn launchReturn)
        {
            _button = button;
            _view = view;
            _navigation = navigation;
            _cinematic = cinematic;
            _pause = pause;
            _timeScale = timeScale;
            _levelRestart = levelRestart;
            _launchReturn = launchReturn;
            _menu = new SettingsMenu(view, volumes, vibration, quality, language);
        }

        public void Start()
        {
            _view.Hide();
            _button.Pressed.Subscribe(_ => Open()).AddTo(_subscriptions);
            _view.Closed.Subscribe(_ => Close()).AddTo(_subscriptions);
            _view.RestartPressed.Subscribe(_ => RestartLevel()).AddTo(_subscriptions);
            _view.QuitPressed.Subscribe(_ => Quit()).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            _menu.Dispose();
        }

        private void Open()
        {
            if (_open
                || _navigation.Current.Value != NavigationState.Game
                || (_cinematic.IsPlaying && !IsHeartDrain(_cinematic.Current))
                || _pause.IsAnyPaused.Value)
            {
                return;
            }

            _open = true;
            _pause.Pause(PauseSource.Menu);
            _timeScale.Claim(TimeScaleSource.Menu, 0f);
            _menu.Open();
        }

        private void Close()
        {
            if (!_open)
            {
                return;
            }

            CloseMenu();
            _pause.Resume(PauseSource.Menu);
        }

        private void RestartLevel()
        {
            if (!_open)
            {
                return;
            }

            Close();
            _levelRestart.RestartLevel();
        }

        // The pause stays: the run left behind waits under the launch screen, and must not play on there. The
        // time is let go, as the launch screen runs on it. Should the launch screen fail to load, play goes on.
        private void Quit()
        {
            if (!_open)
            {
                return;
            }

            CloseMenu();
            if (_launchReturn.Return())
            {
                _navigation.TransitionTo(NavigationState.Launch);
                return;
            }

            _pause.Resume(PauseSource.Menu);
        }

        private static bool IsHeartDrain(CinematicState state)
        {
            return state == CinematicState.HeartDrain || state == CinematicState.HeartDrainRestore;
        }

        private void CloseMenu()
        {
            _menu.Close();
            _open = false;
            _timeScale.Release(TimeScaleSource.Menu);
        }
    }
}
