using System;
using System.Threading;
using BalloonParty.Game.Health;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Shared.Messages;
using Cysharp.Threading.Tasks;
using MessagePipe;
using UniRx;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     Sends the run's place to the leaderboard as each level from the second on begins: the level and the run
    ///     clock then (<see cref="LeaderboardEntry" />). The service keeps each player's best, so sending every level
    ///     costs nothing and a run that is never finished still counts. A run resumed from a save written before the
    ///     clock (<see cref="IRunClock.Ranked" /> false) sends nothing, and a level begun after the loss doesn't
    ///     count. Each score goes to the world's board and, when the player's country has one, to the country's
    ///     (<see cref="LeaderboardTargets" />). For each board it is kept as the best unsent one
    ///     (<see cref="IUnsentScoreStore" />) before it goes, and let go once the service has it, so one that can't be
    ///     sent goes again once the player is signed in, at this launch or a later one. A build with cheats sends to
    ///     the test board. Not registered in a run that plays itself.
    /// </summary>
    internal sealed class LeaderboardSubmitter : IStartable, IDisposable
    {
        // Level 1 is where every run starts, at no time at all: reaching it ranks nothing.
        private const int FirstRankedLevel = 2;

        private readonly ILeaderboardService _service;
        private readonly IUnsentScoreStore _unsent;
        private readonly IRunClock _clock;
        private readonly ILevelProgress _levelProgress;
        private readonly IPlayerHealth _health;
        private readonly ISubscriber<LevelTransitionCompletedMessage> _transitionSubscriber;
        private readonly LeaderboardTargets _targets;
        private readonly CancellationTokenSource _lifetime = new();
        private readonly CompositeDisposable _subscriptions = new();

        [Inject]
        public LeaderboardSubmitter(
            ILeaderboardService service,
            IUnsentScoreStore unsent,
            IRunClock clock,
            ILevelProgress levelProgress,
            IPlayerHealth health,
            ISubscriber<LevelTransitionCompletedMessage> transitionSubscriber,
            LeaderboardTargets targets)
        {
            _service = service;
            _unsent = unsent;
            _clock = clock;
            _levelProgress = levelProgress;
            _health = health;
            _transitionSubscriber = transitionSubscriber;
            _targets = targets;
        }

        public void Start()
        {
            _transitionSubscriber.Subscribe(_ => OnLevelBegun()).AddTo(_subscriptions);
            // At once when the player is signed in already, and again at each sign-in.
            _service.SignedIn.Where(signedIn => signedIn).Subscribe(_ => SendKept()).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
            _subscriptions.Dispose();
        }

        // A score kept for a board this launch doesn't send to (the other build's, or a country the phone has left)
        // stays where it is.
        private void SendKept()
        {
            foreach (var target in _targets.All)
            {
                if (_unsent.TryLoad(target, out var value))
                {
                    SendAsync(target, value).Forget();
                }
            }
        }

        // A loss deferred past a level-up arrives inside the transition's own handlers, before this.
        private void OnLevelBegun()
        {
            var level = _levelProgress.Level.Value;
            if (level < FirstRankedLevel || !_clock.Ranked || _health.Current.Value <= 0)
            {
                return;
            }

            var value = LeaderboardEntry.Reached(level, _clock.Seconds).Pack();
            foreach (var target in _targets.All)
            {
                long best;
                try
                {
                    best = KeepBest(target, value);
                }
                catch (Exception e)
                {
                    // Inside the transition's own publish: a failed write must not keep the level from starting.
                    Log.Warn("Leaderboard", $"Keeping the score failed, sending it anyway: {e.Message}");
                    best = value;
                }

                SendAsync(target, best).Forget();
            }
        }

        // Returns the best score for this board, kept or new, as the one worth sending.
        private long KeepBest(LeaderboardTarget target, long value)
        {
            if (_unsent.TryLoad(target, out var kept) && kept >= value)
            {
                return kept;
            }

            _unsent.Write(target, value);
            return value;
        }

        private async UniTaskVoid SendAsync(LeaderboardTarget target, long value)
        {
            bool sent;
            try
            {
                sent = await _service.SubmitAsync(target, value, _lifetime.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                Log.Warn("Leaderboard", $"Sending to {target} failed, kept for later: {e.Message}");
                return;
            }

            if (!sent)
            {
                return;
            }

            // Only a kept score no better than this one is done with: a better one may have come in meanwhile.
            if (_unsent.TryLoad(target, out var kept) && kept <= value)
            {
                _unsent.Clear(target);
            }
        }
    }
}
