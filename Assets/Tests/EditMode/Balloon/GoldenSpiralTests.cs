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
        public void OffCentreTipSurvivesItsFirstExitAndReturnsBeforeRetiring()
        {
            var path = new FibonacciSpiral();
            var size = new Vector2(5.2f, 9.6f);
            var halfBounds = size * 0.5f + Vector2.one * 1.1f;
            path.Build(0.18f, size.magnitude + 1.1f, 1.48f);
            var center = new Vector3(2f, 4f, 0f);
            var arm = Matrix4x4.TRS(center, Quaternion.Euler(0f, 0f, 225f), Vector3.one);
            var exit = path.LastExitTime(arm, halfBounds);
            var segment = 0;
            var outside = arm.MultiplyPoint3x4(path.PositionAt(0.65f, ref segment));
            Assert.That(outside.x, Is.GreaterThan(halfBounds.x));
            var back = arm.MultiplyPoint3x4(path.PositionAt(1.22f, ref segment));
            Assert.That(Mathf.Abs(back.x), Is.LessThan(size.x * 0.5f));
            Assert.That(Mathf.Abs(back.y), Is.LessThan(size.y * 0.5f));
            Assert.That(exit, Is.GreaterThan(1.22f).And.LessThan(1.48f));
            var final = arm.MultiplyPoint3x4(path.PositionAt(exit, ref segment));
            Assert.That(final.x, Is.EqualTo(halfBounds.x).Within(0.001f));

            var other = Matrix4x4.TRS(center, Quaternion.Euler(0f, 0f, 345f), Vector3.one);
            Assert.That(path.LastExitTime(other, halfBounds), Is.LessThan(1.22f));
        }

        [Test]
        public void SegmentGrazingACornerCountsEvenWhenBothSamplesAreOutside()
        {
            var path = new FibonacciSpiral();
            path.Build(1f, 0.01f, 1f);
            var step = path.Points[1].Position;
            // The one segment enters at the left edge a quarter of the way along and
            // leaves through the top three quarters of the way along.
            var arm = Matrix4x4.Translate(new Vector3(-1f - step.x * 0.25f, 1f - step.y * 0.75f, 0f));
            Assert.That(path.LastExitTime(arm, Vector2.one), Is.EqualTo(0.75f).Within(0.0001f));
        }

        [Test]
        public void FullyVisibleAndFullyHiddenPathsUseTheirRespectiveEndpoints()
        {
            var path = new FibonacciSpiral();
            path.Build(0.1f, 0.5f, 1.5f);
            Assert.That(path.LastExitTime(Matrix4x4.identity, Vector2.one), Is.EqualTo(1.5f));
            Assert.That(path.LastExitTime(Matrix4x4.Translate(Vector3.right * 3f), Vector2.one), Is.Zero);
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
