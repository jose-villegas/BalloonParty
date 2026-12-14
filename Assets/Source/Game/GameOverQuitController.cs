using System;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Messages;
using MessagePipe;
using VContainer.Unity;

namespace BalloonParty.Game
{
    /// <summary>
    ///     Quit on the game-over screen: leaves for the launch screen (<see cref="ILaunchReturn" />), as Quit in the
    ///     settings menu does. The run was saved on the game-over screen, so Continue there brings it back with what
    ///     it offered, and the other way out starts a new run. Should the launch screen fail to load, the game-over
    ///     screen stays.
    /// </summary>
    internal sealed class GameOverQuitController : IStartable, IDisposable
    {
        private readonly ISubscriber<GameOverQuitMessage> _quitSubscriber;
        private readonly INavigation _navigation;
        private readonly ILaunchReturn _launchReturn;

        private IDisposable _subscription;

        public GameOverQuitController(
            ISubscriber<GameOverQuitMessage> quitSubscriber,
            INavigation navigation,
            ILaunchReturn launchReturn)
        {
            _quitSubscriber = quitSubscriber;
            _navigation = navigation;
            _launchReturn = launchReturn;
        }

        public void Start()
        {
            _subscription = _quitSubscriber.Subscribe(_ => Quit());
        }

        public void Dispose()
        {
            _subscription?.Dispose();
        }

        private void Quit()
        {
            if (_navigation.Current.Value != NavigationState.GameOver)
            {
                return;
            }

            if (_launchReturn.Return())
            {
                _navigation.TransitionTo(NavigationState.Launch);
            }
        }
    }
}
