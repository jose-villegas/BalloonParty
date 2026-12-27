using System.Reflection;
using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.Audio
{
    [TestFixture]
    public class SoundBankConfigurationTests
    {
        private SoundBankConfiguration _config;
        private AudioClip _clip;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<SoundBankConfiguration>();
            _clip = AudioClip.Create("test", 1, 1, 44100, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
            Object.DestroyImmediate(_clip);
        }

        [Test]
        public void ShippedBank_HasPlayableEffectsAndSeparateMusicLoops()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBankConfiguration>("Assets/Configuration/SoundBankConfiguration.asset");
            var loops = new System.Collections.Generic.HashSet<AudioClip>();
            foreach (GameSoundId id in System.Enum.GetValues(typeof(GameSoundId)))
            {
                if (id is GameSoundId.None or GameSoundId.CruiseLoopStop)
                {
                    continue;
                }

                Assert.IsTrue(bank.TryGet(id, out var entry), id.ToString());
                Assert.That(entry.Clips, Has.None.Null, id.ToString());
                Assert.That(entry.VolumeRange.y, Is.InRange(0.01f, 1f), id.ToString());
                if (id == GameSoundId.LaunchMusic)
                {
                    var path = AssetDatabase.GetAssetPath(entry.Clips[0]);
                    Assert.AreEqual("67c7bcef3c2284286be1c2de611de45b", AssetDatabase.AssetPathToGUID(path));
                }
                else if (entry.Channel == SfxChannel.Music)
                {
                    Assert.IsTrue(entry.Loop);
                    Assert.AreEqual(0f, entry.VolumeRange.x);
                    Assert.Greater(entry.FadeOutSeconds, 0f);
                    Assert.Greater(entry.Clips[0].length, 20f);
                    Assert.IsTrue(loops.Add(entry.Clips[0]));
                }
            }

            Assert.AreEqual(8, loops.Count);
        }

        [TestCase("WaterSurge")]
        [TestCase("GrassRustle")]
        [TestCase("SkyGust")]
        public void Disturbance_PlaysOneUntunedEffectWithTimeToSettle(string cue)
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBankConfiguration>("Assets/Configuration/SoundBankConfiguration.asset");
            Assert.IsTrue(bank.TryGet(System.Enum.Parse<GameSoundId>(cue), out var surge));
            Assert.AreEqual(SfxChannel.Gameplay, surge.Channel);
            Assert.AreEqual(MelodicMode.None, surge.MelodicMode);
            Assert.IsFalse(surge.Loop);
            Assert.AreEqual(1, surge.MaxConcurrentVoices);
            Assert.AreEqual(ClipPickMode.Random, surge.ClipPickMode);
            Assert.Greater(surge.Clips.Count, 1);
            foreach (var clip in surge.Clips)
            {
                Assert.Greater(surge.CooldownSeconds, clip.length / surge.PitchRange.x);
            }
        }

        [Test]
        public void FrequentPops_KeepMaterialVariationsIndependentOfTheMelody()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBankConfiguration>("Assets/Configuration/SoundBankConfiguration.asset");
            var picker = new VariationPicker(new System.Random(5), bank.MelodicScale, bank.MelodicRootSemitone);
            foreach (var id in new[] { GameSoundId.BalloonPop, GameSoundId.BalloonPopTough, GameSoundId.BalloonPopTougher,
                         GameSoundId.BalloonPopUnbreakable, GameSoundId.BalloonPopRainbow })
            {
                Assert.IsTrue(bank.TryGet(id, out var entry));
                Assert.AreEqual(MelodicMode.ScaleWalkUp, entry.MelodicMode);
                var skin = entry.Layers[0];
                Assert.IsTrue(skin.IgnoreShotOffset);
                Assert.AreEqual(MelodicMode.None, skin.MelodicMode);
                Assert.That(skin.Clips, Has.None.Null);
                AudioClip previous = null;
                for (var i = 0; i < 16; i++)
                {
                    var context = new PickContext(i, 0, 0, 0f);
                    picker.Pick(id, entry, context);
                    var hit = picker.PickLayer(id, skin, context);
                    Assert.AreNotSame(previous, hit.Clip);
                    Assert.That(hit.Pitch, Is.InRange(0.95f, 1.05f));
                    previous = hit.Clip;
                }
            }
        }

        [Test]
        public void ScoreArrival_UsesOneShortUntunedSoundPerGroup()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBankConfiguration>("Assets/Configuration/SoundBankConfiguration.asset");
            Assert.IsTrue(bank.TryGet(GameSoundId.ScoreChime, out var entry));
            Assert.AreEqual(MelodicMode.None, entry.MelodicMode);
            Assert.AreEqual(1, entry.MaxConcurrentVoices);
            Assert.GreaterOrEqual(entry.CooldownSeconds, 0.5f);
            Assert.IsEmpty(entry.Layers);
            foreach (var clip in entry.Clips)
            {
                Assert.Less(clip.length, 0.15f);
            }
        }

        [Test]
        public void LuckyWrapHasItsOwnPlayableOpeningAndBothReleases()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBankConfiguration>("Assets/Configuration/SoundBankConfiguration.asset");
            Assert.IsTrue(bank.TryGet(GameSoundId.BalloonPopLuckyWrap, out var pop));
            Assert.IsFalse(pop.Loop);
            Assert.AreEqual("lucky-wrap", pop.Clips[0].name);
            Assert.Greater(pop.Clips[0].length, 0f);
            Assert.IsTrue(bank.TryGet(GameSoundId.BalloonPopSilver, out var silver));
            Assert.IsTrue(bank.TryGet(GameSoundId.BalloonPopGold, out var gold));
            Assert.IsNotNull(silver.Clips[0]);
            Assert.IsNotNull(gold.Clips[0]);
            Assert.Less(pop.VolumeRange.y, silver.VolumeRange.x);
            Assert.Less(silver.VolumeRange.y, gold.VolumeRange.x);
        }

        [Test]
        public void TryGet_AuthoredEntryWithClips_ReturnsTrueWithMatchingEntry()
        {
            var entry = CreateEntry(withClip: true);
            SetEntry(GameSoundId.BalloonPop, entry);

            var found = _config.TryGet(GameSoundId.BalloonPop, out var result);

            Assert.IsTrue(found);
            Assert.AreSame(entry, result);
        }

        [Test]
        public void TryGet_EntryWithoutClips_ReturnsFalse()
        {
            // Unity instantiates default (empty) entries for unauthored array slots, so an
            // entry with no clips is the runtime signal for "not a playable sound".
            SetEntry(GameSoundId.BalloonPop, CreateEntry(withClip: false));

            var found = _config.TryGet(GameSoundId.BalloonPop, out var result);

            Assert.IsFalse(found);
            Assert.IsNull(result);
        }

        [Test]
        public void TryGet_UnauthoredSlot_ReturnsFalse()
        {
            SetEntry(GameSoundId.BalloonPop, CreateEntry(withClip: true));

            var found = _config.TryGet(GameSoundId.ShotFired, out var result);

            Assert.IsFalse(found);
            Assert.IsNull(result);
        }

        [Test]
        public void TryGet_NoneId_ReturnsFalse()
        {
            SetEntry(GameSoundId.BalloonPop, CreateEntry(withClip: true));

            var found = _config.TryGet(GameSoundId.None, out var result);

            Assert.IsFalse(found);
            Assert.IsNull(result);
        }

        [Test]
        public void TryGet_OutOfRangeId_ReturnsFalse()
        {
            SetEntry(GameSoundId.BalloonPop, CreateEntry(withClip: true));

            var found = _config.TryGet((GameSoundId)9999, out var result);

            Assert.IsFalse(found);
            Assert.IsNull(result);
        }

        private SfxEntry CreateEntry(bool withClip)
        {
            var entry = new SfxEntry();
            if (withClip)
            {
                SetField(entry, "_clips", new[] { _clip });
            }

            return entry;
        }

        private void SetEntry(GameSoundId id, SfxEntry entry)
        {
            var entries = new SfxEntry[System.Enum.GetValues(typeof(GameSoundId)).Length];
            entries[(int)id] = entry;
            SetField(_config, "_entries", entries);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance)!
                .SetValue(target, value);
        }
    }
}
