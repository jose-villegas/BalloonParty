using System;
using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Haptics;
using BalloonParty.Projectile.Model;
using BalloonParty.Shared.Messages;
using BalloonParty.Slots.Capabilities;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using Shared.Haptics;
using UnityEngine;

namespace BalloonParty.Tests.Haptics
{
    /// <summary>A lightning chain clicks along its pops, spaced out however fast they come.</summary>
    [TestFixture]
    public class ChainPopHapticsTests
    {
        private HapticsSettings _settings;
        private FakePlayer _player;
        private IMessageHandler<ActorHitMessage> _hits;
        private ChainPopHaptics _haptics;
        private ProjectileModel _ball;
        private double _now;

        [SetUp]
        public void SetUp()
        {
            _now = 10.0;
            _player = new FakePlayer();
            _settings = ScriptableObject.CreateInstance<HapticsSettings>();
            var hits = Substitute.For<ISubscriber<ActorHitMessage>>();
            hits.Subscribe(Arg.Do<IMessageHandler<ActorHitMessage>>(handler => _hits = handler),
                    Arg.Any<MessageHandlerFilter<ActorHitMessage>[]>())
                .Returns(Substitute.For<IDisposable>());
            _ball = new ProjectileModel();
            var focus = new ShotFocus(() => (float)_now);
            focus.Fire(_ball);
            _haptics = new ChainPopHaptics(hits, _player, _settings, focus, () => _now);
            _haptics.Start();
        }

        [TearDown]
        public void TearDown()
        {
            _haptics.Dispose();
            UnityEngine.Object.DestroyImmediate(_settings);
        }

        [Test]
        public void AFastChain_ClicksNoMoreOftenThanTheInterval()
        {
            var clickTimes = new List<double>();
            for (var pop = 0; pop < 12; pop++)
            {
                var before = _player.Played.Count;
                Hit(DamageFlags.Chain, HitOutcome.Pop);
                if (_player.Played.Count > before)
                {
                    clickTimes.Add(_now);
                }

                _now += 0.05;
            }

            Assert.That(clickTimes, Has.Count.EqualTo(6), "every second pop, the pops 50 ms apart");
            for (var i = 1; i < clickTimes.Count; i++)
            {
                Assert.That(clickTimes[i] - clickTimes[i - 1], Is.GreaterThanOrEqualTo(_settings.ChainPopIntervalSeconds));
            }

            Assert.That(_player.Played, Has.All.EqualTo(_settings.ChainPop));
        }

        [Test]
        public void OnlyTheChainsPops_Click()
        {
            Hit(DamageFlags.DirectHit, HitOutcome.Pop);
            Hit(DamageFlags.Ripple, HitOutcome.Pop);
            Hit(DamageFlags.Chain, HitOutcome.PassThrough);
            _now += 2;
            Hit(DamageFlags.Chain, HitOutcome.Pop);

            Assert.That(_player.Played, Is.Empty);
        }

        [Test]
        public void TheChainsClicks_AreSofterThanItsCrack()
        {
            _settings.TryGetCue(BalloonParty.Audio.GameSoundId.ItemLightning, out var crack);

            Assert.That(_settings.ChainPop.Strength, Is.GreaterThan(0f).And.LessThan(crack.Strength));
        }

        private void Hit(DamageFlags flags, HitOutcome outcome)
        {
            _hits.Handle(new ActorHitMessage(null, Vector3.zero, Vector3.zero, outcome, new DamageContext(1, flags, projectile: _ball)));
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
