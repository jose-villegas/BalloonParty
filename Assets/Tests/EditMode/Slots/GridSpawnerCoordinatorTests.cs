using System.Collections.Generic;
using System.Threading;
using BalloonParty.Shared.GameState;
using BalloonParty.Slots.Spawner;
using Cysharp.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using UniRx;

namespace BalloonParty.Tests.Slots
{
    [TestFixture]
    public class GridSpawnerCoordinatorTests
    {
        [Test]
        public void GridSpawnerCoordinator_CallsSpawnersInPriorityOrder()
        {
            var callOrder = new List<int>();

            var highPriority = Substitute.For<IGridSpawner>();
            highPriority.SpawnPriority.Returns(SpawnStage.BalloonActors);
            highPriority.SpawnAsync(Arg.Any<CancellationToken>()).Returns(_ =>
            {
                callOrder.Add((int)SpawnStage.BalloonActors);
                return UniTask.CompletedTask;
            });

            var lowPriority = Substitute.For<IGridSpawner>();
            lowPriority.SpawnPriority.Returns(SpawnStage.StaticActors);
            lowPriority.SpawnAsync(Arg.Any<CancellationToken>()).Returns(_ =>
            {
                callOrder.Add((int)SpawnStage.StaticActors);
                return UniTask.CompletedTask;
            });

            // Intentionally pass high-priority first to verify sorting.
            var coordinator = new GridSpawnerCoordinator(
                new[] { highPriority, lowPriority },
                ReadyGate(), Navigation(NavigationState.Game));

            coordinator.ResetRun(1);

            Assert.AreEqual(
                new[] { (int)SpawnStage.StaticActors, (int)SpawnStage.BalloonActors },
                callOrder.ToArray());
        }

        [Test]
        public void GridSpawnerCoordinator_AwaitsEachStageInSequence()
        {
            var executionLog = new List<string>();

            var first = Substitute.For<IGridSpawner>();
            first.SpawnPriority.Returns(SpawnStage.StaticActors);
            first.SpawnAsync(Arg.Any<CancellationToken>()).Returns(_ =>
            {
                executionLog.Add("first_start");
                executionLog.Add("first_end");
                return UniTask.CompletedTask;
            });

            var second = Substitute.For<IGridSpawner>();
            second.SpawnPriority.Returns(SpawnStage.BalloonActors);
            second.SpawnAsync(Arg.Any<CancellationToken>()).Returns(_ =>
            {
                executionLog.Add("second_start");
                return UniTask.CompletedTask;
            });

            var coordinator = new GridSpawnerCoordinator(
                new[] { first, second },
                ReadyGate(), Navigation(NavigationState.Game));

            coordinator.ResetRun(1);

            var firstEndIdx = executionLog.IndexOf("first_end");
            var secondStartIdx = executionLog.IndexOf("second_start");

            Assert.Less(firstEndIdx, secondStartIdx,
                "Second stage must not start until the first stage has completed.");
        }

        [Test]
        public void GridSpawnerCoordinator_SpawnersAtSamePriority_AllRun()
        {
            var called = new List<string>();

            var a = Substitute.For<IGridSpawner>();
            a.SpawnPriority.Returns(SpawnStage.DynamicActors);
            a.SpawnAsync(Arg.Any<CancellationToken>()).Returns(_ =>
            {
                called.Add("a");
                return UniTask.CompletedTask;
            });

            var b = Substitute.For<IGridSpawner>();
            b.SpawnPriority.Returns(SpawnStage.DynamicActors);
            b.SpawnAsync(Arg.Any<CancellationToken>()).Returns(_ =>
            {
                called.Add("b");
                return UniTask.CompletedTask;
            });

            var coordinator = new GridSpawnerCoordinator(
                new[] { a, b },
                ReadyGate(), Navigation(NavigationState.Game));

            coordinator.ResetRun(1);

            Assert.That(called, Is.EquivalentTo(new[] { "a", "b" }),
                "Both spawners at the same stage must run.");
        }

        [Test]
        public void GridSpawnerCoordinator_ResetRun_RerunsSpawners()
        {
            var callCount = 0;

            var spawner = Substitute.For<IGridSpawner>();
            spawner.SpawnPriority.Returns(SpawnStage.StaticActors);
            spawner.SpawnAsync(Arg.Any<CancellationToken>()).Returns(_ =>
            {
                callCount++;
                return UniTask.CompletedTask;
            });

            var coordinator = new GridSpawnerCoordinator(
                new[] { spawner },
                ReadyGate(), Navigation(NavigationState.Game));

            coordinator.ResetRun(1);
            Assert.AreEqual(1, callCount, "First reset spawns once.");

            coordinator.ResetRun(2);

            Assert.AreEqual(2, callCount, "Reset re-runs the spawners to repopulate the board.");
        }

        // The return to the launch screen resets the run there; the board waits for the game, as the first one does,
        // so the launch screen shows the world with no board on it. (The wait defers a frame, so the deal itself
        // can't complete inside a synchronous EditMode test.)
        [Test]
        public void GridSpawnerCoordinator_ResetRun_WhileTheLaunchScreenShows_LaysNothingOut()
        {
            var callCount = 0;
            var spawner = Substitute.For<IGridSpawner>();
            spawner.SpawnPriority.Returns(SpawnStage.StaticActors);
            spawner.SpawnAsync(Arg.Any<CancellationToken>()).Returns(_ =>
            {
                callCount++;
                return UniTask.CompletedTask;
            });
            var coordinator = new GridSpawnerCoordinator(
                new[] { spawner }, ReadyGate(), Navigation(NavigationState.Launch));

            coordinator.ResetRun(1);

            Assert.AreEqual(0, callCount);
        }

        // Ctor filler only — these tests drive ResetRun, which bypasses the gate in play. (The gated path
        // defers a frame, so it can't complete inside a synchronous EditMode test.)
        private static NavigationReadyGate ReadyGate()
        {
            return new NavigationReadyGate(Navigation(NavigationState.Game), NavigationState.Game);
        }

        private static INavigation Navigation(NavigationState state)
        {
            var navigation = Substitute.For<INavigation>();
            navigation.Current.Returns(new ReactiveProperty<NavigationState>(state));
            return navigation;
        }
    }
}

