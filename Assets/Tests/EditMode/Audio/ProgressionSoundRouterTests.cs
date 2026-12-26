using System;
using BalloonParty.Audio;
using BalloonParty.Audio.Routing;
using BalloonParty.Configuration.Palette;
using BalloonParty.Game.Level;
using BalloonParty.Game.Score;
using BalloonParty.Projectile;
using BalloonParty.Projectile.Model;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Messages;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using UniRx;

namespace BalloonParty.Tests.Audio
{
    [TestFixture]
    public class ProgressionSoundRouterTests
    {
        private ISoundPlayer _player;
        private ProjectileModel _ball;
        private float _now;
        private IMelodicContext _melodic;
        private IColorStreak _colorStreak;
        private IMessageHandler<StreakChangedMessage> _streakHandler;
        private IMessageHandler<ProgressBarCompletedMessage> _progressBarHandler;
        private IMessageHandler<BoardClearMessage> _boardClearHandler;
        private ReactiveProperty<NavigationState> _navState;
        private INavigation _navigation;

        [SetUp]
        public void SetUp()
        {
            _player = Substitute.For<ISoundPlayer>();
            _now = 0f;
            _ball = new ProjectileModel();
            var focus = new ShotFocus(() => _now);
            focus.Fire(_ball);
            _melodic = Substitute.For<IMelodicContext>();

            var streakSubscriber = CaptureSubscriber<StreakChangedMessage>(h => _streakHandler = h);
            var scoreTrailSubscriber = CaptureSubscriber<ScoreTrailArrivedMessage>(_ => { });
            var levelUpSubscriber = CaptureSubscriber<ScoreLevelUpMessage>(_ => { });
            var levelUpFillSubscriber = CaptureSubscriber<LevelUpFillTrailsMessage>(_ => { });
            var levelUpDismissedSubscriber = CaptureSubscriber<LevelUpDismissedMessage>(_ => { });
            var levelTransitionSubscriber = CaptureSubscriber<LevelTransitionCompletedMessage>(_ => { });
            var boardClearSubscriber = CaptureSubscriber<BoardClearMessage>(h => _boardClearHandler = h);
            _navState = new ReactiveProperty<NavigationState>(NavigationState.Game);
            _navigation = Substitute.For<INavigation>();
            _navigation.Current.Returns(_navState);
            var gameOverSubscriber = CaptureSubscriber<GameOverMessage>(_ => { });
            var ascendStartedSubscriber = CaptureSubscriber<LevelAscendStartedMessage>(_ => { });
            var descendStartedSubscriber = CaptureSubscriber<LevelDescendStartedMessage>(_ => { });
            var progressBarCompletedSubscriber = CaptureSubscriber<ProgressBarCompletedMessage>(h => _progressBarHandler = h);

            var palette = Substitute.For<IGamePalette>();
            palette.ProgressColorNames.Returns(new[] { "Red", "Blue", "Green", "Yellow" });

            var levelProgress = Substitute.For<ILevelProgress>();
            levelProgress.Phase.Returns(new ReactiveProperty<LevelUpPhase>(LevelUpPhase.Playing));

            _colorStreak = Substitute.For<IColorStreak>();
            var router = new ProgressionSoundRouter(
                _player, _melodic, palette, levelProgress, streakSubscriber, scoreTrailSubscriber, levelUpSubscriber,
                levelUpFillSubscriber, levelUpDismissedSubscriber, levelTransitionSubscriber,
                boardClearSubscriber, gameOverSubscriber,
                ascendStartedSubscriber, descendStartedSubscriber, progressBarCompletedSubscriber,
                new ProjectileRegistry(), _colorStreak, _navigation, focus);
            router.Start();
        }

        [Test]
        public void ABoardClear_InPlay_IsHeard()
        {
            _boardClearHandler.Handle(default);

            _player.Received(1).Play(GameSoundId.BoardClear, null);
        }

