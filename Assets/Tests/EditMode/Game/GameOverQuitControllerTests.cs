using System;
using BalloonParty.Game;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Messages;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using UniRx;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     Quit on the game-over screen: back to the launch screen while the screen is up, the screen kept when the
    ///     launch screen fails to load, and nothing anywhere else.
    /// </summary>
    [TestFixture]
    public class GameOverQuitControllerTests
    {
        private ReactiveProperty<NavigationState> _navState;
        private INavigation _navigation;
        private FakeLaunchReturn _launchReturn;
        private IMessageHandler<GameOverQuitMessage> _quit;
        private GameOverQuitController _controller;

        [SetUp]
        public void SetUp()
        {
            _navState = new ReactiveProperty<NavigationState>(NavigationState.GameOver);
            _navigation = Substitute.For<INavigation>();
            _navigation.Current.Returns(_navState);
            _navigation.When(n => n.TransitionTo(Arg.Any<NavigationState>()))
                .Do(call => _navState.Value = call.Arg<NavigationState>());
            _launchReturn = new FakeLaunchReturn();
            var subscriber = Substitute.For<ISubscriber<GameOverQuitMessage>>();
            subscriber
                .Subscribe(
                    Arg.Do<IMessageHandler<GameOverQuitMessage>>(handler => _quit = handler),
                    Arg.Any<MessageHandlerFilter<GameOverQuitMessage>[]>())
                .Returns(Substitute.For<IDisposable>());
            _controller = new GameOverQuitController(subscriber, _navigation, _launchReturn);
            _controller.Start();
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
        }

        [Test]
        public void Quit_OnTheGameOverScreen_ReturnsToTheLaunchScreen()
        {
            _quit.Handle(new GameOverQuitMessage());

            Assert.That(_launchReturn.Returns, Is.EqualTo(1));
            Assert.That(_navState.Value, Is.EqualTo(NavigationState.Launch));
        }

        [Test]
        public void Quit_WhenTheLaunchScreenFailsToLoad_StaysOnTheGameOverScreen()
        {
            _launchReturn.Succeeds = false;

            _quit.Handle(new GameOverQuitMessage());

            Assert.That(_launchReturn.Returns, Is.EqualTo(1));
            Assert.That(_navState.Value, Is.EqualTo(NavigationState.GameOver));
        }

        [Test]
        public void Quit_OffTheGameOverScreen_DoesNothing()
        {
            _navState.Value = NavigationState.Game;

            _quit.Handle(new GameOverQuitMessage());

            Assert.That(_launchReturn.Returns, Is.Zero);
            Assert.That(_navState.Value, Is.EqualTo(NavigationState.Game));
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
