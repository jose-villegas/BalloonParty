using System.Threading;
using Cysharp.Threading.Tasks;
using UniRx;

namespace BalloonParty.Shared.GameState
{
    internal class NavigationReadyGate : IReadyGate
    {
        private readonly INavigation _navigation;
        private readonly NavigationState _targetState;

        internal NavigationReadyGate(INavigation navigation, NavigationState targetState)
        {
            _navigation = navigation;
            _targetState = targetState;
        }

        // Always defers at least one frame (never completes synchronously) — the GridSpawnerCoordinator
        // relies on that so the initial spawn runs after every entry point has started (e.g. the pacing
        // resolver), not synchronously during its own Start. Opens once navigation has reached the state, even
        // if it has left it again by the next frame: a saved loss resumed on the launch screen shows the game
        // for one frame before the game-over screen comes back over its board.
        public async UniTask WaitAsync(CancellationToken ct)
        {
            var reached = false;
            using (_navigation.Current.Subscribe(state => reached |= state == _targetState))
            {
                await UniTask.WaitUntil(() => reached, cancellationToken: ct);
            }
        }
    }
}