        // The return to the launch screen clears the board out of sight.
        [Test]
        public void ABoardClear_UnderTheLaunchScreen_IsNotHeard()
        {
            _navState.Value = NavigationState.Launch;

            _boardClearHandler.Handle(default);

            _player.DidNotReceiveWithAnyArgs().Play(default, default);
        }

        [Test]
        public void OnStreakChanged_SetsMelodicStreakAndPlaysStreakStep()
        {
            _colorStreak.HighestStreak.Returns(4);
            _streakHandler.Handle(new StreakChangedMessage(_ball, "Red", 4));

            _melodic.Received(1).SetStreak(4);
            _player.Received(1).Play(GameSoundId.StreakStep, null);
        }

        [Test]
        public void StreakResetsAndIntermediateSteps_StaySilent()
        {
            for (var i = 0; i < 4; i++)
            {
                _streakHandler.Handle(new StreakChangedMessage(_ball, "Red", i));
            }

            _player.DidNotReceive().Play(GameSoundId.StreakStep, null);
        }

        [Test]
        public void LongFlight_OnlyNewHighMilestonesOnLatestBallRemainAudible()
        {
            _now = 3f;
            _streakHandler.Handle(new StreakChangedMessage(new ProjectileModel(), "Red", 16));
            _streakHandler.Handle(new StreakChangedMessage(null, "Red", 16));
            for (var i = 4; i <= 24; i++)
            {
                _streakHandler.Handle(new StreakChangedMessage(_ball, "Red", i));
            }

            _streakHandler.Handle(new StreakChangedMessage(_ball, "Blue", 8));
            _player.Received(2).Play(GameSoundId.StreakStep, null, volumeScale: Arg.Any<float>());
            _player.Received(1).Play(GameSoundId.StreakStep, null, volumeScale: 1.25f);
            _player.Received(1).Play(GameSoundId.StreakStep, null, volumeScale: 1.5f);
        }

        [Test]
        public void OnStreakChanged_OneBallBreaks_MelodyFollowsTheBestRemainingStreak()
        {
            // Another ball is still on a streak of 3 when this ball's resets to 0: the melody must not drop.
            _colorStreak.HighestStreak.Returns(3);

            _streakHandler.Handle(new StreakChangedMessage(new ProjectileModel(), null, 0));

            _melodic.Received(1).SetStreak(3);
            _melodic.DidNotReceive().SetStreak(0);
        }

        [Test]
        public void OnProgressBarCompleted_PlaysUiProgressCompleteWithColorRootPitch()
        {
            // Palette order: Red(0st), Blue(4st), Green(7st), Yellow(11st).
            _progressBarHandler.Handle(new ProgressBarCompletedMessage("Red"));
            _progressBarHandler.Handle(new ProgressBarCompletedMessage("Blue"));
            _progressBarHandler.Handle(new ProgressBarCompletedMessage("Green"));

            _player.Received(1).Play(GameSoundId.UiProgressComplete, null, null, 0, 1f);
            _player.Received(1).Play(GameSoundId.UiProgressComplete, null, null, 4, 1f);
            _player.Received(1).Play(GameSoundId.UiProgressComplete, null, null, 7, 1f);
        }

        [Test]
        public void OnProgressBarCompleted_UnknownColor_PlaysAtZeroOffset()
        {
            _progressBarHandler.Handle(new ProgressBarCompletedMessage("Purple"));

            _player.Received(1).Play(GameSoundId.UiProgressComplete, null, null, 0, 1f);
        }

        private static ISubscriber<T> CaptureSubscriber<T>(Action<IMessageHandler<T>> capture)
        {
            var subscriber = Substitute.For<ISubscriber<T>>();
            subscriber
                .Subscribe(
                    Arg.Do(capture),
                    Arg.Any<MessageHandlerFilter<T>[]>())
                .Returns(Substitute.For<IDisposable>());
            return subscriber;
        }
    }
}
