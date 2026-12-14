using BalloonParty.Game.Run;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Pause;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using UniRx;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     When the run clock counts. Resets across launches (retry, resume, Restart level) are covered with the
    ///     run's save in <see cref="RunResumeTests" />.
    /// </summary>
    [TestFixture]
    public class RunClockTests
    {
        private readonly ReactiveProperty<NavigationState> _navigation = new(NavigationState.Game);

        private PauseService _pause;
        private IRunClockStore _store;
        private RunClock _clock;

        [SetUp]
        public void SetUp()
        {
            _navigation.Value = NavigationState.Game;
            var navigation = Substitute.For<INavigation>();
            navigation.Current.Returns(_navigation);
            _pause = new PauseService(Substitute.For<IPublisher<PausedMessage>>(),
                Substitute.For<IPublisher<ResumedMessage>>());
            var seed = Substitute.For<IRunSeed>();
            seed.Value.Returns(5);
            _store = Substitute.For<IRunClockStore>();
            _clock = new RunClock(navigation, _pause, seed, Substitute.For<IRetryState>(), _store);
        }

        [Test]
        public void ANewClock_IsAtZero_AndRanked()
        {
            Assert.AreEqual(0d, _clock.Seconds);
            Assert.IsTrue(_clock.Ranked);
        }

        [Test]
        public void InPlay_ItCountsTheFramesTime()
        {
            _clock.Advance(0.25f);
            _clock.Advance(0.5f);

            Assert.AreEqual(0.75d, _clock.Seconds, 1e-6);
        }

        [Test]
        public void OffTheGame_ItStops()
        {
            foreach (var state in new[] { NavigationState.Launch, NavigationState.LevelUp, NavigationState.GameOver })
            {
                _navigation.Value = state;

                _clock.Advance(1f);

                Assert.AreEqual(0d, _clock.Seconds, state.ToString());
            }
        }

        [TestCase(PauseSource.Menu)]
        [TestCase(PauseSource.Cinematic)]
        [TestCase(PauseSource.LevelTransition)]
        [TestCase(PauseSource.CardReveal)]
        public void WhilePaused_ItStops(PauseSource source)
        {
            _pause.Pause(source);
            _clock.Advance(1f);
            _pause.Resume(source);
            _clock.Advance(1f);

            Assert.AreEqual(1d, _clock.Seconds, 1e-6);
        }

        [Test]
        public void TheStore_IsWrittenOnceASecondOfPlay()
        {
            for (var i = 0; i < 9; i++)
            {
                _clock.Advance(0.25f);
            }

            _store.Received(2).Write(5, Arg.Any<double>());
            _store.Received(1).Write(5, 1d);
            _store.Received(1).Write(5, 2d);
        }

        [Test]
        public void AFreshRun_StartsAtZero_AndStoresTheWholeTimeOfTheRunLeft()
        {
            _clock.Advance(1f);
            _clock.Advance(0.5f);

            _clock.ResetRun(1);

            Assert.AreEqual(0d, _clock.Seconds);
            _store.Received(1).Write(5, 1.5d);
        }
    }
}
