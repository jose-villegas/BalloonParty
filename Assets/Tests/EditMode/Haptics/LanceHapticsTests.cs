using System;
using System.Collections.Generic;
using BalloonParty.Haptics;
using BalloonParty.Projectile;
using BalloonParty.Projectile.Controller;
using BalloonParty.Projectile.Model;
using BalloonParty.Shared;
using BalloonParty.Shared.Messages;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using Shared.Haptics;
using UnityEngine;

namespace BalloonParty.Tests.Haptics
{
    /// <summary>A lance's swell lasts as long as it flies to its wall, through the slow motion it flies in.</summary>
    [TestFixture]
    public class LanceHapticsTests
    {
        private const float Speed = 40f;

        // From the middle of the board to its top: 4 units.
        private const int RunMilliseconds = 100;

        private HapticsSettings _settings;
        private FakePlayer _player;
        private ProjectileRegistry _projectiles;
        private IMessageHandler<ProjectileFiredMessage> _fired;
        private IMessageHandler<ProjectileDoomedStartedMessage> _doomed;
        private IProjectileFlightConfig _config;
        private LanceHaptics _haptics;
        private double _now;
        private float _timeScale;

        [SetUp]
        public void SetUp()
        {
            _now = 10.0;
            _timeScale = 1f;
            _settings = ScriptableObject.CreateInstance<HapticsSettings>();
            _player = new FakePlayer();
            _projectiles = new ProjectileRegistry();
            _config = Substitute.For<IProjectileFlightConfig>();
            _config.LimitsClockwise.Returns(new Vector4(4f, 2f, -4f, -2f));
            _config.PierceDischargeTimeScale.Returns(0.4f);
            _config.PierceDischargeTimeScaleDuration.Returns(0.5f);
            _config.LastShieldApproachDuration.Returns(0.8f);
            _config.LastShieldTimeScaleCurve.Returns(AnimationCurve.Constant(0f, 1f, 0.5f));

            var fired = Substitute.For<ISubscriber<ProjectileFiredMessage>>();
            fired.Subscribe(Arg.Do<IMessageHandler<ProjectileFiredMessage>>(handler => _fired = handler),
                    Arg.Any<MessageHandlerFilter<ProjectileFiredMessage>[]>())
                .Returns(Substitute.For<IDisposable>());
            var doomed = Substitute.For<ISubscriber<ProjectileDoomedStartedMessage>>();
            doomed.Subscribe(Arg.Do<IMessageHandler<ProjectileDoomedStartedMessage>>(handler => _doomed = handler),
                    Arg.Any<MessageHandlerFilter<ProjectileDoomedStartedMessage>[]>())
                .Returns(Substitute.For<IDisposable>());

            _haptics = new LanceHaptics(
                _player, _settings, _projectiles, _config, new ProjectileTapResolver(_config), fired, doomed)
            {
                Clock = () => _now,
                TimeScale = () => _timeScale
            };
            _haptics.Start();
        }

        [TearDown]
        public void TearDown()
        {
            _haptics.Dispose();
            UnityEngine.Object.DestroyImmediate(_settings);
        }

        [Test]
        public void ALanceArmedInFlight_SwellsForItsRunToTheWall()
        {
            _haptics.OnLanceArmedAt(Shot(), Vector3.zero);

            AssertSwells(RunMilliseconds);
        }

        [Test]
        public void ALanceArmedInTheThrower_SwellsAsItIsFired_AndOnce()
        {
            var shot = Shot();

            _haptics.OnLanceArmed(shot);
            Assert.That(_player.Played, Is.Empty);

            _fired.Handle(new ProjectileFiredMessage(shot, new Vector3(0f, -4f, 0f), Vector3.up));
            _fired.Handle(new ProjectileFiredMessage(shot, new Vector3(0f, -4f, 0f), Vector3.up));

            AssertSwells(2 * RunMilliseconds);
        }

        [Test]
        public void AnOrdinaryShot_SwellsForNothing()
        {
            var shot = Shot();

            _fired.Handle(new ProjectileFiredMessage(shot, Vector3.zero, Vector3.up));
            _doomed.Handle(new ProjectileDoomedStartedMessage(shot, Vector3.zero));

            Assert.That(_player.Played, Is.Empty);
        }

        [Test]
        public void InSlowMotion_TheSwellIsAsMuchLonger()
        {
            _timeScale = 0.5f;

            _haptics.OnLanceArmedAt(Shot(), Vector3.zero);

            AssertSwells(2 * RunMilliseconds);
        }

        [Test]
        public void ALanceRearmedAtItsWall_SwellsThroughTheDischargesDip()
        {
            _haptics.OnLanceRearmed(Shot(), Vector3.zero);

            AssertSwells(250);
        }

        [Test]
        public void ARunLongerThanTheDip_FliesTheRestAtFullSpeed()
        {
            Assert.That(LanceFlight.RunSeconds(0.5f, 0.4f, 0.5f), Is.EqualTo(0.8f).Within(0.0001f));
        }

        [Test]
        public void ALanceTurningToItsLastBreath_StartsItsSwellOver_AtTheGlidesLength()
        {
            var shot = Shot();
            _projectiles.Load(shot, null);
            _projectiles.Launch(shot);
            _haptics.OnLanceArmedAt(shot, Vector3.zero);

            _now += 0.05;
            _doomed.Handle(new ProjectileDoomedStartedMessage(shot, Vector3.zero));

            Assert.That(_player.Played, Has.Count.EqualTo(2));
            Assert.That(_player.Played[1].Milliseconds, Is.EqualTo(1600).Within(10), "0.8 s at half speed");
        }

        [Test]
        public void ALastBreathAfterTheLancesRun_SwellsForNothingMore()
        {
            var shot = Shot();
            _haptics.OnLanceArmedAt(shot, Vector3.zero);

            _now += 0.2;
            _doomed.Handle(new ProjectileDoomedStartedMessage(shot, Vector3.zero));

            AssertSwells(RunMilliseconds);
        }

        private static ProjectileModel Shot()
        {
            return new ProjectileModel { Speed = Speed, Direction = Vector3.up };
        }

        private void AssertSwells(int milliseconds)
        {
            Assert.That(_player.Played, Has.Count.EqualTo(1));
            Assert.That(_player.Played[0].Primitive, Is.EqualTo(HapticPrimitive.Swell));
            Assert.That(_player.Played[0].Strength, Is.EqualTo(_settings.LanceStrength));
            Assert.That(_player.Played[0].Milliseconds, Is.EqualTo(milliseconds).Within(1));
        }

        private sealed class FakePlayer : IHapticPlayer
        {
            internal readonly List<HapticPulse> Played = new();

            public void Play(in HapticPulse pulse)
            {
                Played.Add(pulse);
            }
        }
    }
}
