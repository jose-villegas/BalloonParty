using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Haptics;
using NSubstitute;
using NUnit.Framework;
using Shared.Haptics;
using UnityEngine;

namespace BalloonParty.Tests.Haptics
{
    [TestFixture]
    public class HapticSoundPlayerTests
    {
        private ISoundPlayer _sounds;
        private FakePlayer _haptics;
        private HapticsSettings _settings;
        private HapticSoundPlayer _player;

        [SetUp]
        public void SetUp()
        {
            _sounds = Substitute.For<ISoundPlayer>();
            _haptics = new FakePlayer();
            _settings = ScriptableObject.CreateInstance<HapticsSettings>();
            _player = new HapticSoundPlayer(_sounds, _haptics, _settings);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void ACueWithAPulse_Sounds_AndVibrates()
        {
            _settings.TryGetCue(GameSoundId.ItemBomb, out var pulse);
            _sounds.Play(GameSoundId.ItemBomb, Vector3.one, 2, 3, 0.5f).Returns(new SoundHandle(1, 1));

            _player.Play(GameSoundId.ItemBomb, Vector3.one, 2, 3, 0.5f);

            _sounds.Received(1).Play(GameSoundId.ItemBomb, Vector3.one, 2, 3, 0.5f);
            Assert.That(_haptics.Played, Is.EqualTo(new[] { pulse }));
        }

        [Test]
        public void ACueWithoutAPulse_OnlySounds()
        {
            _sounds.Play(GameSoundId.ScoreChime, null).Returns(new SoundHandle(1, 1));
            _player.Play(GameSoundId.ScoreChime, null);

            _sounds.Received(1).Play(GameSoundId.ScoreChime, null, null, 0, 1f);
            Assert.That(_haptics.Played, Is.Empty);
        }

        [Test]
        public void BackgroundHit_PlaysWithoutPulsing()
        {
            _sounds.Play(GameSoundId.BalloonPop, null, background: true).Returns(new SoundHandle(1, 1));
            Assert.IsTrue(_player.Play(GameSoundId.BalloonPop, null, background: true).IsValid);
            Assert.IsEmpty(_haptics.Played);
        }

        [Test]
        public void ThrottledImpact_HasNoExtraPulse()
        {
            _player.Play(GameSoundId.BalloonPop, null);
            Assert.That(_haptics.Played, Is.Empty);
        }

        [Test]
        public void TheRestOfThePlayer_GoesOnToTheSoundService()
        {
            var handle = default(SoundHandle);
            _sounds.IsAlive(handle).Returns(true);

            _player.SetVolumeFactor(handle, 0.3f);
            _player.SetPitch(handle, 1.2f, 0.5f);
            _player.Stop(handle);

            _sounds.Received(1).SetVolumeFactor(handle, 0.3f);
            _sounds.Received(1).SetPitch(handle, 1.2f, 0.5f);
            _sounds.Received(1).Stop(handle);
            Assert.That(_player.IsAlive(handle), Is.True);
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
