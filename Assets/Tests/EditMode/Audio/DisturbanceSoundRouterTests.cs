using System;
using BalloonParty.Audio;
using BalloonParty.Audio.Routing;
using BalloonParty.Configuration;
using BalloonParty.Configuration.Level;
using BalloonParty.Scenario;
using BalloonParty.Shared;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Messages;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using UniRx;
using UnityEngine;

namespace BalloonParty.Tests.Audio
{
    [TestFixture]
    public class DisturbanceSoundRouterTests
    {
        private static readonly ImpactEventBus.Blast Bomb = new(1.25f, 1f, 0.6f);
        private static readonly ImpactEventBus.Blast Nuke = new(3.5f, 1.5f, 1f);

        private ISoundPlayer _player;
        private ActiveScenario _scenario;
        private ReactiveProperty<NavigationState> _state;
        private ImpactEventBus _bus;
        private DisturbanceSoundRouter _router;
        private IMessageHandler<PierceDischargedMessage> _discharge;

        [SetUp]
        public void SetUp()
        {
            _player = Substitute.For<ISoundPlayer>();
            _scenario = new ActiveScenario();
            _scenario.Cut(ScenarioKind.Water);
            _state = new ReactiveProperty<NavigationState>(NavigationState.Game);
            var navigation = Substitute.For<INavigation>();
            navigation.Current.Returns(_state);
            var display = Substitute.For<IGameDisplayConfiguration>();
            display.GetOrthogonalSize().Returns(5f);
            _bus = new ImpactEventBus();
            var subscriber = Substitute.For<ISubscriber<PierceDischargedMessage>>();
            subscriber.Subscribe(Arg.Do<IMessageHandler<PierceDischargedMessage>>(h => _discharge = h),
                Arg.Any<MessageHandlerFilter<PierceDischargedMessage>[]>()).Returns(Substitute.For<IDisposable>());
            _router = new DisturbanceSoundRouter(_player, _scenario, navigation, _bus, display, subscriber);
            _router.Start();
        }

        [TearDown]
        public void TearDown()
        {
            _router.Dispose();
            _state.Dispose();
        }

        [TestCase("Sky", "SkyGust")]
        [TestCase("Ground", "GrassRustle")]
        [TestCase("Water", "WaterSurge")]
        public void DischargeSoundsOnceAtTheShatteredLineOnTheActiveBackdrop(string scenario, string sound)
        {
            _scenario.Cut(Enum.Parse<ScenarioKind>(scenario));
            _discharge.Handle(new PierceDischargedMessage(null, Vector3.up, 2, 4, false, Vector3.left, Vector3.right));
            _router.PostTick();
            _router.PostTick();
            _player.Received(1).Play(Enum.Parse<GameSoundId>(sound), Vector3.up, volumeScale: Arg.Any<float>());
            Assert.AreEqual(1, System.Linq.Enumerable.Count(_player.ReceivedCalls()));
        }

        [Test]
        public void BombPlaysAtItsPositionBelowFullVolume()
        {
            _bus.Report(Vector3.up, 3.5f, blast: Bomb);
            _router.PostTick();
            _player.Received(1).Play(GameSoundId.WaterSurge, Vector3.up, volumeScale: Arg.Is<float>(v => v > 0f && v < 1f));
        }

        [Test]
        public void NukeWinsOverSimultaneousBombsAndDischargeWithoutConsumingImpacts()
        {
            _discharge.Handle(new PierceDischargedMessage(null, Vector3.zero, 8, 14, true, Vector3.left, Vector3.right));
            _bus.Report(Vector3.up, 3.5f, blast: Bomb);
            _bus.Report(Vector3.down, 12f, blast: Nuke);
            _bus.Report(Vector3.zero, 3.5f, blast: Bomb);
            _router.PostTick();
            _player.Received(1).Play(GameSoundId.WaterSurge, Vector3.down);
            Assert.AreEqual(1, System.Linq.Enumerable.Count(_player.ReceivedCalls()));
            Assert.AreEqual(3, _bus.Pending.Count);
        }

        [Test]
        public void PressesPiercingWakesSmallWallCraterAndOffscreenBlastStaySilent()
        {
            _discharge.Handle(default);
            for (var i = 0; i < 80; i++)
            {
                _bus.Report(Vector3.zero, 12f);
                _bus.Report(Vector3.zero, 0f, blast: new ImpactEventBus.Blast(2f, 1f, 0.02f, Vector2.right));
            }

            _bus.Report(Vector3.zero, 1f, blast: new ImpactEventBus.Blast(0.75f, 0.35f, 0.3f));
            _bus.Report(Vector3.up * 6f, 12f, blast: Nuke);
            _router.PostTick();
            Assert.IsEmpty(_player.ReceivedCalls());
        }

        [Test]
        public void PaperAndMenusIgnoreBlastsAndDiscardPendingDischarges()
        {
            _bus.Report(Vector3.zero, 12f, blast: Nuke);
            _scenario.Cut(ScenarioKind.Paper);
            _discharge.Handle(new PierceDischargedMessage(null, Vector3.zero, 1, 2, false, Vector3.left, Vector3.right));
            _router.PostTick();
            _bus.LateTick();
            _scenario.Cut(ScenarioKind.Water);
            _router.PostTick();
            _state.Value = NavigationState.LevelUp;
            _bus.Report(Vector3.zero, 12f, blast: Nuke);
            _discharge.Handle(new PierceDischargedMessage(null, Vector3.zero, 1, 2, false, Vector3.left, Vector3.right));
            _router.PostTick();
            _bus.LateTick();
            _state.Value = NavigationState.Game;
            _router.PostTick();
            Assert.IsEmpty(_player.ReceivedCalls());
        }
    }
}
