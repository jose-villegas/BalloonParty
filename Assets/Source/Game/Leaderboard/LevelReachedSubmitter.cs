using System;
using BalloonParty.Game.Health;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Shared.Messages;
using MessagePipe;
using Shared.Leaderboards;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     Sends the run's place to the leaderboard as each level from the second on begins: the level and the run
    ///     clock then (<see cref="LeaderboardEntry" />). The service keeps each player's best, so sending every level
    ///     costs nothing and a run that is never finished still counts. A run resumed from a save written before the
    ///     clock (<see cref="IRunClock.Ranked" /> false) sends nothing, and a level begun after the loss doesn't
    ///     count. The app scope's <see cref="LeaderboardSubmitter" /> takes it from there: each board the build sends
    ///     to, with the best score kept until it is sent. As a run starts, a score kept while the player was signed in
    ///     but offline goes again. Not registered in a run that plays itself.
    /// </summary>
    internal sealed class LevelReachedSubmitter : IStartable, IDisposable
    {
        // Level 1 is where every run starts, at no time at all: reaching it ranks nothing.
        private const int FirstRankedLevel = 2;

        private readonly LeaderboardSubmitter _submitter;
        private readonly IRunClock _clock;
        private readonly ILevelProgress _levelProgress;
        private readonly IPlayerHealth _health;
        private readonly ISubscriber<LevelTransitionCompletedMessage> _transitionSubscriber;

        private IDisposable _subscription;

        [Inject]
        public LevelReachedSubmitter(
            LeaderboardSubmitter submitter,
            IRunClock clock,
            ILevelProgress levelProgress,
            IPlayerHealth health,
            ISubscriber<LevelTransitionCompletedMessage> transitionSubscriber)
        {
            _submitter = submitter;
            _clock = clock;
            _levelProgress = levelProgress;
            _health = health;
            _transitionSubscriber = transitionSubscriber;
        }

        public void Start()
        {
            _submitter.SendKept();
            _subscription = _transitionSubscriber.Subscribe(_ => OnLevelBegun());
        }

        public void Dispose()
        {
            _subscription?.Dispose();
        }

        // A loss deferred past a level-up arrives inside the transition's own handlers, before this.
        private void OnLevelBegun()
        {
            var level = _levelProgress.Level.Value;
            if (level < FirstRankedLevel || !_clock.Ranked || _health.Current.Value <= 0)
            {
                return;
            }

            _submitter.Submit(LeaderboardEntry.Reached(level, _clock.Seconds).Pack());
        }
    }
}
