using System;
using System.Collections.Generic;
using System.Linq;
using BalloonParty.Game.Level;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Messages;
using MessagePipe;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     Owns the run lifecycle — a loss is suppressed unless in <see cref="NavigationState.Game"/> with no loss-blocking cinematic playing, so GameOver and the level-up cinematic never overlap.
    /// </summary>
    internal class RunController : IStartable, IDisposable
    {
        private readonly ICinematicState _cinematic;
        private readonly ISubscriber<EndRunRequestedMessage> _endRunSubscriber;
        private readonly IPublisher<GameOverMessage> _gameOverPublisher;
        private readonly IPublisher<RunResetMessage> _resetPublisher;
        private readonly INavigation _navigation;
        private readonly IReadOnlyList<IRunResettable> _resettables;
        private readonly IRunMeta _runMeta;
        private readonly IRunScore _score;
        private readonly ILevelProgress _levelProgress;

        private IDisposable _subscription;
        private IDisposable _navSubscription;
        private bool _lossPending;
        private bool _gameShown;
        private int _generation = 1;

        public RunController(
            INavigation navigation,
            ICinematicState cinematic,
            IRunMeta runMeta,
            IRunScore score,
            ILevelProgress levelProgress,
            IPublisher<GameOverMessage> gameOverPublisher,
            IPublisher<RunResetMessage> resetPublisher,
            ISubscriber<EndRunRequestedMessage> endRunSubscriber,
            IEnumerable<IRunResettable> resettables)
        {
            _navigation = navigation;
            _cinematic = cinematic;
            _runMeta = runMeta;
            _score = score;
            _levelProgress = levelProgress;
            _gameOverPublisher = gameOverPublisher;
            _resetPublisher = resetPublisher;
            _endRunSubscriber = endRunSubscriber;
            _resettables = resettables.OrderBy(r => r.ResetOrder).ToArray();
        }

        public void Start()
        {
            _subscription = _endRunSubscriber.Subscribe(_ => EndRun());
            _navSubscription = _navigation.Current.Subscribe(OnNavigationChanged);
        }

        public void Dispose()
        {
            _subscription?.Dispose();
            _navSubscription?.Dispose();
        }

        public void EndRun()
        {
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            // Dev cheat (BlockLevelUpCheat) is a level lock: while on, the run can't end — no loss (and no
            // manual end) — so you can sit on a level indefinitely. Toggle off to restore normal loss.
            if (BalloonParty.Cheats.CheatState.BlockLevelUp)
            {
                return;
            }
#endif

            // Deferred, never dropped — the loss request is one-shot.
            if (_cinematic.Has(CinematicTraits.BlocksLoss) || _navigation.Current.Value == NavigationState.LevelUp)
            {
                _lossPending = true;
                return;
            }

            if (_navigation.Current.Value != NavigationState.Game)
            {
                return;
            }

            var level = _levelProgress.Level.Value;
            var score = _score.TotalScore.Value;

            Log.Info("Run", $"Game over — level {level}, score {score}");
            _runMeta.RecordRun(level, score);
            _gameOverPublisher.Publish(new GameOverMessage(level, score));
            _navigation.TransitionTo(NavigationState.GameOver);
        }

        // resetBoard: false resets only run state (score/level/health/counters), leaving the board to a
        // transition cinematic that swaps it in itself (holds the outgoing actors, spawns the incoming).
        public void RestartRun(bool resetBoard = true)
        {
            ResetRunState(resetBoard);

            // For views that can't reset reactively or live outside the reset graph's scope. BoardReset
            // tells them whether the board was swapped now (immediate) or is deferred to a cinematic.
            _resetPublisher.Publish(new RunResetMessage(resetBoard));

            _navigation.TransitionTo(NavigationState.Game);
        }

        // A saved run picked up on the launch screen, with the resume already staged (IRunResumeStaging): the
        // reset runs as the saved level's retry would. Navigation stays on Launch; the launch screen's own
        // transition shows the game. Before the game has first shown, the board is left alone: nothing has
        // spawned, and the first spawn, held for Game, lays out the resumed level. Back on the launch screen from
        // a run, the board is reset too, and its spawn is held for Game the same way (GridSpawnerCoordinator).
        // Nothing waits on a cinematic, so the reset message says the board is settled.
        public void ResumeRun()
        {
            ResetRunState(resetBoard: _gameShown);
            _resetPublisher.Publish(new RunResetMessage(true));
        }

        // Back on the launch screen from a run (Quit, in the settings menu or on the game-over screen): the game is
        // put back as boot shows it under the launch screen, which shows the world through the game's camera. No
        // board (its spawn is held for Game), no danger, no pause or camera move held; the run's save stays for
        // Continue. Navigation stays on Launch.
        public void ReturnToLaunch()
        {
            ResetRunState(resetBoard: true);
            _resetPublisher.Publish(new RunResetMessage(true, keepsSave: true));
        }

        // A resumed run that was saved on the game-over screen goes back to it once the game shows: the loss
        // is published again, marked restored, so the screen fills in and offers what it offered.
        public void RestoreLoss(int level, int score)
        {
            if (_navigation.Current.Value != NavigationState.Game)
            {
                return;
            }

            Log.Info("Run", $"Game over restored — level {level}, score {score}");
            _gameOverPublisher.Publish(new GameOverMessage(level, score, restored: true));
            _navigation.TransitionTo(NavigationState.GameOver);
        }

        private void ResetRunState(bool resetBoard)
        {
            _lossPending = false;
            _generation++;

            Log.Info("Run", $"Run started (generation {_generation})");

            foreach (var resettable in _resettables)
            {
                if (!resetBoard && resettable is IBoardResettable)
                {
                    continue;
                }

                resettable.ResetRun(_generation);
            }
        }

        // Fires a loss that was deferred by the level-up gates the moment play resumes.
        private void OnNavigationChanged(NavigationState state)
        {
            _gameShown |= state != NavigationState.Launch;
            if (state == NavigationState.Game && _lossPending)
            {
                _lossPending = false;
                EndRun();
            }
        }
    }
}
