using System;
using System.Collections.Generic;
using BalloonParty.Game.Health;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Game.Upgrades;
using BalloonParty.Shared;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Messages;
using BalloonParty.Shared.Pause;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using Shared.Ads;
using UniRx;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     Resuming an interrupted run across launches: the run is saved by <see cref="RunSaveRecorder" /> in one
    ///     launch and picked up by <see cref="RunResumeController" /> in the next, each launch with its own
    ///     retry tracker, seed, clock and run controller and only the save and the clock's store carried over, as
    ///     a kill leaves things.
    /// </summary>
    [TestFixture]
    public class RunResumeTests
    {
        private const int FreeRetries = 3;
        private const int MaxHearts = 4;

        private MemoryRunSave _save;
        private MemoryRunClockStore _clocks;

        [SetUp]
        public void SetUp()
        {
            _save = new MemoryRunSave();
            _clocks = new MemoryRunClockStore();
        }

        [Test]
        public void ALevelStart_IsSavedWithTheRunsTime()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.PlayFor(40d);

            launch.ReachLevel(2, levelStartScore: 300, hearts: 3);

            Assert.IsTrue(_save.TryLoad(out var saved));
            Assert.AreEqual(40d, saved.RunSeconds, 1e-4);
            Assert.IsTrue(saved.Clocked);
        }

        [Test]
        public void KilledMidLevel_Continue_KeepsTheTimeTheAttemptTook()
        {
            var first = new Launch(_save, _clocks);
            first.Play();
            first.PlayFor(40d);
            first.ReachLevel(2, levelStartScore: 300, hearts: 3);
            first.PlayFor(25d);

            var next = new Launch(_save, _clocks);
            next.Continue();

            Assert.AreEqual(65d, next.Clock.Seconds, 1e-4, "the level's start was at 40 s, the kill at 65 s");
            Assert.IsTrue(next.Clock.Ranked);
        }

        [Test]
        public void RestartLevel_KeepsTheTimeTheAttemptTook()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.PlayFor(40d);
            launch.ReachLevel(5, levelStartScore: 1200, hearts: 2);
            launch.PlayFor(10.5d);

            launch.Resume.RestartLevel();

            Assert.AreEqual(50.5d, launch.Clock.Seconds, 1e-4);
        }

        [Test]
        public void ARetry_KeepsTheTimeTheFailedAttemptTook_AndSavesIt()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.PlayFor(40d);
            launch.ReachLevel(3, levelStartScore: 300, hearts: 2);
            launch.PlayFor(20d);
            launch.Lose();
            launch.PlayFor(30d);

            launch.Retry();

            Assert.AreEqual(60d, launch.Clock.Seconds, 1e-4, "the game-over screen doesn't count");
            Assert.IsTrue(_save.TryLoad(out var saved));
            Assert.AreEqual(60d, saved.RunSeconds, 1e-4);
        }

        [Test]
        public void ANewRun_StartsTheClockAtZero_AndRanked()
        {
            var launch = new Launch(_save, _clocks);
            _save.Write(new RunSnapshot { Level = 4, Hearts = 2 });
            launch.Continue();
            launch.Show();
            launch.PlayFor(30d);
            launch.Lose();

            launch.Controller.RestartRun();

            Assert.AreEqual(0d, launch.Clock.Seconds);
            Assert.IsTrue(launch.Clock.Ranked);
            Assert.IsFalse(_clocks.TryLoad(launch.Seed.Value, out _), "the store holds no time for the new run yet");
        }

        [Test]
        public void ASaveFromBeforeTheClock_ResumesUnranked_AndStaysSo()
        {
            _save.Write(new RunSnapshot { Level = 4, Seed = 77, Hearts = 2 });

            var launch = new Launch(_save, _clocks);
            launch.Continue();
            launch.Show();
            launch.ReachLevel(5, levelStartScore: 900, hearts: 2);

            Assert.IsFalse(launch.Clock.Ranked, "its time before the save is unknown");
            Assert.IsTrue(_save.TryLoad(out var saved));
            Assert.IsFalse(saved.Clocked);
        }

        [Test]
        public void AnotherRunsStoredTime_IsNotTaken()
        {
            _save.Write(new RunSnapshot { Level = 4, Seed = 77, Hearts = 2, RunSeconds = 120d, Clocked = true });
            _clocks.Write(78, 999d);

            var launch = new Launch(_save, _clocks);
            launch.Continue();

            Assert.AreEqual(120d, launch.Clock.Seconds, 1e-4);
        }

        [Test]
        public void ALevelStart_IsSavedWithWhatTheLevelBeganWith()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();

            launch.ReachLevel(5, levelStartScore: 1200, hearts: 2);

            Assert.IsTrue(_save.TryLoad(out var saved));
            Assert.AreEqual(5, saved.Level);
            Assert.AreEqual(1200, saved.LevelStartScore);
            Assert.AreEqual(2, saved.Hearts);
            Assert.AreEqual(launch.Seed.Value, saved.Seed);
            Assert.IsFalse(saved.OnGameOver);
        }

        [Test]
        public void Resume_PicksUpTheSavedLevelWithItsSeedAndRetries()
        {
            var first = new Launch(_save, _clocks);
            first.Play();
            first.ReachLevel(5, levelStartScore: 1200, hearts: 2);
            first.Lose();
            first.Retry();

            var next = new Launch(_save, _clocks);
            next.Continue();

            Assert.AreEqual(5, next.LevelSetUp, "the reset sets the saved level up, as its retry would");
            Assert.AreEqual(first.Seed.Value, next.Seed.Value, "and where it was");
            Assert.AreEqual(1, next.Tracker.RetriesUsed, "the retry spent before the kill stays spent");
            Assert.AreEqual(NavigationState.Launch, next.Navigation.Value, "the launch screen's ascent shows the game");
        }

        [Test]
        public void Resume_SpendsNoRetry()
        {
            var first = new Launch(_save, _clocks);
            first.Play();
            first.ReachLevel(3, levelStartScore: 300, hearts: 3);
            var before = first.Offers.Current;

            var next = new Launch(_save, _clocks);
            next.Continue();
            var after = next.Offers.Current;

            Assert.AreEqual(0, next.Tracker.RetriesUsed);
            Assert.AreEqual(before.FreeRetriesLeft, after.FreeRetriesLeft);
            Assert.IsFalse(after.RetryNeedsAd);
        }

        [Test]
        public void RetriesUsed_SurviveAResume_AndTheNextRetryCountsOnFromThem()
        {
            var first = new Launch(_save, _clocks);
            first.Play();
            first.ReachLevel(4, levelStartScore: 500, hearts: 2);
            first.Lose();
            first.Retry();
            first.Lose();
            first.Retry();

            var next = new Launch(_save, _clocks);
            next.Continue();
            Assert.AreEqual(2, next.Tracker.RetriesUsed);

            next.Show();
            next.Lose();
            next.Retry();

            Assert.AreEqual(3, next.Tracker.RetriesUsed);
            Assert.IsTrue(_save.TryLoad(out var saved));
            Assert.AreEqual(3, saved.RetriesUsed, "the retry spent after the resume is saved too");
        }

        [Test]
        public void LostThenRelaunched_Continue_PlaysTheLostLevelAgain_WithFullHearts()
        {
            var first = new Launch(_save, _clocks);
            first.Play();
            first.ReachLevel(6, levelStartScore: 900, hearts: 1);
            first.PlayFor(20d);
            first.Lose(finalScore: 1100);

            var next = new Launch(_save, _clocks);
            next.Continue();
            next.Show();
            next.Resume.Tick();

            Assert.AreEqual(NavigationState.Game, next.Navigation.Value, "Continue goes into play, not back to the loss");
            Assert.IsEmpty(next.GameOvers);
            Assert.AreEqual(6, next.LevelSetUp);
            Assert.AreEqual(first.Seed.Value, next.Seed.Value);
            Assert.AreEqual(MaxHearts, next.ResumedHearts);
            Assert.AreEqual(20d, next.Clock.Seconds, 1e-4, "the lost attempt's time stays on the run");
        }

        [Test]
        public void ContinuingALostLevel_SpendsItsRetry_OnceHoweverOftenItIsContinued()
        {
            var first = new Launch(_save, _clocks);
            first.Play();
            first.ReachLevel(6, levelStartScore: 900, hearts: 1);
            first.Lose();
            first.Retry();
            first.Lose();

            var next = new Launch(_save, _clocks);
            next.Continue();
            next.Show();
            Assert.AreEqual(2, next.Tracker.RetriesUsed);

            var again = new Launch(_save, _clocks);
            again.Continue();
            again.Show();

            Assert.AreEqual(2, again.Tracker.RetriesUsed, "killed mid-level, the same attempt goes on");
            Assert.AreEqual(6, again.LevelSetUp);
        }

        [Test]
        public void ContinuingALostLevel_PastTheFreeRetries_StillPlays()
        {
            var first = new Launch(_save, _clocks);
            first.Play();
            first.ReachLevel(6, levelStartScore: 900, hearts: 1);
            for (var i = 0; i < FreeRetries; i++)
            {
                first.Lose();
                first.Retry();
            }

            first.Lose();
            Assert.IsTrue(first.Offers.Current.RetryNeedsAd);

            var next = new Launch(_save, _clocks);
            next.Continue();
            next.Show();
            next.Resume.Tick();

            Assert.AreEqual(NavigationState.Game, next.Navigation.Value);
            Assert.AreEqual(FreeRetries + 1, next.Tracker.RetriesUsed);
            Assert.IsTrue(next.Offers.Current.RetryNeedsAd, "the next retry on the game-over screen still asks for its ad");
        }

        [Test]
        public void RestartLevel_AfterContinuingALostLevel_BeginsThatLevelAgain()
        {
            var first = new Launch(_save, _clocks);
            first.Play();
            first.ReachLevel(6, levelStartScore: 900, hearts: 1);
            first.Lose();
            var next = new Launch(_save, _clocks);
            next.Continue();
            next.Show();

            next.Resume.RestartLevel();

            Assert.AreEqual(6, next.LevelSetUp);
            Assert.AreEqual(1, next.Tracker.RetriesUsed);
        }

        [Test]
        public void QuitOnTheGameOverScreen_ThenContinue_PlaysTheLostLevelAgain()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.ReachLevel(5, levelStartScore: 1200, hearts: 2);
            launch.Lose(finalScore: 1300);

            launch.ReturnToLaunch();
            launch.Continue();
            launch.Show();
            launch.Resume.Tick();

            Assert.AreEqual(NavigationState.Game, launch.Navigation.Value);
            Assert.AreEqual(1, launch.GameOvers.Count, "the loss itself, and no second one");
            Assert.AreEqual(5, launch.LevelSetUp);
            Assert.AreEqual(1, launch.Tracker.RetriesUsed);
        }

        [Test]
        public void PlayInsteadOfContinue_DropsTheSave()
        {
            var first = new Launch(_save, _clocks);
            first.Play();
            first.ReachLevel(4, levelStartScore: 500, hearts: 2);

            var next = new Launch(_save, _clocks);
            next.Play();

            Assert.IsFalse(_save.TryLoad(out _));
            Assert.AreEqual(0, next.Tracker.RetriesUsed);
        }

        [Test]
        public void AFreshRestart_ClearsTheSave_AndARetryKeepsOne()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.ReachLevel(4, levelStartScore: 500, hearts: 2);
            launch.Lose();

            launch.Retry();
            Assert.IsTrue(_save.TryLoad(out _), "a retry saves the level it starts");

            launch.Lose();
            launch.Controller.RestartRun();
            Assert.IsFalse(_save.TryLoad(out _), "starting over throws the run away");
        }

        [Test]
        public void ALevelUpAfterTheLoss_DoesNotOverwriteTheGameOverSave()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.ReachLevel(4, levelStartScore: 500, hearts: 2);

            // A loss deferred past a level-up fires inside the transition's own handlers.
            launch.Lose(finalScore: 700);
            launch.ReachLevel(5, levelStartScore: 700, hearts: 1);

            Assert.IsTrue(_save.TryLoad(out var saved));
            Assert.IsTrue(saved.OnGameOver);
            Assert.AreEqual(4, saved.Level);
        }

        [Test]
        public void Continue_WithTheSaveGone_StartsANewRun()
        {
            var launch = new Launch(_save, _clocks);
            launch.Continue();

            Assert.AreEqual(0, launch.Resets, "nothing to resume, so the run already set up stands");
        }

        [Test]
        public void FirstBoot_PlayWithoutContinue_StartsNothingNew()
        {
            var launch = new Launch(_save, _clocks);

            launch.Play();

            Assert.AreEqual(0, launch.Resets, "the first run is the one already set up");
        }

        [Test]
        public void RestartLevel_WithALevelStartSaved_BeginsThatLevelAgain_SpendingNoRetry()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.ReachLevel(5, levelStartScore: 1200, hearts: 2);
            launch.ReachLevel(6, levelStartScore: 2000, hearts: 1);
            var seed = launch.Seed.Value;

            launch.Resume.RestartLevel();

            Assert.AreEqual(1, launch.Resets);
            Assert.AreEqual(6, launch.LevelSetUp, "the level being played, not the first");
            Assert.AreEqual(0, launch.Tracker.RetriesUsed);
            Assert.AreEqual(seed, launch.Seed.Value, "same level, same layout");
            Assert.AreEqual(NavigationState.Game, launch.Navigation.Value);
            Assert.IsTrue(_save.TryLoad(out var saved), "the level start stays the save");
            Assert.AreEqual(6, saved.Level);
        }

        [Test]
        public void RestartLevel_WithNothingSaved_StartsANewRun()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();

            launch.Resume.RestartLevel();

            Assert.AreEqual(1, launch.Resets);
            Assert.AreEqual(1, launch.LevelSetUp);
            Assert.AreEqual(0, launch.Tracker.RetriesUsed);
        }

        [Test]
        public void RestartLevel_WithAGameOverSave_StartsANewRun_NotThatLevel()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.ReachLevel(4, levelStartScore: 500, hearts: 2);
            launch.Lose(finalScore: 700);
            Assert.IsTrue(_save.TryLoad(out var saved) && saved.OnGameOver);

            launch.Resume.RestartLevel();

            Assert.AreEqual(1, launch.LevelSetUp, "a game-over save is not a level to begin again");
        }

        [Test]
        public void QuitThenContinue_ResumesTheSavedLevel()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.ReachLevel(5, levelStartScore: 1200, hearts: 2);
            launch.ReturnToLaunch();

            launch.Continue();

            Assert.AreEqual(2, launch.Resets, "the return's reset, then the resume");
            Assert.AreEqual(5, launch.LevelSetUp);
            Assert.AreEqual(NavigationState.Launch, launch.Navigation.Value);

            launch.Show();

            Assert.AreEqual(2, launch.Resets, "showing the game after a resume starts nothing more");
            Assert.IsTrue(_save.TryLoad(out _), "the resumed run keeps its save");
        }

        [Test]
        public void QuitThenContinue_KeepsTheTimeTheAttemptTook()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.ReachLevel(5, levelStartScore: 1200, hearts: 2);
            launch.PlayFor(12.5d);
            launch.ReturnToLaunch();

            launch.Continue();

            Assert.AreEqual(12.5d, launch.Clock.Seconds, 1e-4);
        }

        [Test]
        public void QuitThenPlay_GoesOnWithTheNewRunTheReturnLeft_AndDropsTheSave()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.ReachLevel(5, levelStartScore: 1200, hearts: 2);
            launch.ReturnToLaunch();

            launch.Show();

            Assert.AreEqual(1, launch.Resets, "no reset on top of the return's");
            Assert.AreEqual(1, launch.LevelSetUp);
            Assert.IsFalse(_save.TryLoad(out _));
        }

        [Test]
        public void QuitAgainAfterAContinue_TakesTheChoiceAgain()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.ReachLevel(5, levelStartScore: 1200, hearts: 2);
            launch.ReturnToLaunch();
            launch.Continue();
            launch.Show();
            Assert.AreEqual(2, launch.Resets);

            launch.ReturnToLaunch();
            launch.Show();

            Assert.AreEqual(3, launch.Resets, "the second return resets the game again; Play goes on from it");
            Assert.AreEqual(1, launch.LevelSetUp);
            Assert.IsFalse(_save.TryLoad(out _));
        }

        [Test]
        public void ReturningToLaunch_PutsTheGameBackAsBootShowsIt_AndKeepsTheSave()
        {
            var launch = new Launch(_save, _clocks);
            launch.Play();
            launch.ReachLevel(5, levelStartScore: 1200, hearts: 2);

            launch.ReturnToLaunch();

            Assert.AreEqual(1, launch.Resets);
            Assert.AreEqual(1, launch.BoardResets, "the board the run left is cleared");
            Assert.AreEqual(1, launch.LevelSetUp);
            Assert.IsTrue(_save.TryLoad(out var saved));
            Assert.AreEqual(5, saved.Level);
        }

        private sealed class MemoryRunSave : IRunSave
        {
            private string _json;

            public bool TryLoad(out RunSnapshot snapshot)
            {
                return RunSnapshot.TryParse(_json, out snapshot);
            }

            public void Write(RunSnapshot snapshot)
            {
                _json = snapshot.ToJson();
            }

            public void Clear()
            {
                _json = null;
            }
        }

        private sealed class MemoryRunClockStore : IRunClockStore
        {
            private int _seed;
            private double? _seconds;

            public bool TryLoad(int runSeed, out double seconds)
            {
                seconds = _seconds ?? 0d;
                return _seconds.HasValue && _seed == runSeed;
            }

            public void Write(int runSeed, double seconds)
            {
                _seed = runSeed;
                _seconds = seconds;
            }
        }

        /// <summary>
        ///     One app launch: its own run services, the save and the clock's store shared with the launches before
        ///     and after.
        /// </summary>
        private sealed class Launch
        {
            internal readonly ReactiveProperty<NavigationState> Navigation = new(NavigationState.Launch);
            internal readonly List<GameOverMessage> GameOvers = new();
            internal readonly IRunMeta RunMeta = Substitute.For<IRunMeta>();
            internal readonly RetryTracker Tracker;
            internal readonly RunSeed Seed;
            internal readonly RunClock Clock;
            internal readonly FailureOffers Offers;
            internal readonly RunController Controller;
            internal readonly RunResumeController Resume;

            private readonly ReactiveProperty<int> _level = new(1);
            private readonly ReactiveProperty<int> _hearts = new(3);
            private readonly ReactiveProperty<int> _total = new(0);
            private readonly IRunResumeRequest _request = new RunResumeRequest();
            private readonly IRunScore _score = Substitute.For<IRunScore>();

            private IMessageHandler<RunResetMessage> _onReset;
            private IMessageHandler<LevelTransitionCompletedMessage> _onTransition;
            private IMessageHandler<GameOverMessage> _onGameOver;
            private int _levelStartScore;

            internal int LevelSetUp { get; private set; }
            internal int ResumedHearts { get; private set; }
            internal int Resets { get; private set; }
            internal int BoardResets { get; private set; }

            internal Launch(IRunSave save, IRunClockStore clocks)
            {
                var config = Substitute.For<IRunConfig>();
                config.MaxRetries.Returns(0);
                config.RetriesBeforeAd.Returns(FreeRetries);
                Tracker = new RetryTracker(config);
                Seed = new RunSeed(Tracker, new Random(Environment.TickCount));
                var bonusCards = Substitute.For<IBonusCardSource>();
                Offers = new FailureOffers(Tracker, Tracker, config, Substitute.For<IAdService>(), bonusCards);

                _score.LevelStartScore.Returns(_ => _levelStartScore);
                _score.TotalScore.Returns(_total);
                var levelProgress = Substitute.For<ILevelProgress>();
                levelProgress.Level.Returns(_level);
                var health = Substitute.For<IPlayerHealth>();
                health.Current.Returns(_hearts);
                health.Max.Returns(MaxHearts);

                var navigation = Substitute.For<INavigation>();
                navigation.Current.Returns(Navigation);
                navigation.When(n => n.TransitionTo(Arg.Any<NavigationState>()))
                    .Do(call => Navigation.Value = call.Arg<NavigationState>());

                var pause = new PauseService(Substitute.For<IPublisher<PausedMessage>>(),
                    Substitute.For<IPublisher<ResumedMessage>>());
                Clock = new RunClock(navigation, pause, Seed, Tracker, clocks);

                var recorder = new RunSaveRecorder(save, Tracker, levelProgress, _score, health, Seed,
                    Substitute.For<IHeldCards>(), Clock, Subscriber<RunResetMessage>(h => _onReset = h),
                    Subscriber<LevelTransitionCompletedMessage>(h => _onTransition = h),
                    Subscriber<GameOverMessage>(h => _onGameOver = h));
                recorder.Start();

                var gameOverPublisher = Substitute.For<IPublisher<GameOverMessage>>();
                gameOverPublisher.When(p => p.Publish(Arg.Any<GameOverMessage>())).Do(call => OnGameOver(call.Arg<GameOverMessage>()));
                var resetPublisher = Substitute.For<IPublisher<RunResetMessage>>();
                resetPublisher.When(p => p.Publish(Arg.Any<RunResetMessage>()))
                    .Do(call => _onReset.Handle(call.Arg<RunResetMessage>()));

                // Stands in for LevelController (order 100), which reads the staged level during the cascade.
                var levelReader = new ResetReader(RunResetOrder.Score, () =>
                {
                    Resets++;
                    LevelSetUp = Tracker.RetryLevel > 0 ? Tracker.RetryLevel : 1;
                    _level.Value = LevelSetUp;
                    ResumedHearts = Tracker.Resuming?.Hearts ?? 0;
                });

                var cinematic = Substitute.For<ICinematicState>();
                Controller = new RunController(navigation, cinematic, RunMeta, _score, levelProgress,
                    gameOverPublisher, resetPublisher, Substitute.For<ISubscriber<EndRunRequestedMessage>>(),
                    new IRunResettable[]
                    {
                        Tracker, Seed, Clock, recorder, levelReader, new BoardReader(() => BoardResets++)
                    });
                Controller.Start();

                Resume = new RunResumeController(_request, Tracker, save, Controller, navigation, health);
                Resume.Start();
            }

            // Frames a second long, as the clock's store is written once a second of play.
            internal void PlayFor(double seconds)
            {
                for (var left = seconds; left > 0d; left -= 1d)
                {
                    Clock.Advance((float)Math.Min(1d, left));
                }
            }

            internal void Play()
            {
                Navigation.Value = NavigationState.Game;
            }

            internal void Continue()
            {
                _request.Request();
            }

            // The settings menu's Quit: the launch screen comes back over the game, and a frame later the game
            // under it is put back as boot shows it.
            internal void ReturnToLaunch()
            {
                Navigation.Value = NavigationState.Launch;
                Resume.Tick();
            }

            // The launch screen's ascent ends.
            internal void Show()
            {
                Navigation.Value = NavigationState.Game;
            }

            internal void ReachLevel(int level, int levelStartScore, int hearts)
            {
                _level.Value = level;
                _levelStartScore = levelStartScore;
                _hearts.Value = hearts;
                _onTransition.Handle(default);
            }

            // Scores a little on the level, unless told the final score, then loses.
            internal void Lose(int finalScore = -1)
            {
                _total.Value = finalScore >= 0 ? finalScore : _levelStartScore + 50;
                _hearts.Value = 0;
                Controller.EndRun();
            }

            // What the game-over screen's Retry does once the offer is settled, then the restart.
            internal void Retry()
            {
                Tracker.PrepareRetry(_level.Value, withBonusCard: false);
                _hearts.Value = 3;
                Controller.RestartRun();
            }

            private void OnGameOver(GameOverMessage message)
            {
                GameOvers.Add(message);
                _onGameOver.Handle(message);
            }

            private static ISubscriber<T> Subscriber<T>(Action<IMessageHandler<T>> capture)
            {
                var subscriber = Substitute.For<ISubscriber<T>>();
                subscriber
                    .Subscribe(Arg.Do(capture), Arg.Any<MessageHandlerFilter<T>[]>())
                    .Returns(Substitute.For<IDisposable>());
                return subscriber;
            }
        }

        private sealed class ResetReader : IRunResettable
        {
            private readonly Action _onReset;

            internal ResetReader(int order, Action onReset)
            {
                ResetOrder = order;
                _onReset = onReset;
            }

            public int ResetOrder { get; }

            public void ResetRun(int generation)
            {
                _onReset();
            }
        }

        private sealed class BoardReader : IBoardResettable
        {
            private readonly Action _onReset;

            internal BoardReader(Action onReset)
            {
                _onReset = onReset;
            }

            public int ResetOrder => RunResetOrder.Board;

            public void ResetRun(int generation)
            {
                _onReset();
            }
        }
    }
}
