using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Reward;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Shared.Messages;
using BalloonParty.Shared.Pause;
using BalloonParty.Slots.Capabilities;
using NSubstitute;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.Balloon
{
    public class RewardPopSlowMotionTests
    {
        private readonly RewardBalloonSettings _settings = new();
        private ITimeScaleClaims _claims;
        private RewardPopSlowMotion _motion;

        [SetUp]
        public void SetUp()
        {
            var config = Substitute.For<IBalloonsConfiguration>();
            config.RewardBalloons.Returns(_settings);
            _claims = Substitute.For<ITimeScaleClaims>();
            _motion = new RewardPopSlowMotion(null, null, config, _claims);
        }

        [TearDown]
        public void TearDown()
        {
            _motion.Dispose();
        }

        [Test]
        public void ShippedPopIsVisibleEvenDuringAPierceDischarge()
        {
            var balloons = AssetDatabase.LoadAssetAtPath<BalloonsConfiguration>("Assets/Configuration/BalloonsConfiguration.asset");
            var shot = AssetDatabase.LoadAssetAtPath<ProjectileFlightConfig>("Assets/Configuration/ProjectileFlightConfig.asset");
            var pop = balloons.RewardBalloons;
            Assert.That(pop.PopSlowMoSeconds, Is.Positive);
            Assert.That(pop.PopSlowMoTimeScale, Is.Positive.And.LessThan(shot.PierceDischargeTimeScale));
        }

        [TestCase(BalloonType.Disco)]
        [TestCase(BalloonType.Golden)]
        [TestCase(BalloonType.LuckyWrap)]
        public void PopSlowsImmediatelyAndEasesBackOnTheUnscaledClock(BalloonType type)
        {
            _motion.OnHit(Hit(type));
            _claims.Received(1).Claim(TimeScaleSource.RewardPop, _settings.PopSlowMoTimeScale);
            _motion.Advance(0f);
            Assert.AreEqual(_settings.PopSlowMoTimeScale, _motion.Scale);
            _motion.Advance(_settings.PopSlowMoSeconds / 2f);
            Assert.That(_motion.Scale, Is.GreaterThan(_settings.PopSlowMoTimeScale).And.LessThan(1f));
            _motion.Advance(_settings.PopSlowMoSeconds / 2f);
            Assert.AreEqual(1f, _motion.Scale);
            _claims.Received(1).Release(TimeScaleSource.RewardPop);
        }

        [Test]
        public void DeflectsOtherRewardsAndNormalPopsLeaveTimeAlone()
        {
            _motion.OnHit(Hit(BalloonType.Golden, HitOutcome.Deflect));
            _motion.OnHit(Hit(BalloonType.Heart));
            _motion.OnHit(Hit(BalloonType.Nuke));
            _motion.OnHit(Hit(BalloonType.Simple));
            _claims.DidNotReceiveWithAnyArgs().Claim(default, default);
        }

        [Test]
        public void ChainedPopsRefreshOneClaimAndResetReleasesIt()
        {
            _motion.OnHit(Hit(BalloonType.Disco));
            _motion.Advance(_settings.PopSlowMoSeconds * 0.75f);
            _motion.OnHit(Hit(BalloonType.LuckyWrap));
            Assert.AreEqual(_settings.PopSlowMoTimeScale, _motion.Scale);
            _motion.Advance(_settings.PopSlowMoSeconds / 2f);
            _claims.DidNotReceive().Release(TimeScaleSource.RewardPop);
            _motion.ResetRun(1);
            _motion.Advance(1f);
            _claims.Received(1).Release(TimeScaleSource.RewardPop);
            Assert.AreEqual(1f, _motion.Scale);
        }

        private static ActorHitMessage Hit(BalloonType type, HitOutcome outcome = HitOutcome.Pop)
        {
            var model = Substitute.For<IBalloonModel>();
            model.TypeName.Returns(type);
            return new ActorHitMessage(model, Vector3.zero, Vector3.up, outcome);
        }
    }
}
