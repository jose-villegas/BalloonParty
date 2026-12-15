using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Haptics;
using NSubstitute;
using NUnit.Framework;
using Shared.Haptics;
using UnityEngine;

namespace BalloonParty.Tests.Haptics
{
    /// <summary>Every sound cue goes on to the sound service, and the ones with a pulse vibrate as they are asked for.</summary>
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
            _settings.TryGetCue(GameSoundId.HeartDrain, out var pulse);

            _player.Play(GameSoundId.HeartDrain, Vector3.one, 2, 3, 0.5f);

            _sounds.Received(1).Play(GameSoundId.HeartDrain, Vector3.one, 2, 3, 0.5f);
            Assert.That(_haptics.Played, Is.EqualTo(new[] { pulse }));
        }

        [Test]
        public void ACueWithoutAPulse_OnlySounds()
        {
            _player.Play(GameSoundId.ShotFired, null);

            _sounds.Received(1).Play(GameSoundId.ShotFired, null, null, 0, 1f);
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
