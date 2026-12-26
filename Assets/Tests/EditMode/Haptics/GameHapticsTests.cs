using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Haptics;
using NUnit.Framework;
using Shared.Haptics;
using UnityEngine;
using DeviceHaptics = Shared.Haptics.Haptics;

namespace BalloonParty.Tests.Haptics
{
    /// <summary>
    ///     The player's vibration strength: kept between launches, laid on every pulse, and the slider's pulse at most
    ///     once per interval as it moves.
    /// </summary>
    [TestFixture]
    public class GameHapticsTests
    {
        private const float Interval = 0.15f;

        private FakeOutput _output;
        private FakeStore _store;
        private HapticsSettings _settings;
        private double _now;

        [SetUp]
        public void SetUp()
        {
            _output = new FakeOutput();
            _store = new FakeStore();
            _settings = ScriptableObject.CreateInstance<HapticsSettings>();
            _now = 10.0;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void AStrengthNeverSet_IsFull()
        {
            var haptics = Make();

            Assert.That(haptics.Level.Value, Is.EqualTo(1f));
        }

        [Test]
        public void TheStrengthKept_IsReadBack_AndScalesEveryPulse()
        {
            _store.Level = 0.5f;
            var haptics = Make();

            haptics.Play(new HapticPulse(HapticPrimitive.Click, 0.8f, 30));

            Assert.That(haptics.Level.Value, Is.EqualTo(0.5f));
            Assert.That(_output.Scales, Is.EqualTo(new[] { 0.4f }).Within(0.0001f));
        }

        [Test]
        public void SettingTheStrength_KeepsItToZeroToOne_AndWritesIt()
        {
            var haptics = Make();

            haptics.Set(1.7f);
            Assert.That(_store.Level, Is.EqualTo(1f));

            haptics.Set(-0.2f);
            Assert.That(haptics.Level.Value, Is.EqualTo(0f));
            Assert.That(_store.Level, Is.EqualTo(0f));
        }

        [Test]
        public void AtZero_NothingVibrates()
        {
            var haptics = Make();

            haptics.Set(0f);
            haptics.Play(new HapticPulse(HapticPrimitive.Thud, 1f, 200));
            haptics.Preview();

            Assert.That(_output.Scales, Is.Empty);
        }

        [Test]
        public void TheSlidersPulse_PlaysAtTheNewStrength_AtMostOncePerInterval()
        {
            var haptics = Make();

            haptics.Set(0.5f);
            haptics.Preview();
            _now += Interval * 0.5;
            haptics.Set(0.6f);
            haptics.Preview();
            _now += Interval;
            haptics.Set(0.7f);
            haptics.Preview();

            Assert.That(_output.Scales, Is.EqualTo(new[] { 0.5f, 0.7f }).Within(0.0001f));
        }

        [Test]
        public void Save_FlushesTheStore()
        {
            var haptics = Make();

            haptics.Save();

            Assert.That(_store.Flushes, Is.EqualTo(1));
        }

        [Test]
        public void LightContactsShareAnInterval_AndRewardsBreakThrough()
        {
            var haptics = Make();
            Assert.IsTrue(_settings.TryGetCue(GameSoundId.BalloonPop, out var pop));
            Assert.IsTrue(_settings.TryGetCue(GameSoundId.WallHit, out var rail));
            Assert.IsTrue(_settings.TryGetCue(GameSoundId.BalloonPopGolden, out var gold));
            haptics.Play(pop);
            _now += 0.06;
            haptics.Play(rail);
            haptics.Play(_settings.ChainPop);
            haptics.Play(gold);
            _now += 0.25;
            haptics.Play(rail);
            Assert.That(_output.Scales, Is.EqualTo(new[] { pop.Strength, gold.Strength, rail.Strength }));
            Assert.That(_settings.TryGetCue((GameSoundId)9999, out _), Is.False);
        }

        [Test]
        public void PhysicalContactsAndRewardsPulse_ScoreAndAmbientCuesStayQuiet()
        {
            foreach (var often in new[]
                     {
                         GameSoundId.ScoreChime, GameSoundId.StreakStep, GameSoundId.ProjectileDeath,
                         GameSoundId.LevelUp, GameSoundId.LevelAscend,
                         GameSoundId.HeartDrain, GameSoundId.DangerWarn
                     })
            {
                Assert.That(_settings.TryGetCue(often, out _), Is.False, often.ToString());
            }

            foreach (var moment in new[]
                     {
                         GameSoundId.BalloonPop, GameSoundId.BalloonPopSilver, GameSoundId.BalloonPopGold,
                         GameSoundId.BalloonPopLuckyWrap, GameSoundId.BalloonDeflectTough, GameSoundId.ShotFired,
                         GameSoundId.BalloonDeflectUnbreakable, GameSoundId.MushroomBounce, GameSoundId.WallHit,
                         GameSoundId.BalloonPopTough, GameSoundId.BalloonPopTougher, GameSoundId.BalloonPopUnbreakable,
                         GameSoundId.BalloonPopRainbow, GameSoundId.BalloonPopGolden,
                         GameSoundId.BalloonDeflectGolden, GameSoundId.BalloonDeflectDisco, GameSoundId.ItemBomb,
                         GameSoundId.ItemLaser, GameSoundId.ItemSnipe, GameSoundId.UiConfirm
                     })
            {
                Assert.That(_settings.TryGetCue(moment, out _), Is.True, moment.ToString());
            }
        }

        private GameHaptics Make()
        {
            return new GameHaptics(_store, _settings, new DeviceHaptics(_output, () => _now), () => _now);
        }

        private sealed class FakeOutput : IHapticsOutput
        {
            internal readonly List<float> Scales = new();

            public bool Supported => true;

            public void Play(HapticPrimitive primitive, float scale, int milliseconds)
            {
                Scales.Add(scale);
            }
        }

        private sealed class FakeStore : IVibrationStore
        {
            internal float? Level;

            internal int Flushes { get; private set; }

            public float Read(float fallback)
            {
                return Level ?? fallback;
            }

            public void Write(float level)
            {
                Level = level;
            }

            public void Flush()
            {
                Flushes++;
            }
        }
    }
}
