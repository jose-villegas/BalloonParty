using BalloonParty.Audio;
using NUnit.Framework;

namespace BalloonParty.Tests.Audio
{
    [TestFixture]
    public class SfxThrottleGateTests
    {
        private float _now;

        [SetUp]
        public void SetUp()
        {
            _now = 0f;
        }

        [Test]
        public void TryPass_FirstCall_Passes()
        {
            var gate = new SfxThrottleGate(() => _now, coalesceWindowSeconds: 1f, maxBurstPerWindow: 3);

            var passed = gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0.1f, out var burstIndex, out var gain);

            Assert.IsTrue(passed);
            Assert.AreEqual(1f, gain);
            Assert.AreEqual(0, burstIndex);
        }

        [Test]
        public void TryPass_WithinCooldown_IsBlocked()
        {
            var gate = new SfxThrottleGate(() => _now, coalesceWindowSeconds: 1f, maxBurstPerWindow: 10);
            gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0.1f, out _, out _);

            _now = 0.05f;
            var passed = gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0.1f, out var burstIndex, out _);

            Assert.IsFalse(passed);
            Assert.AreEqual(0, burstIndex);
        }

        [Test]
        public void TryPass_AfterCooldownElapses_Passes()
        {
            var gate = new SfxThrottleGate(() => _now, coalesceWindowSeconds: 1f, maxBurstPerWindow: 10);
            gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0.1f, out _, out _);

            _now = 0.2f;
            var passed = gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0.1f, out _, out _);

            Assert.IsTrue(passed);
        }

        [Test]
        public void TryPass_WithinWindow_BurstIndexIncrements()
        {
            var gate = new SfxThrottleGate(() => _now, coalesceWindowSeconds: 1f, maxBurstPerWindow: 10);

            gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0f, out var burst0, out _);
            _now = 0.1f;
            gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0f, out var burst1, out _);
            _now = 0.2f;
            gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0f, out var burst2, out _);

            Assert.AreEqual(0, burst0);
            Assert.AreEqual(1, burst1);
            Assert.AreEqual(2, burst2);
        }

        [Test]
        public void TryPass_BurstCapReached_OverflowIsDropped()
        {
            var gate = new SfxThrottleGate(() => _now, coalesceWindowSeconds: 1f, maxBurstPerWindow: 2);

            gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0f, out _, out _);
            _now = 0.1f;
            gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0f, out _, out _);

            _now = 0.2f;
            var passed = gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0f, out var burstIndex, out _);

            Assert.IsFalse(passed);
            Assert.AreEqual(0, burstIndex);
        }

        [Test]
        public void TryPass_AfterWindowElapses_BurstIndexResets()
        {
            var gate = new SfxThrottleGate(() => _now, coalesceWindowSeconds: 1f, maxBurstPerWindow: 2);

            gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0f, out _, out _);
            _now = 0.1f;
            gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0f, out _, out _);

            _now = 1.5f;
            var passed = gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 0f, out var burstIndex, out _);

            Assert.IsTrue(passed);
            Assert.AreEqual(0, burstIndex);
        }

        [Test]
        public void Reset_ClearsCooldownAndBurstState()
        {
            var gate = new SfxThrottleGate(() => _now, coalesceWindowSeconds: 1f, maxBurstPerWindow: 1);
            gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 10f, out _, out _);

            gate.Reset();
            _now = 0.01f;
            var passed = gate.TryPass(GameSoundId.BalloonPop, cooldownSeconds: 10f, out var burstIndex, out var gain);

            Assert.IsTrue(passed);
            Assert.AreEqual(1f, gain);
            Assert.AreEqual(0, burstIndex);
        }

        [Test]
        public void MixedBoardBurst_LeavesSpaceForRewards_AndRecovers()
        {
            var gate = new SfxThrottleGate(() => _now, 0.06f, 4);
            Assert.IsTrue(gate.TryPass(GameSoundId.BalloonPop, 0f, out _, out var first));
            Assert.IsFalse(gate.TryPass(GameSoundId.BalloonPopRainbow, 0f, out _, out _));
            Assert.IsTrue(gate.TryPass(GameSoundId.WallHit, 0f, out _, out var second));
            Assert.Less(second, first);
            Assert.IsFalse(gate.TryPass(GameSoundId.BalloonDeflectNuke, 0f, out _, out _));
            Assert.IsTrue(gate.TryPass(GameSoundId.BalloonPopNuke, 0f, out _, out var reward));
            Assert.AreEqual(1f, reward);
            Assert.IsFalse(gate.TryPass(GameSoundId.ScoreChime, 0f, out _, out _));
            Assert.IsTrue(gate.TryPass(GameSoundId.DiscoWaveTick, 0f, out _, out var tick));
            Assert.Less(tick, 0.25f);
            _now = 2f;
            Assert.IsTrue(gate.TryPass(GameSoundId.BalloonPop, 0f, out _, out var recovered));
            Assert.AreEqual(1f, recovered, 0.001f);
        }

        [Test]
        public void DenseVolley_PreservesMaterialHits_AndLeavesScoreForAGap()
        {
            var gate = new SfxThrottleGate(() => _now, 0.06f, 4);
            gate.TryPass(GameSoundId.ShotFired, 0f, out _, out _);
            var pops = 0;
            var notes = 0;
            var trails = 0;
            for (var i = 0; i < 120; i++)
            {
                _now = i / 120f;
                var pop = i % 2 == 0 ? GameSoundId.BalloonPop : GameSoundId.BalloonPopTough;
                if (gate.TryPass(pop, 0f, out _, out _, out var materialOnly))
                {
                    pops++;
                    if (!materialOnly)
                    {
                        notes++;
                    }
                }

                if (gate.TryPass(GameSoundId.ScoreChime, 0.55f, out _, out _))
                {
                    trails++;
                }
            }

            Assert.That(pops, Is.InRange(10, 14));
            Assert.AreEqual(1, notes);
            Assert.Zero(trails);
            _now = 1.2f;
            Assert.IsTrue(gate.TryPass(GameSoundId.ScoreChime, 0.55f, out _, out _));
        }

        [Test]
        public void ContinuousArrivals_OnlySoundOnce_UntilAQuietGap()
        {
            var gate = new SfxThrottleGate(() => _now, 0.06f, 4);
            Assert.IsTrue(gate.TryPass(GameSoundId.ScoreChime, 0.55f, out _, out _));
            for (var i = 1; i <= 30; i++)
            {
                _now += 0.27f;
                Assert.IsFalse(gate.TryPass(GameSoundId.ScoreChime, 0.55f, out _, out _));
            }

            _now += 0.56f;
            Assert.IsTrue(gate.TryPass(GameSoundId.ScoreChime, 0.55f, out _, out _));
            gate.Reset();
            Assert.IsTrue(gate.TryPass(GameSoundId.ScoreChime, 0.55f, out _, out _));
        }

        [Test]
        public void SpacedChain_GetsOnlyOneNoteEvenAfterLongGaps()
        {
            var gate = new SfxThrottleGate(() => _now, 0.06f, 4);
            gate.TryPass(GameSoundId.ShotFired, 0f, out _, out _);
            for (var i = 0; i < 10; i++)
            {
                var id = i % 2 == 0 ? GameSoundId.BalloonPop : GameSoundId.BalloonPopRainbow;
                Assert.IsTrue(gate.TryPass(id, 0f, out _, out _, out var materialOnly));
                Assert.AreEqual(i > 0, materialOnly);
                _now += 0.65f;
            }

            gate.TryPass(GameSoundId.ShotFired, 0f, out _, out _);
            Assert.IsTrue(gate.TryPass(GameSoundId.BalloonPopTough, 0f, out _, out _, out var nextGroup));
            Assert.IsFalse(nextGroup);
        }

        [Test]
        public void OldBallCannotTakeTheNewShotsNoteOrCooldown()
        {
            var gate = new SfxThrottleGate(() => _now, 0.06f, 4);
            gate.TryPass(GameSoundId.ShotFired, 0f, out _, out _);
            Assert.IsTrue(gate.TryPass(GameSoundId.BalloonPop, 0.042f, out _, out var quiet, out var dry, background: true));
            Assert.IsTrue(dry);
            Assert.IsFalse(gate.TryPass(GameSoundId.WallHit, 0f, out _, out _, out _, background: true));
            Assert.IsTrue(gate.TryPass(GameSoundId.BalloonPop, 0.042f, out _, out var gain, out var first));
            Assert.IsFalse(first);
            Assert.Less(quiet, gain);
            Assert.AreEqual(1f, gain);
        }

        [Test]
        public void ResetClearsReservationsAndUnspentNote()
        {
            var gate = new SfxThrottleGate(() => _now, 0.06f, 4);
            gate.TryPass(GameSoundId.ShotFired, 0f, out _, out _);
            gate.TryPass(GameSoundId.LevelUp, 0f, out _, out _);
            gate.Reset();
            Assert.IsTrue(gate.TryPass(GameSoundId.ScoreChime, 0f, out _, out var gain));
            Assert.AreEqual(1f, gain);
            Assert.IsTrue(gate.TryPass(GameSoundId.BalloonPop, 0f, out _, out _, out var afterReset));
            Assert.IsTrue(afterReset);
        }

        [TestCase(nameof(GameSoundId.DiscoWaveGlissando))]
        [TestCase(nameof(GameSoundId.StreakStep))]
        public void LeadNote_LeavesRoomForPhysicalHits(string name)
        {
            var gate = new SfxThrottleGate(() => _now, 0.06f, 4);
            gate.TryPass(GameSoundId.ShotFired, 0f, out _, out _);
            Assert.IsTrue(gate.TryPass(System.Enum.Parse<GameSoundId>(name), 0f, out _, out _));
            _now = 0.09f;
            Assert.IsFalse(gate.TryPass(GameSoundId.StreakStep, 0f, out _, out _));
            Assert.IsTrue(gate.TryPass(GameSoundId.BalloonPopRainbow, 0f, out _, out var gain, out var materialOnly));
            Assert.IsTrue(materialOnly);
            Assert.AreEqual(1f, gain);
        }

        [Test]
        public void MajorWin_DucksThroughLesserAccents_AndReleasesGradually()
        {
            var gate = new SfxThrottleGate(() => _now, 0.06f, 4);
            Assert.IsTrue(gate.TryPass(GameSoundId.LevelCompletePop, 0f, out _, out var win));
            Assert.AreEqual(1f, win);
            _now = 0.01f;
            Assert.IsTrue(gate.TryPass(GameSoundId.BalloonPopLuckyWrap, 0f, out _, out var wrap));
            Assert.Less(wrap, win);
            _now = 0.35f;
            Assert.IsTrue(gate.TryPass(GameSoundId.BalloonPop, 0f, out _, out var under, out var materialOnly));
            Assert.IsTrue(materialOnly);
            Assert.Less(under, 0.25f);
            Assert.IsTrue(gate.TryPass(GameSoundId.NukeCountdownBeep, 0f, out _, out var warning));
            Assert.AreEqual(1f, warning);
            _now = 0.48f;
            Assert.IsTrue(gate.TryPass(GameSoundId.WallHit, 0f, out _, out var releasing));
            Assert.That(releasing, Is.InRange(0.45f, 0.7f));
            _now = 0.9f;
            gate.TryPass(GameSoundId.ShotFired, 0f, out _, out _);
            Assert.IsTrue(gate.TryPass(GameSoundId.BalloonPop, 0f, out _, out var after, out var dry));
            Assert.IsFalse(dry);
            Assert.Greater(after, releasing);
        }
    }
}
