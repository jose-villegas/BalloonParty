using System;
using BalloonParty.Audio;
using BalloonParty.Haptics;
using BalloonParty.Game.Run;
using BalloonParty.Shared;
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
    ///     and the graphics quality, with the run's actions under them) at any time the game shows: in play, over a
    ///     level-up, a card reveal or a loss. Open, it pauses the game and holds the world still, and the
    ///     ceremonies with it (<see cref="UnscaledClock" />); closing it lets go of both. Restart level begins the
    ///     level again as it began (<see cref="ILevelRestart" />). Quit leaves the run for the launch screen
    ///     (<see cref="ILaunchReturn" />), still paused behind it, until the return to the launch screen puts the
    ///     game back as it is at boot, which lets go of every pause; Continue there begins the level again. Both
    ///     reset the run, which a level's end or a loss must not have happen under it while it swaps the board:
    ///     asked for then, they wait for it to finish.
    /// </summary>
    internal sealed class GameSettingsController : IStartable, ITickable, IDisposable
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
        private RunExit _waiting;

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

        // A Restart level or Quit that waited for a level's end or a loss to finish.
        public void Tick()
        {
            if (_waiting == RunExit.None || _open)
            {
                return;
            }

            if (!StillApplies(_waiting))
            {
                _waiting = RunExit.None;
                return;
            }

            if (CanReset())
            {
                var exit = _waiting;
                _waiting = RunExit.None;
                Leave(exit);
            }
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
            _menu.Dispose();
        }

        // Opening it again takes back a Restart level or Quit still waiting.
        private void Open()
        {
            if (_open || _navigation.Current.Value == NavigationState.Launch)
            {
                return;
            }

            _open = true;
            _waiting = RunExit.None;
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

            _menu.Close();
            _open = false;
            _timeScale.Release(TimeScaleSource.Menu);
            _pause.Resume(PauseSource.Menu);
        }

        private void RestartLevel()
        {
            Exit(RunExit.RestartLevel);
        }

        private void Quit()
        {
            Exit(RunExit.Quit);
        }

        private void Exit(RunExit exit)
        {
            if (!_open)
            {
                return;
            }

            Close();
            if (CanReset() && StillApplies(exit))
            {
                Leave(exit);
                return;
            }

            _waiting = exit;
        }

        private void Leave(RunExit exit)
        {
            if (exit == RunExit.RestartLevel)
            {
                _levelRestart.RestartLevel();
                return;
            }

            // The run left behind waits under the launch screen, and must not play on there. The time isn't held,
            // as the launch screen runs on it. Should the launch screen fail to load, play goes on.
            _pause.Pause(PauseSource.Menu);
            if (_launchReturn.Return())
            {
                _navigation.TransitionTo(NavigationState.Launch);
                return;
            }

            _pause.Resume(PauseSource.Menu);
        }

        // A lost level is begun again from the game-over screen, where the retry is counted.
        private bool StillApplies(RunExit exit)
        {
            var state = _navigation.Current.Value;
            return state != NavigationState.Launch
                   && (exit != RunExit.RestartLevel || state != NavigationState.GameOver);
        }

        // In play, with nothing swapping the board or holding the camera; a heart drain and a card reveal stop at
        // the reset. Or on the game-over screen, whose beat the launch screen's return lets go of.
        private bool CanReset()
        {
            if (_cinematic.IsPlaying && !IsHeartDrain(_cinematic.Current))
            {
                return false;
            }

            var state = _navigation.Current.Value;
            return state == NavigationState.GameOver
                   || (state == NavigationState.Game
                       && !_pause.IsPaused(PauseSource.LevelUp)
                       && !_pause.IsPaused(PauseSource.LevelTransition)
                       && !_pause.IsPaused(PauseSource.Cinematic));
        }

        private static bool IsHeartDrain(CinematicState state)
        {
            return state == CinematicState.HeartDrain || state == CinematicState.HeartDrainRestore;
        }

        private enum RunExit
        {
            None,
            RestartLevel,
            Quit
        }
    }
}
