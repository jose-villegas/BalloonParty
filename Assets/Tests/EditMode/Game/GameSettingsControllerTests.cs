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
    ///     The in-game settings menu: the cog opens it only in plain play, it holds the game still while open,
    ///     and its Restart level and Quit actions let go of the hold the way the launch screen and the restart expect.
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
        [TestCase(nameof(NavigationState.Launch))]
        [TestCase(nameof(NavigationState.LevelUp))]
        [TestCase(nameof(NavigationState.GameOver))]
        public void TheCog_OutsidePlay_OpensNothing(string state)
        {
            _navState.Value = Enum.Parse<NavigationState>(state);

            _button.Pressed.OnNext(Unit.Default);

            AssertNotOpened();
        }

        [Test]
        public void TheCog_OverACinematic_OpensNothing()
        {
            _cinematic.IsPlaying.Returns(true);
            _cinematic.Current.Returns(CinematicState.LevelCompleteHit);

            _button.Pressed.OnNext(Unit.Default);

            AssertNotOpened();
        }

        // Losing hearts is when a player most wants to stop; the drain ends under the menu.
        [TestCase(nameof(CinematicState.HeartDrain))]
        [TestCase(nameof(CinematicState.HeartDrainRestore))]
        public void TheCog_OverAHeartDrain_OpensTheMenu_AndHoldsTheGame(string state)
        {
            _cinematic.IsPlaying.Returns(true);
            _cinematic.Current.Returns(Enum.Parse<CinematicState>(state));

            _button.Pressed.OnNext(Unit.Default);

            Assert.That(_menu.Open, Is.True);
            Assert.That(_pause.IsPaused(PauseSource.Menu), Is.True);
        }

        [Test]
        public void TheCog_WhileAnotherPauseHolds_OpensNothing()
        {
            _pause.Pause(PauseSource.LevelUp);

            _button.Pressed.OnNext(Unit.Default);

            AssertNotOpened();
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

        private void AssertNotOpened()
        {
            Assert.That(_menu.Open, Is.False);
            Assert.That(_pause.IsPaused(PauseSource.Menu), Is.False);
            _timeScale.DidNotReceiveWithAnyArgs().Claim(default, default);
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
