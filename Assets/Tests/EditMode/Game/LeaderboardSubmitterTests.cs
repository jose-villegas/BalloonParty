using System;
using System.Collections.Generic;
using System.Threading;
using BalloonParty.Game.Health;
using BalloonParty.Game.Leaderboard;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Shared.Messages;
using Cysharp.Threading.Tasks;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using UniRx;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     When a run's place goes to the leaderboard, and how a score that can't be sent waits for the next
    ///     launch. The service answers at once, as <see cref="UniTask.FromResult{T}" /> does.
    /// </summary>
    [TestFixture]
    public class LeaderboardSubmitterTests
    {
        private readonly ReactiveProperty<int> _level = new(1);
        private readonly ReactiveProperty<int> _hearts = new(3);

        private FakeService _service;
        private MemoryUnsentStore _unsent;
        private IRunClock _clock;
        private IMessageHandler<LevelTransitionCompletedMessage> _onLevelBegun;

        [SetUp]
        public void SetUp()
        {
            _level.Value = 1;
            _hearts.Value = 3;
            _service = new FakeService();
            _unsent = new MemoryUnsentStore();
            _clock = Substitute.For<IRunClock>();
            _clock.Ranked.Returns(true);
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
            Assert.IsFalse(_unsent.TryLoad(out _, out _), "sent, so nothing waits");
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

        [Test]
        public void AScoreThatCantBeSent_IsKept_AndTheBetterOfTwoStays()
        {
            _service.Accepts = false;
            NewSubmitter();

            Begin(level: 4, seconds: 200d);
            Begin(level: 5, seconds: 260d);

            Assert.IsTrue(_unsent.TryLoad(out var board, out var kept));
            Assert.AreEqual(LeaderboardBoard.Live, board);
            Assert.AreEqual(LeaderboardEntry.Reached(5, 260d).Pack(), kept);
        }

        [Test]
        public void AWorseScore_DoesNotReplaceTheKeptOne()
        {
            var better = LeaderboardEntry.Reached(9, 500d).Pack();
            _unsent.Write(LeaderboardBoard.Live, better);
            _service.Accepts = false;
            NewSubmitter();

            Begin(level: 3, seconds: 100d);

            Assert.IsTrue(_unsent.TryLoad(out _, out var kept));
            Assert.AreEqual(better, kept);
        }

        [Test]
        public void AWorseScore_SendsTheKeptBetterOneInstead()
        {
            var better = LeaderboardEntry.Reached(9, 500d).Pack();
            _unsent.Write(LeaderboardBoard.Live, better);
            _service.Accepts = false;
            NewSubmitter();
            _service.Accepts = true;

            Begin(level: 3, seconds: 100d);

            CollectionAssert.AreEqual(new[] { better }, _service.Sent);
            Assert.IsFalse(_unsent.TryLoad(out _, out _));
        }

        [Test]
        public void ABetterScore_ArrivingWhileOneIsSending_StaysKeptWhenTheFirstLands()
        {
            _service.Pending = new UniTaskCompletionSource<bool>();
            NewSubmitter();
            Begin(level: 4, seconds: 200d);
            var firstSend = _service.Pending;
            _service.Pending = null;
            _service.Accepts = false;

            Begin(level: 5, seconds: 260d);
            firstSend.TrySetResult(true);

            Assert.IsTrue(_unsent.TryLoad(out _, out var kept), "level 5 wasn't sent: it must wait");
            Assert.AreEqual(LeaderboardEntry.Reached(5, 260d).Pack(), kept);
        }

        [Test]
        public void TheNextLaunch_SignedIn_SendsTheKeptScore_AndLetsItGoOnceSent()
        {
            var kept = LeaderboardEntry.Reached(7, 420d).Pack();
            _unsent.Write(LeaderboardBoard.Live, kept);

            NewSubmitter();

            CollectionAssert.AreEqual(new[] { kept }, _service.Sent);
            Assert.IsFalse(_unsent.TryLoad(out _, out _));
        }

        [Test]
        public void AKeptScore_WaitsWhileSignedOut_AndGoesAtSignIn()
        {
            var kept = LeaderboardEntry.Reached(7, 420d).Pack();
            _unsent.Write(LeaderboardBoard.Live, kept);
            _service.Signed.Value = false;
            NewSubmitter();
            Assert.IsEmpty(_service.Sent);

            _service.Signed.Value = true;

            CollectionAssert.AreEqual(new[] { kept }, _service.Sent);
            Assert.IsFalse(_unsent.TryLoad(out _, out _));
        }

        [Test]
        public void AScoreFromWhileSignedOut_GoesAtSignIn()
        {
            _service.Signed.Value = false;
            NewSubmitter();
            Begin(level: 4, seconds: 200d);
            Assert.IsEmpty(_service.Sent);

            _service.Signed.Value = true;

            CollectionAssert.AreEqual(new[] { LeaderboardEntry.Reached(4, 200d).Pack() }, _service.Sent);
        }

        [Test]
        public void ASendThatThrows_KeepsTheScore()
        {
            _service.Throws = true;
            NewSubmitter();

            Begin(level: 4, seconds: 200d);

            Assert.IsTrue(_unsent.TryLoad(out _, out var kept));
            Assert.AreEqual(LeaderboardEntry.Reached(4, 200d).Pack(), kept);
        }

        [Test]
        public void ABuildWithCheats_SendsToTheTestBoard()
        {
            NewSubmitter(LeaderboardBoard.Test);

            Begin(level: 2, seconds: 30d);

            CollectionAssert.AreEqual(new[] { LeaderboardBoard.Test }, _service.Boards);
        }

        private void NewSubmitter(LeaderboardBoard board = LeaderboardBoard.Live)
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

            var submitter = new LeaderboardSubmitter(_service, _unsent, _clock, levelProgress, health, subscriber,
                board);
            submitter.Start();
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
            internal readonly List<LeaderboardBoard> Boards = new();
            internal readonly ReactiveProperty<bool> Signed = new(true);

            internal bool Accepts { get; set; } = true;
            internal bool Throws { get; set; }

            // While set, a send waits on it instead of answering at once.
            internal UniTaskCompletionSource<bool> Pending { get; set; }

            public IReadOnlyReactiveProperty<bool> SignedIn => Signed;

            public UniTask<bool> SignInAsync(CancellationToken ct)
            {
                Signed.Value = true;
                return UniTask.FromResult(true);
            }

            // As the service does, nothing goes while the player is signed out.
            public UniTask<bool> SubmitAsync(LeaderboardBoard board, long value, CancellationToken ct)
            {
                if (Throws)
                {
                    throw new InvalidOperationException("no connection");
                }

                if (!Signed.Value)
                {
                    return UniTask.FromResult(false);
                }

                if (Pending != null)
                {
                    return Pending.Task;
                }

                if (Accepts)
                {
                    Sent.Add(value);
                    Boards.Add(board);
                }

                return UniTask.FromResult(Accepts);
            }

            public UniTask<LeaderboardPage> LoadAsync(LeaderboardBoard board, LeaderboardSpan span, int count,
                CancellationToken ct)
            {
                return UniTask.FromResult(LeaderboardPage.Without(LeaderboardStatus.Unavailable));
            }
        }

        private sealed class MemoryUnsentStore : IUnsentScoreStore
        {
            private LeaderboardBoard _board;
            private long? _value;

            public bool TryLoad(out LeaderboardBoard board, out long value)
            {
                board = _board;
                value = _value ?? 0L;
                return _value.HasValue;
            }

            public void Write(LeaderboardBoard board, long value)
            {
                _board = board;
                _value = value;
            }

            public void Clear()
            {
                _value = null;
            }
        }
    }
}
