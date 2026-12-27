using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Reward;
using BalloonParty.Balloon.Type;
using BalloonParty.Balloon.View;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Items;
using BalloonParty.Configuration.Palette;
using BalloonParty.Shared;
using BalloonParty.Shared.Messages;
using BalloonParty.Slots.Capabilities;
using BalloonParty.Slots.Grid;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Balloon
{
    public class LuckyWrapTests
    {
        private static readonly string[] Colors = { "Red", "Blue" };

        private SlotGrid _grid;
        private LuckyWrapWave _wave;
        private ILuckyWrapView _view;
        private ISoundPlayer _sounds;

        [SetUp]
        public void SetUp()
        {
            var config = Substitute.For<ISlotGridConfig>();
            config.SlotsSize.Returns(new Vector2Int(6, 10));
            config.SlotSeparation.Returns(Vector2.one);
            _grid = new SlotGrid(config, new BalancePathHolder());
            var balloons = Substitute.For<IBalloonsConfiguration>();
            balloons.LuckyWrap.Returns(new LuckyWrapSettings());
            _sounds = Substitute.For<ISoundPlayer>();
            _view = Substitute.For<ILuckyWrapView>();
            _wave = new LuckyWrapWave(null, null, null, _grid, balloons, _view, _sounds);
        }

        [TearDown]
        public void TearDown()
        {
            _wave.Dispose();
        }

        [TestCase(0.199f, 7)]
        [TestCase(0.2f, 3)]
        public void OneRollChangesEachSurvivorOnlyWhenTheEdgeArrives(float roll, int multiplier)
        {
            var draws = 0;
            _wave.Random01 = () =>
            {
                draws++;
                return roll;
            };
            var plain = new BalloonModel();
            plain.Item.Value = ItemType.Bomb;
            plain.TryCoat(1);
            var rainbow = new BalloonModel(new BalloonModelConfig(BalloonType.Rainbow, 2));
            var disco = new DiscoBalloonModel(new BalloonModelConfig(BalloonType.Disco));
            _grid.Place(plain, null, Vector2Int.one);
            _grid.Place(rainbow, null, new Vector2Int(5, 9));
            _grid.Place(disco, null, new Vector2Int(1, 2));
            var pop = Pop();
            _wave.OnHit(pop);
            _wave.OnHit(pop);
            Assert.AreEqual(1, draws);
            Assert.AreEqual(1, plain.ScoreValue);
            Assert.AreEqual(2, rainbow.ScoreValue);
            _wave.Advance(0.47f);
            Assert.AreEqual(multiplier, plain.ScoreValue);
            Assert.AreEqual(2, rainbow.ScoreValue);
            Assert.AreEqual(1, plain.Coat.Value);
            Assert.AreEqual(ItemType.Bomb, plain.Item.Value);
            Assert.AreEqual(WrapTier.None, disco.Wrap);
            _grid.Remove(Vector2Int.one);
            var later = new BalloonModel();
            _grid.Place(later, null, Vector2Int.one);
            _wave.Advance(2f);
            _sounds.Received(1).Play(roll < 0.2f ? GameSoundId.BalloonPopGold : GameSoundId.BalloonPopSilver, Vector3.zero);
            Assert.AreEqual(2 * multiplier, rainbow.ScoreValue);
            Assert.AreEqual(WrapTier.None, later.Wrap);
            _view.Received(1).Hide();
        }

        [TestCase(1f, 1f, 6)]
        [TestCase(1f, 0f, 10)]
        [TestCase(0f, 1f, 10)]
        [TestCase(0f, 0f, 14)]
        public void TwoGiftsAddOnceEachWhenTheirFrontsArrive(float first, float second, int expected)
        {
            var target = new BalloonModel(new BalloonModelConfig(BalloonType.Simple, scoreValue: 2));
            _grid.Place(target, null, Vector2Int.one);
            _wave.Random01 = () => first;
            _wave.OnHit(Pop());
            _wave.Advance(2f);
            _wave.Random01 = () => second;
            var gift = Pop();
            _wave.OnHit(gift);
            _wave.OnHit(gift);
            _wave.Advance(0.1f);
            Assert.AreEqual(first == 0f ? 14 : 6, target.ScoreValue);
            _wave.Advance(2f);
            Assert.AreEqual(2 * expected, target.ScoreValue);
            Assert.AreEqual(first == 0f || second == 0f ? WrapTier.Gold : WrapTier.Silver, target.Wrap);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RainbowPaintAndFoilCommute_AndEveryRibbonPaysPerColour(bool paintFirst)
        {
            var target = new BalloonModel(new BalloonModelConfig(BalloonType.Simple), allowedColors: Colors);
            target.Color.Value = paintFirst ? GamePalette.RainbowColorId : "Blue";
            _grid.Place(target, null, Vector2Int.one);
            _wave.Random01 = () => 1f;
            _wave.OnHit(Pop());
            _wave.Advance(1f);
            Assert.AreEqual(3, target.ScoreValue);
            if (!paintFirst)
            {
                target.Color.Value = GamePalette.RainbowColorId;
            }

            _wave.Random01 = () => 0f;
            _wave.OnHit(Pop());
            _wave.Advance(2f);
            _wave.OnHit(Pop());
            _wave.Advance(2f);
            _wave.Random01 = () => 1f;
            _wave.OnHit(Pop());
            _wave.Advance(1f);
            var hit = new DamageContext(1, sourceColorId: "Blue");
            target.EvaluateHit(hit);
            var scores = new List<ScoreAttribution>();
            target.ResolveScoreAttribution(hit, Colors, scores);
            Assert.AreEqual(2, scores.Count);
            Assert.AreEqual("Blue", scores[0].ColorId);
            Assert.IsTrue(scores[0].IsPrimary);
            Assert.AreEqual(20, scores[0].Points);
            Assert.AreEqual(20, scores[1].Points);
            Assert.IsFalse(scores[0].BreaksStreak);
        }

        [Test]
        public void APopAheadOfTheFrontScoresNormallyAndResetCancelsUnreachedTargets()
        {
            var target = new BalloonModel();
            target.Color.Value = "Red";
            var far = new BalloonModel();
            _grid.Place(target, null, Vector2Int.one);
            _grid.Place(far, null, new Vector2Int(5, 9));
            _wave.OnHit(Pop());
            var hit = new DamageContext(1);
            target.EvaluateHit(hit);
            var scores = new List<ScoreAttribution>();
            target.ResolveScoreAttribution(hit, Colors, scores);
            Assert.AreEqual(1, scores[0].Points);
            _grid.Remove(Vector2Int.one);
            _wave.ResetRun(1);
            _wave.Advance(2f);
            Assert.AreEqual(WrapTier.None, far.Wrap);
        }

        [Test]
        public void GoldHoldsThenEchoesAndResetStopsPresentation()
        {
            _wave.Random01 = () => 0f;
            _wave.OnHit(Pop());
            _wave.Advance(0.35f);
            _view.Received().Draw(Arg.Is(0.35f), Arg.Is(0f), Arg.Is(0f), Arg.Any<float>());
            _wave.Advance(0.1f);
            _view.Received().Draw(Arg.Any<float>(), Arg.Is<float>(r => r > 0f), Arg.Is(0f), Arg.Any<float>());
            _wave.Advance(0.2f);
            _view.Received().Draw(Arg.Any<float>(), Arg.Any<float>(), Arg.Is<float>(r => r > 0f), Arg.Any<float>());
            _sounds.Received(1).Play(GameSoundId.BalloonPopGold, Vector3.zero);
            _wave.ResetRun(1);
            _view.ClearReceivedCalls();
            _wave.Advance(2f);
            _view.DidNotReceiveWithAnyArgs().Draw(default, default, default, default);
        }

        [Test]
        public void ClusterPaysItsCurrentCountTimesFoilAndBreaksStreak()
        {
            var cluster = new BubbleClusterModel(new BalloonModelConfig(BalloonType.BubbleCluster, hitsToPop: 4),
                null, Colors);
            cluster.TryWrap(WrapTier.Silver, 3);
            var hit = new DamageContext(1);
            for (var held = 4; held > 0; held--)
            {
                cluster.EvaluateHit(hit);
                var scores = new List<ScoreAttribution>();
                cluster.ResolveScoreAttribution(hit, new[] { "Blue" }, scores);
                Assert.AreEqual(held * 3, scores[0].Points);
                Assert.IsTrue(scores[0].BreaksStreak);
            }
        }

        [Test]
        public void OrdinaryShotDeflectsAndPiercingAndBeamOpen()
        {
            var gift = new LuckyWrapModel(new BalloonModelConfig(BalloonType.LuckyWrap));
            Assert.AreEqual(HitOutcome.Deflect, gift.EvaluateHit(new DamageContext(1, DamageFlags.DirectHit)));
            Assert.AreEqual(HitOutcome.None, gift.EvaluateHit(new DamageContext(1)));
            Assert.AreEqual(HitOutcome.Pop, gift.EvaluateHit(new DamageContext(1, DamageFlags.Piercing)));
            Assert.AreEqual(HitOutcome.Pop, gift.EvaluateHit(new DamageContext(1, DamageFlags.Beam)));
        }

        private static ActorHitMessage Pop()
        {
            var gift = new LuckyWrapModel(new BalloonModelConfig(BalloonType.LuckyWrap));
            return new ActorHitMessage(gift, Vector3.zero, Vector3.up, HitOutcome.Pop, new DamageContext(1));
        }
    }
}
