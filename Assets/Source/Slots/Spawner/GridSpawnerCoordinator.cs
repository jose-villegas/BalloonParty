using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BalloonParty.Game.Run;
using BalloonParty.Shared.GameState;
using Cysharp.Threading.Tasks;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Slots.Spawner
{
    /// <summary>
    ///     Lays out the board: the first time once the game shows, and again on every run reset. A reset while the
    ///     launch screen shows (the return to it from a run, or Continue there) waits for the game too, as the
    ///     first board does: the launch screen shows the world through the game's camera, with no board on it.
    /// </summary>
    internal class GridSpawnerCoordinator : IStartable, IDisposable, IBoardResettable
    {
        private readonly IReadOnlyList<IGridSpawner> _spawners;
        private readonly NavigationReadyGate _gate;
        private readonly INavigation _navigation;
        private readonly CancellationTokenSource _cts = new();

        private bool _dealOnGame;
        private bool _waiting;

        public int ResetOrder => RunResetOrder.Respawn;

        [Inject]
        internal GridSpawnerCoordinator(
            IEnumerable<IGridSpawner> spawners, NavigationReadyGate gate, INavigation navigation)
        {
            _spawners = spawners.OrderBy(s => (int)s.SpawnPriority).ToList();
            _gate = gate;
            _navigation = navigation;
        }

        public void Start()
        {
            DealOnGame();
        }

        public void Dispose()
        {
            _cts.Cancel();
            _cts.Dispose();
        }

        // Final reset stage — repopulates the cleared board, at once unless the launch screen shows. Skipped (as an
        // IBoardResettable) when the loss→restart cinematic drives the board swap itself.
        public void ResetRun(int generation)
        {
            if (_navigation.Current.Value == NavigationState.Launch)
            {
                DealOnGame();
                return;
            }

            _dealOnGame = false;
            RunGroupsAsync(_cts.Token).Forget();
        }

        // Runs only matching stages, in priority order — used by Ascent to sequence statics/balloons.
        internal async UniTask RunStagesAsync(Func<SpawnStage, bool> predicate, CancellationToken ct)
        {
            var groups = _spawners
                .Where(s => predicate(s.SpawnPriority))
                .GroupBy(s => s.SpawnPriority)
                .OrderBy(g => (int)g.Key);

            foreach (var group in groups)
            {
                await UniTask.WhenAll(group.Select(s => s.SpawnAsync(ct)));
            }
        }

        private void DealOnGame()
        {
            _dealOnGame = true;
            if (!_waiting)
            {
                WaitThenDealAsync(_cts.Token).Forget();
            }
        }

        // One wait however many resets ask for it. A reset outside the launch screen before the game shows (a run
        // resumed on the game-over screen, then retried) has already laid the board out, and the held deal would
        // lay a second one over it.
        private async UniTaskVoid WaitThenDealAsync(CancellationToken ct)
        {
            _waiting = true;
            await _gate.WaitAsync(ct);
            _waiting = false;
            if (!_dealOnGame)
            {
                return;
            }

            _dealOnGame = false;
            await RunGroupsAsync(ct);
        }

        // Spawners within the same SpawnStage run in parallel; stages run sequentially.
        private async UniTask RunGroupsAsync(CancellationToken ct)
        {
            var groups = _spawners
                .GroupBy(s => s.SpawnPriority)
                .OrderBy(g => (int)g.Key);

            foreach (var group in groups)
            {
                await UniTask.WhenAll(group.Select(s => s.SpawnAsync(ct)));
            }
        }
    }
}
