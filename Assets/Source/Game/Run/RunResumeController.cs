using System;
using BalloonParty.Game.Health;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Shared.GameState;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     Takes the launch screen's Continue (<see cref="IRunResumeRequest" />) and resumes the saved run while
    ///     the launch screen is still up: stages it as a retry of its level that spends no retry, and resets the
    ///     run. A run saved on the game-over screen begins the level it was lost on again, as Try again there would: full
    ///     hearts, and the retry is spent; the launch screen has already asked for its ad (<see cref="IContinueGate" />).
    ///     Leaving the launch screen
    ///     any other way starts a new run, which drops the save. Back on the launch screen from a run (Quit, in the
    ///     settings menu or on the game-over screen), it puts the game back as boot shows it, the save kept
    ///     (<see cref="RunController.ReturnToLaunch" />), and takes the choice again: Continue resumes the save, and
    ///     the other way out goes on with the fresh run the return left. Restart level
    ///     (<see cref="ILevelRestart" />) resumes the save in play.
    /// </summary>
    internal sealed class RunResumeController : IStartable, ITickable, IDisposable, ILevelRestart
    {
        private readonly IRunResumeRequest _request;
        private readonly IRunResumeStaging _staging;
        private readonly IRunSave _save;
        private readonly RunController _runController;
        private readonly INavigation _navigation;
        private readonly IPlayerHealth _health;
        private readonly CompositeDisposable _subscriptions = new();

        private bool _resumed;
        private bool _leftLaunch;
        private bool _keepSave;
        private bool _returnPending;

        public RunResumeController(
            IRunResumeRequest request,
            IRunResumeStaging staging,
            IRunSave save,
            RunController runController,
            INavigation navigation,
            IPlayerHealth health)
        {
            _request = request;
            _staging = staging;
            _save = save;
            _runController = runController;
            _navigation = navigation;
            _health = health;
        }

        // The request first: one made before this scope finished loading must be seen before navigation is.
        public void Start()
        {
            _request.Pending.Where(pending => pending).Subscribe(_ => OnRequested()).AddTo(_subscriptions);
            _navigation.Current.Subscribe(OnNavigationChanged).AddTo(_subscriptions);
        }

        // A frame after the screen changes, not inside the navigation change: a second transition nested in the
        // first would reach the later subscribers out of order, and the launch screen's return is one they react
        // to (the game-over beat lets its camera go).
        public void Tick()
        {
            if (_returnPending && _navigation.Current.Value == NavigationState.Launch)
            {
                _returnPending = false;
                _runController.ReturnToLaunch();
            }
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
        }

        // The save is the level's start, written as it began, so resuming it begins the level again. The launch
        // screen's resume, but in play: the reset shows the game itself.
        public void RestartLevel()
        {
            if (!_save.TryLoad(out var snapshot) || snapshot.OnGameOver)
            {
                Log.Info("RunSave", "Restart level with no level start saved; starting a new run");
                _runController.RestartRun();
                return;
            }

            _staging.PrepareResume(snapshot);
            _runController.RestartRun();
        }

        private void OnRequested()
        {
            if (!_request.Consume())
            {
                return;
            }

            // Past the launch screen the board may already be out; the save stays for the next launch.
            if (_leftLaunch || _navigation.Current.Value != NavigationState.Launch)
            {
                Log.Warn("RunSave", "Continue arrived after the launch screen; the saved run is kept for next time");
                _keepSave = true;
                return;
            }

            if (!_save.TryLoad(out var snapshot))
            {
                Log.Warn("RunSave", "Continue pressed with no saved run; starting a new one");
                return;
            }

            // The resume resets the board too, so a return reset still to come would only undo it.
            _returnPending = false;
            if (snapshot.OnGameOver)
            {
                // Saved as spent: closing the app mid-level and continuing again plays on from this same retry.
                snapshot.SpendRetry(_health.Max);
                _save.Write(snapshot);
            }

            _staging.PrepareResume(snapshot);
            _runController.ResumeRun();
            _resumed = true;
        }

        private void OnNavigationChanged(NavigationState state)
        {
            if (state == NavigationState.Launch)
            {
                if (_leftLaunch)
                {
                    Rearm();
                }

                return;
            }

            if (_leftLaunch)
            {
                return;
            }

            _leftLaunch = true;
            _returnPending = false;
            if (_resumed)
            {
                return;
            }

            if (!_keepSave)
            {
                _save.Clear();
            }
        }

        private void Rearm()
        {
            _leftLaunch = false;
            _resumed = false;
            _keepSave = false;
            _returnPending = true;
        }
    }
}
