using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BalloonParty.Game.Health;
using BalloonParty.Game.Leaderboard;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Shared.Messages;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using Shared.Leaderboards;
using UniRx;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     When a run's place goes to the leaderboard. Keeping a score until it is sent, and sending it at sign-in,
    ///     is the shared package's <see cref="LeaderboardSubmitter" />, tested in the package. The service answers at
    ///     once.
    /// </summary>
    [TestFixture]
    public class LevelReachedSubmitterTests
    {
        private readonly ReactiveProperty<int> _level = new(1);
        private readonly ReactiveProperty<int> _hearts = new(3);

        private FakeService _service;
        private MemoryUnsentStore _unsent;
        private LeaderboardSubmitter _leaderboard;
        private LevelReachedSubmitter _submitter;
        private IRunClock _clock;
        private IMessageHandler<LevelTransitionCompletedMessage> _onLevelBegun;

        [SetUp]
        public void SetUp()
        {
            _level.Value = 1;
            _hearts.Value = 3;
            _service = new FakeService();
            _unsent = new MemoryUnsentStore();
            _leaderboard = new LeaderboardSubmitter(_service, _unsent,
                new LeaderboardTargets(LeaderboardBoard.Live, string.Empty));
            _clock = Substitute.For<IRunClock>();
            _clock.Ranked.Returns(true);
        }

        [TearDown]
        public void TearDown()
        {
            _submitter?.Dispose();
            _leaderboard.Dispose();
        }

        [Test]
        public void EachLevelFromTheSecond_SendsTheLevelAndTheClock()
        {
            NewSubmitter();

            Begin(level: 2, seconds: 61.5d);
            Begin(level: 3, seconds: 140d);

            CollectionAssert.AreEqual(
                new[] { LeaderboardEntry.Reached(2, 61.5d).Pack(), LeaderboardEntry.Reached(3, 140d).Pack() },
                _service.Sent);
        }

        [Test]
        public void ARunStarting_SendsTheScoreKeptSinceLaunch()
        {
            var kept = LeaderboardEntry.Reached(4, 200d).Pack();
            _unsent.Write(LeaderboardTarget.World(LeaderboardBoard.Live), kept);

            NewSubmitter();

            CollectionAssert.AreEqual(new[] { kept }, _service.Sent);
        }

        [Test]
        public void TheFirstLevel_SendsNothing()
        {
            NewSubmitter();

            Begin(level: 1, seconds: 0d);

            Assert.IsEmpty(_service.Sent);
        }

        [Test]
        public void AnUnrankedRun_SendsNothing()
        {
            _clock.Ranked.Returns(false);
            NewSubmitter();

            Begin(level: 5, seconds: 300d);

            Assert.IsEmpty(_service.Sent);
        }

        [Test]
        public void ALevelBegunAfterTheLoss_SendsNothing()
        {
            NewSubmitter();
            _hearts.Value = 0;

            Begin(level: 5, seconds: 300d);

            Assert.IsEmpty(_service.Sent);
        }

        private void NewSubmitter()
        {
            var levelProgress = Substitute.For<ILevelProgress>();
            levelProgress.Level.Returns(_level);
            var health = Substitute.For<IPlayerHealth>();
            health.Current.Returns(_hearts);
            var subscriber = Substitute.For<ISubscriber<LevelTransitionCompletedMessage>>();
            subscriber
                .Subscribe(Arg.Do<IMessageHandler<LevelTransitionCompletedMessage>>(h => _onLevelBegun = h),
                    Arg.Any<MessageHandlerFilter<LevelTransitionCompletedMessage>[]>())
                .Returns(Substitute.For<IDisposable>());

            _submitter = new LevelReachedSubmitter(_leaderboard, _clock, levelProgress, health, subscriber);
            _submitter.Start();
        }

        private void Begin(int level, double seconds)
        {
            _level.Value = level;
            _clock.Seconds.Returns(seconds);
            _onLevelBegun.Handle(default);
        }

        private sealed class FakeService : ILeaderboardService
        {
            internal readonly List<long> Sent = new();

            public bool HasBoard => true;

            public bool SignedIn => true;

            public event Action<bool> SignedInChanged
            {
                add
                {
                }
                remove
                {
                }
            }

            public Task<bool> SignInAsync(CancellationToken ct)
            {
                return Task.FromResult(true);
            }

            public Task<bool> SubmitAsync(LeaderboardTarget target, long value, CancellationToken ct)
            {
                Sent.Add(value);
                return Task.FromResult(true);
            }

            public Task<LeaderboardPage> LoadAsync(LeaderboardTarget target, LeaderboardSpan span, int count,
                CancellationToken ct)
            {
                return Task.FromResult(LeaderboardPage.Without(LeaderboardStatus.Unavailable));
            }
        }

        private sealed class MemoryUnsentStore : IUnsentScoreStore
        {
            private readonly Dictionary<LeaderboardTarget, long> _kept = new();

            public bool TryLoad(LeaderboardTarget target, out long score)
            {
                return _kept.TryGetValue(target, out score);
            }

            public void Write(LeaderboardTarget target, long score)
            {
                _kept[target] = score;
            }

            public void Clear(LeaderboardTarget target)
            {
                _kept.Remove(target);
            }
        }
    }
}
