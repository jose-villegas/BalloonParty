using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace BalloonParty.Tests.Audio
{
    /// <summary>
    ///     The player's volumes: what a new player hears, what a slider sets, what lasts to the next launch, and how
    ///     a volume reaches the mixer, the shipped one included.
    /// </summary>
    [TestFixture]
    public class AudioVolumesTests
    {
        private const string SettingsPath = "Assets/Configuration/AudioMixerSettings.asset";

        // Keys of their own, so a test never touches the volumes the Editor's player has set.
        private const string TestPrefix = "Test.AudioVolumesTests.";

        [TearDown]
        public void TearDown()
        {
            var store = new PlayerPrefsAudioVolumeStore(TestPrefix);
            foreach (var volume in new[] { AudioVolume.Effects, AudioVolume.Music })
            {
                PlayerPrefs.DeleteKey(store.KeyFor(volume));
            }
        }

        [Test]
        public void NeverSet_EveryVolumeIsFull()
        {
            var volumes = new AudioVolumes(new MemoryStore());

            Assert.That(volumes.Of(AudioVolume.Effects).Value, Is.EqualTo(1f));
            Assert.That(volumes.Of(AudioVolume.Music).Value, Is.EqualTo(1f));
        }

        [Test]
        public void Set_ChangesThatVolumeAlone_AndWritesIt()
        {
            var store = new MemoryStore();
            var volumes = new AudioVolumes(store);

            volumes.Set(AudioVolume.Music, 0.25f);

            Assert.That(volumes.Of(AudioVolume.Music).Value, Is.EqualTo(0.25f));
            Assert.That(volumes.Of(AudioVolume.Effects).Value, Is.EqualTo(1f));
            Assert.That(store.Levels[AudioVolume.Music], Is.EqualTo(0.25f));
            Assert.That(store.Flushes, Is.EqualTo(0), "the device's storage waits for Save");
        }

        [Test]
        public void Set_KeepsAVolumeFromSilentToFull()
        {
            var volumes = new AudioVolumes(new MemoryStore());

            volumes.Set(AudioVolume.Effects, -0.5f);
            Assert.That(volumes.Of(AudioVolume.Effects).Value, Is.EqualTo(0f));

            volumes.Set(AudioVolume.Effects, 3f);
            Assert.That(volumes.Of(AudioVolume.Effects).Value, Is.EqualTo(1f));
        }

        [Test]
        public void Save_WritesTheStoreToTheDevice()
        {
            var store = new MemoryStore();
            var volumes = new AudioVolumes(store);

            volumes.Save();

            Assert.That(store.Flushes, Is.EqualTo(1));
        }

        [Test]
        public void AVolumeSaved_IsWhatTheNextLaunchReads()
        {
            var before = new AudioVolumes(new PlayerPrefsAudioVolumeStore(TestPrefix));
            before.Set(AudioVolume.Effects, 0.3f);
            before.Set(AudioVolume.Music, 0f);
            before.Save();
            before.Dispose();

            var after = new AudioVolumes(new PlayerPrefsAudioVolumeStore(TestPrefix));

            Assert.That(after.Of(AudioVolume.Effects).Value, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(after.Of(AudioVolume.Music).Value, Is.EqualTo(0f), "muted stays muted");
        }

        [Test]
        public void AStoredVolumeOutOfRange_IsReadKeptToSilentToFull()
        {
            var store = new MemoryStore();
            store.Levels[AudioVolume.Music] = 4f;

            var volumes = new AudioVolumes(store);

            Assert.That(volumes.Of(AudioVolume.Music).Value, Is.EqualTo(1f));
        }

        [Test]
        public void TheController_LaysEachVolumeOnTheMixer_AtStartAndOnEveryChange()
        {
            var store = new MemoryStore();
            store.Levels[AudioVolume.Music] = 0.5f;
            var volumes = new AudioVolumes(store);
            var router = new RecordingRouter();
            var controller = new AudioVolumeController(volumes, router);

            controller.Start();
            Assert.That(router.Volumes[AudioVolume.Effects], Is.EqualTo(1f), "the start");
            Assert.That(router.Volumes[AudioVolume.Music], Is.EqualTo(0.5f), "the start");

            volumes.Set(AudioVolume.Effects, 0.2f);
            Assert.That(router.Volumes[AudioVolume.Effects], Is.EqualTo(0.2f), "a change");

            controller.Dispose();
            volumes.Set(AudioVolume.Effects, 0.9f);
            Assert.That(router.Volumes[AudioVolume.Effects], Is.EqualTo(0.2f), "nothing after Dispose");
        }

        [TestCase(1f, 0f)]
        [TestCase(0.5f, -6.02f)]
        [TestCase(0.1f, -20f)]
        [TestCase(0f, -80f)]
        [TestCase(2f, 0f)]
        public void ALevel_IsTheMixersAttenuation_InDecibels(float level, float decibels)
        {
            Assert.That(AudioMixerRouter.DecibelsFor(level), Is.EqualTo(decibels).Within(0.01f));
        }

        // Every sound plays through a group whose volume a slider sets: the sound effects' channels through one, the
        // music through another, each with the parameter the router sets.
        [Test]
        public void TheShippedMixer_HasAGroupAndAParameterForEachVolume()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AudioMixerSettings>(SettingsPath);
            Assert.That(settings, Is.Not.Null, SettingsPath);
            IAudioMixerSettings mixer = settings;

            foreach (var (channel, volume) in new[]
                     {
                         (SfxChannel.Gameplay, AudioVolume.Effects), (SfxChannel.UI, AudioVolume.Effects),
                         (SfxChannel.Stinger, AudioVolume.Effects), (SfxChannel.Music, AudioVolume.Music),
                     })
            {
                var group = mixer.GroupFor(channel);
                Assert.That(group, Is.Not.Null, $"{channel} has a group");
                Assert.That(group.name, Is.EqualTo(volume.ToString()), $"{channel} plays through the {volume} group");
                var param = mixer.VolumeParamFor(volume);
                Assert.That(mixer.Mixer.GetFloat(param, out _), Is.True, $"the mixer exposes '{param}'");
            }
        }

        private sealed class MemoryStore : IAudioVolumeStore
        {
            internal readonly Dictionary<AudioVolume, float> Levels = new();

            internal int Flushes { get; private set; }

            public float Read(AudioVolume volume, float fallback)
            {
                return Levels.TryGetValue(volume, out var level) ? level : fallback;
            }

            public void Write(AudioVolume volume, float level)
            {
                Levels[volume] = level;
            }

            public void Flush()
            {
                Flushes++;
            }
        }

        private sealed class RecordingRouter : IAudioMixerRouter
        {
            internal readonly Dictionary<AudioVolume, float> Volumes = new();

            public AudioMixerGroup GroupFor(SfxChannel channel)
            {
                return null;
            }

            public void SetChannelDucked(SfxChannel channel, bool ducked)
            {
            }

            public void SetVolume(AudioVolume volume, float level)
            {
                Volumes[volume] = level;
            }
        }
    }
}
