using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Reward;
using BalloonParty.Balloon.Type;
using BalloonParty.Balloon.View;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Shared.Messages;
using BalloonParty.Slots.Capabilities;
using NSubstitute;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.Balloon
{
    public class GoldenSpiralTests
    {
        [Test]
        public void OnlyAGoldenPopLaunchesOneFanAndResetStopsIt()
        {
            var view = Substitute.For<IGoldenSpiralView>();
            using var spiral = new GoldenSpiral(null, null, view, null);
            var gift = new GoldenBalloonModel(new BalloonModelConfig(BalloonType.Golden));
            var wrap = new LuckyWrapModel(new BalloonModelConfig(BalloonType.LuckyWrap));
            var pop = new ActorHitMessage(gift, Vector3.left, Vector3.up, HitOutcome.Pop);
            spiral.OnHit(new ActorHitMessage(gift, Vector3.left, Vector3.up, HitOutcome.Deflect));
            spiral.OnHit(new ActorHitMessage(wrap, Vector3.left, Vector3.up, HitOutcome.Pop));
            view.DidNotReceiveWithAnyArgs().Show(default, default);
            spiral.OnHit(pop);
            spiral.OnHit(pop);
            view.Received(1).Show(Vector3.left, Arg.Any<float>());
            spiral.ResetRun(1);
            view.Received(1).Stop();
        }

        [Test]
        public void QuarterCirclesHaveFibonacciRadiiAndReachPastTheScreen()
        {
            var path = new FibonacciSpiral();
            path.Build(1f, 20f, 1.5f);
            var radii = new[] { 1, 1, 2, 3, 5, 8, 13 };
            for (var i = 0; i < radii.Length; i++)
            {
                var start = path.Points[i * FibonacciSpiral.StepsPerQuarter];
                var end = path.Points[(i + 1) * FibonacciSpiral.StepsPerQuarter];
                var center = start.Position + start.Normal * radii[i];
                Assert.That(Vector2.Distance(center, end.Position), Is.EqualTo(radii[i]).Within(0.001f));
                Assert.That(Vector2.Dot(start.Normal, end.Normal), Is.Zero.Within(0.001f));
            }

            var segment = 0;
            Assert.That(path.PositionAt(0f, ref segment), Is.EqualTo(Vector2.zero));
            Assert.That(path.PositionAt(1.5f, ref segment).magnitude, Is.GreaterThanOrEqualTo(20f));
            Assert.That(path.PositionAt(2f, ref segment), Is.EqualTo(path.Points[^1].Position));
        }

        [Test]
        public void ShippedGiftHasThreeLitTipsAndSmoke()
        {
            var asset = AssetDatabase.LoadAssetAtPath<BalloonsConfiguration>("Assets/Configuration/BalloonsConfiguration.asset");
            var settings = asset.GoldenSpiral;
            Assert.That(settings.Tips, Is.EqualTo(3));
            Assert.That(settings.SmokeSeconds, Is.Positive);
            Assert.That(settings.Intensity, Is.Positive);
            Assert.That(settings.Material.shader.name, Is.EqualTo("BalloonParty/Sprite/GoldenSpiral"));
        }
    }
}
