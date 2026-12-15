using System;
using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using BalloonParty.Game;
using BalloonParty.Game.Run;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Messages;
using BalloonParty.Shared.Pause;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using UniRx;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     The in-game settings menu: the cog opens it whenever the game shows, it holds the game still while
    ///     open, and its Restart level and Quit actions let go of the hold the way the launch screen and the restart
    ///     expect, waiting for a level's end or a loss to finish first.
    /// </summary>
    [TestFixture]
    public class GameSettingsControllerTests
    {
        private ReactiveProperty<NavigationState> _navState;
        private INavigation _navigation;
        private ICinematicState _cinematic;
        private PauseService _pause;
        private ITimeScaleClaims _timeScale;
        private FakeButton _button;
        private FakeSettingsMenu _menu;
        private FakeVolumeStore _store;
        private AudioVolumes _volumes;
        private FakeQualitySelection _quality;
        private FakeRestart _restart;
        private FakeLaunchReturn _launchReturn;
        private GameSettingsController _controller;

        [SetUp]
        public void SetUp()
        {
            _navState = new ReactiveProperty<NavigationState>(NavigationState.Game);
            _navigation = Substitute.For<INavigation>();
            _navigation.Current.Returns(_navState);
            _navigation.When(n => n.TransitionTo(Arg.Any<NavigationState>()))
                .Do(call => _navState.Value = call.Arg<NavigationState>());
            _cinematic = Substitute.For<ICinematicState>();
            _pause = new PauseService(
                Substitute.For<IPublisher<PausedMessage>>(), Substitute.For<IPublisher<ResumedMessage>>());
            _timeScale = Substitute.For<ITimeScaleClaims>();
            _button = new FakeButton();
            _menu = new FakeSettingsMenu();
            _store = new FakeVolumeStore();
            _store.Levels[AudioVolume.Effects] = 0.4f;
            _store.Levels[AudioVolume.Music] = 0.7f;
            _volumes = new AudioVolumes(_store);
            _quality = new FakeQualitySelection();
            _restart = new FakeRestart(_pause);
            _launchReturn = new FakeLaunchReturn();
            _controller = new GameSettingsController(_button, _menu, _volumes, new FakeVibration(), _quality,
                new FakeLanguageSelection(), _navigation, _cinematic, _pause, _timeScale, _restart, _launchReturn);
            _controller.Start();
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
            _volumes.Dispose();
        }

        [Test]
        public void Start_HidesTheMenu()
        {
            Assert.That(_menu.Open, Is.False);
        }

        [Test]
        public void TheCog_InPlay_OpensTheMenu_AndHoldsTheGame()
        {
            _button.Pressed.OnNext(Unit.Default);

            Assert.That(_menu.Open, Is.True);
            Assert.That(_menu.ShownEffects, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(_menu.ShownMusic, Is.EqualTo(0.7f).Within(0.0001f));
            Assert.That(_pause.IsPaused(PauseSource.Menu), Is.True);
            _timeScale.Received(1).Claim(TimeScaleSource.Menu, 0f);
        }

        // By name: the test is public and the state internal.
        [TestCase(nameof(NavigationState.LevelUp))]
        [TestCase(nameof(NavigationState.GameOver))]
        public void TheCog_OverALevelUpOrALoss_OpensTheMenu_AndHoldsTheGame(string state)
        {
            _navState.Value = Enum.Parse<NavigationState>(state);

            _button.Pressed.OnNext(Unit.Default);

            AssertOpened();
        }

        [Test]
        public void TheCog_OnTheLaunchScreen_OpensNothing()
        {
            _navState.Value = NavigationState.Launch;

            _button.Pressed.OnNext(Unit.Default);

            Assert.That(_menu.Open, Is.False);
            Assert.That(_pause.IsPaused(PauseSource.Menu), Is.False);
            _timeScale.DidNotReceiveWithAnyArgs().Claim(default, default);
        }

        [TestCase(nameof(CinematicState.LevelCompleteHit))]
        [TestCase(nameof(CinematicState.LevelAscend))]
        [TestCase(nameof(CinematicState.HeartDrain))]
        public void TheCog_OverACinematic_OpensTheMenu_AndHoldsTheGame(string state)
        {
            Play(Enum.Parse<CinematicState>(state));

            _button.Pressed.OnNext(Unit.Default);

            AssertOpened();
        }

        [Test]
        public void TheCog_WhileAnotherPauseHolds_OpensTheMenu_AndLeavesThatPauseOnClosing()
        {
            _pause.Pause(PauseSource.CardReveal);

            _button.Pressed.OnNext(Unit.Default);
            AssertOpened();
            _menu.Closed.OnNext(Unit.Default);

            Assert.That(_pause.IsPaused(PauseSource.CardReveal), Is.True);
            Assert.That(_pause.IsPaused(PauseSource.Menu), Is.False);
        }

        [Test]
        public void RestartLevel_DuringALevelsEnd_WaitsForItToFinish()
        {
            BeginLevelsEnd();
            _button.Pressed.OnNext(Unit.Default);

            _menu.Restart.OnNext(Unit.Default);
            _controller.Tick();

            Assert.That(_menu.Open, Is.False);
            Assert.That(_pause.IsPaused(PauseSource.Menu), Is.False, "the level's end plays on");
            Assert.That(_restart.Restarts, Is.EqualTo(0), "a reset now would swap the board under it");

            FinishLevelsEnd();
            _controller.Tick();
            _controller.Tick();

            Assert.That(_restart.Restarts, Is.EqualTo(1));
        }

        [Test]
        public void Quit_DuringALevelsEnd_WaitsForItToFinish()
        {
            BeginLevelsEnd();
            _button.Pressed.OnNext(Unit.Default);

            _menu.Quit.OnNext(Unit.Default);
            _controller.Tick();
            Assert.That(_launchReturn.Returns, Is.EqualTo(0));

            FinishLevelsEnd();
            _controller.Tick();

            Assert.That(_launchReturn.Returns, Is.EqualTo(1));
            Assert.That(_navState.Value, Is.EqualTo(NavigationState.Launch));
            Assert.That(_pause.IsPaused(PauseSource.Menu), Is.True, "the run left behind must not play on");
        }

        [Test]
        public void OpeningTheMenuAgain_TakesBackAWaitingQuit()
        {
            BeginLevelsEnd();
            _button.Pressed.OnNext(Unit.Default);
            _menu.Quit.OnNext(Unit.Default);

            _button.Pressed.OnNext(Unit.Default);
            _menu.Closed.OnNext(Unit.Default);
            FinishLevelsEnd();
            _controller.Tick();

            Assert.That(_launchReturn.Returns, Is.EqualTo(0));
        }

        [Test]
        public void Quit_DuringALoss_WaitsForTheGameOverScreen()
        {
            _navState.Value = NavigationState.GameOver;
            Play(CinematicState.GameOverLoss);
            _pause.Pause(PauseSource.Cinematic);
            _button.Pressed.OnNext(Unit.Default);

            _menu.Quit.OnNext(Unit.Default);
            _controller.Tick();
            Assert.That(_launchReturn.Returns, Is.EqualTo(0));

            _cinematic.IsPlaying.Returns(false);
            _controller.Tick();

            Assert.That(_launchReturn.Returns, Is.EqualTo(1));
        }

        [Test]
        public void RestartLevel_OverALoss_LeavesTheRetryToTheGameOverScreen()
        {
            _navState.Value = NavigationState.GameOver;
            _button.Pressed.OnNext(Unit.Default);

            _menu.Restart.OnNext(Unit.Default);
            _controller.Tick();
            _navState.Value = NavigationState.Game;
            _controller.Tick();

            Assert.That(_menu.Open, Is.False);
            Assert.That(_restart.Restarts, Is.EqualTo(0));
        }

        [Test]
        public void RestartLevel_DuringACardReveal_RestartsAtOnce()
        {
            _pause.Pause(PauseSource.CardReveal);
            _button.Pressed.OnNext(Unit.Default);

            _menu.Restart.OnNext(Unit.Default);

            Assert.That(_restart.Restarts, Is.EqualTo(1), "the reset drops the reveal");
        }

        [Test]
        public void ASecondPress_WhileOpen_IsIgnored()
        {
            _button.Pressed.OnNext(Unit.Default);

            _button.Pressed.OnNext(Unit.Default);
            _menu.Closed.OnNext(Unit.Default);

            _timeScale.Received(1).Claim(TimeScaleSource.Menu, 0f);
            Assert.That(_pause.IsAnyPaused.Value, Is.False, "one close lets go of the one hold");
        }

        [Test]
        public void Closing_KeepsTheSettings_HidesTheMenu_AndLetsGoOfTheHold()
        {
            _button.Pressed.OnNext(Unit.Default);
            _menu.Music.OnNext(0f);

            _menu.Closed.OnNext(Unit.Default);

            Assert.That(_menu.Open, Is.False);
            Assert.That(_store.Flushes, Is.EqualTo(1));
            Assert.That(_quality.Saves, Is.EqualTo(1));
            Assert.That(_pause.IsAnyPaused.Value, Is.False);
            _timeScale.Received(1).Release(TimeScaleSource.Menu);
        }

        [Test]
        public void Closing_WhenNotOpen_DoesNothing()
        {
            _menu.Closed.OnNext(Unit.Default);

            Assert.That(_store.Flushes, Is.EqualTo(0));
            Assert.That(_quality.Saves, Is.EqualTo(0));
            _timeScale.DidNotReceiveWithAnyArgs().Release(default);
        }

        [Test]
        public void Reopened_AfterClosing_HoldsTheGameAgain()
        {
            _button.Pressed.OnNext(Unit.Default);
            _menu.Closed.OnNext(Unit.Default);

            _button.Pressed.OnNext(Unit.Default);

            Assert.That(_menu.Open, Is.True);
            Assert.That(_pause.IsPaused(PauseSource.Menu), Is.True);
            _timeScale.Received(2).Claim(TimeScaleSource.Menu, 0f);
        }

        [Test]
        public void RestartLevel_ClosesTheMenuAndLetsGo_ThenRestarts()
        {
            _button.Pressed.OnNext(Unit.Default);

            _menu.Restart.OnNext(Unit.Default);

            Assert.That(_menu.Open, Is.False);
            Assert.That(_store.Flushes, Is.EqualTo(1));
            Assert.That(_pause.IsAnyPaused.Value, Is.False, "released before the restart, which resets the run");
            Assert.That(_restart.Restarts, Is.EqualTo(1));
            Assert.That(_restart.PausedAtRestart, Is.False);
            _timeScale.Received(1).Release(TimeScaleSource.Menu);
        }

        [Test]
        public void RestartLevel_WhenNotOpen_DoesNothing()
        {
            _menu.Restart.OnNext(Unit.Default);

            Assert.That(_restart.Restarts, Is.EqualTo(0));
        }

        [Test]
        public void Quit_LeavesForTheLaunchScreen_KeepingThePause_AndSavingSettings()
        {
            _button.Pressed.OnNext(Unit.Default);

            _menu.Quit.OnNext(Unit.Default);

            Assert.That(_menu.Open, Is.False);
            Assert.That(_store.Flushes, Is.EqualTo(1));
            Assert.That(_quality.Saves, Is.EqualTo(1));
            _timeScale.Received(1).Release(TimeScaleSource.Menu);
            Assert.That(_launchReturn.Returns, Is.EqualTo(1));
            Assert.That(_navState.Value, Is.EqualTo(NavigationState.Launch));
            Assert.That(_pause.IsPaused(PauseSource.Menu), Is.True, "the run left behind must not play on");
        }

        [Test]
        public void Quit_WhenTheLaunchScreenCantLoad_ResumesAndStaysInTheGame()
        {
            _launchReturn.Succeeds = false;
            _button.Pressed.OnNext(Unit.Default);

            _menu.Quit.OnNext(Unit.Default);

            Assert.That(_navState.Value, Is.EqualTo(NavigationState.Game));
            _navigation.DidNotReceiveWithAnyArgs().TransitionTo(default);
            Assert.That(_pause.IsAnyPaused.Value, Is.False);
            Assert.That(_menu.Open, Is.False);
            Assert.That(_store.Flushes, Is.EqualTo(1), "the settings are kept either way");
            _timeScale.Received(1).Release(TimeScaleSource.Menu);
        }

        [Test]
        public void Quit_WhenTheLaunchScreenCantLoad_LetsTheCogOpenTheMenuAgain()
        {
            _launchReturn.Succeeds = false;
            _button.Pressed.OnNext(Unit.Default);
            _menu.Quit.OnNext(Unit.Default);

            _button.Pressed.OnNext(Unit.Default);

            Assert.That(_menu.Open, Is.True);
        }

        [Test]
        public void Quit_WhenNotOpen_DoesNothing()
        {
            _menu.Quit.OnNext(Unit.Default);

            Assert.That(_launchReturn.Returns, Is.EqualTo(0));
            _navigation.DidNotReceiveWithAnyArgs().TransitionTo(default);
        }

        private void AssertOpened()
        {
            Assert.That(_menu.Open, Is.True);
            Assert.That(_pause.IsPaused(PauseSource.Menu), Is.True);
            _timeScale.Received(1).Claim(TimeScaleSource.Menu, 0f);
        }

        private void Play(CinematicState state)
        {
            _cinematic.IsPlaying.Returns(true);
            _cinematic.Current.Returns(state);
        }

        private void BeginLevelsEnd()
        {
            _navState.Value = NavigationState.LevelUp;
            Play(CinematicState.LevelAscend);
            _pause.Pause(PauseSource.LevelTransition);
        }

        private void FinishLevelsEnd()
        {
            _cinematic.IsPlaying.Returns(false);
            _pause.Resume(PauseSource.LevelTransition);
            _navState.Value = NavigationState.Game;
        }

        private sealed class FakeButton : ISettingsButtonView
        {
            internal readonly Subject<Unit> Pressed = new();

            IObservable<Unit> ISettingsButtonView.Pressed => Pressed;
        }

        private sealed class FakeRestart : ILevelRestart
        {
            private readonly PauseService _pause;

            internal int Restarts { get; private set; }
            internal bool PausedAtRestart { get; private set; }

            internal FakeRestart(PauseService pause)
            {
                _pause = pause;
            }

            public void RestartLevel()
            {
                Restarts++;
                PausedAtRestart = _pause.IsAnyPaused.Value;
            }
        }

        private sealed class FakeLaunchReturn : ILaunchReturn
        {
            internal bool Succeeds { get; set; } = true;
            internal int Returns { get; private set; }

            public bool Return()
            {
                Returns++;
                return Succeeds;
            }
        }
    }
}
