using BalloonParty.Configuration;
using BalloonParty.Shared.Quality;
using NUnit.Framework;
using UniRx;
using UnityEngine;

namespace BalloonParty.Tests.Shared
{
    /// <summary>
    ///     When Auto gives up a quality in play, on the settings class's defaults: a quarter of three ten-second windows in
    ///     a row spent in frames slower than 45 fps, after three seconds' settling. A spike, a hitch, a pause or a
    ///     quality the player picked never does it. The step is kept only when the three windows after it are a tenth
    ///     faster.
    /// </summary>
    [TestFixture]
    public class GraphicsQualityWatcherTests
    {
        private const float Fast = 1f / 60f;
        private const float Slow = 1f / 30f;
        private const int Target = 60;

        private static readonly DeviceProfile Phone = new(true, "Adreno (TM) 650", 8000, false);

        private GraphicsQualitySettings _settings;
        private FakeSelection _quality;
        private GraphicsQualityWatcher _watcher;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<GraphicsQualitySettings>();
            _quality = new FakeSelection();
            _watcher = new GraphicsQualityWatcher(_quality, _settings, Phone, null, null, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void SustainedSlowPlay_StepsAutoDownOnce()
        {
            Play(34f, Slow);

            Assert.That(_quality.StepDowns, Is.EqualTo(1));
        }

        [Test]
        public void SlowPlay_ShortOfTheStreak_DoesNotStep()
        {
            Play(32f, Slow);

            Assert.That(_quality.StepDowns, Is.EqualTo(0));
        }

        [Test]
        public void AStep_IsOnTrial_UntilAsMuchPlayHasPassedAgain()
        {
            Play(34f, Slow);

            Play(31f, Slow);

            Assert.That(_quality.StepDowns, Is.EqualTo(1));
            Assert.That(_quality.Kept, Is.EqualTo(0));
            Assert.That(_quality.Undone, Is.EqualTo(0));
        }

        [Test]
        public void AStepThatMakesPlayFast_IsKept()
        {
            Play(34f, Slow);

            Play(60f, Fast);

            Assert.That(_quality.Kept, Is.EqualTo(1));
            Assert.That(_quality.StepDowns, Is.EqualTo(1));
        }

        // What a game held at 15 fps by its frame pacing did: no quality is any faster.
        [Test]
        public void AStepThatDoesNotHelp_IsUndone_AndNoOtherIsTried()
        {
            Play(34f, 1f / 15f);

            Play(200f, 1f / 15f);

            Assert.That(_quality.Undone, Is.EqualTo(1));
            Assert.That(_quality.Kept, Is.EqualTo(0));
            Assert.That(_quality.StepDowns, Is.EqualTo(1));
        }

        [Test]
        public void AStepThatHelps_ButLeavesPlaySlow_IsKept_AndTheNextIsTried()
        {
            Play(34f, 1f / 20f);

            Play(34f, 1f / 30f);

            Assert.That(_quality.Kept, Is.EqualTo(1));
            Assert.That(_quality.StepDowns, Is.EqualTo(2));
        }

        [TestCase(0.95f, 0, 1)]
        [TestCase(0.85f, 1, 0)]
        public void AStep_IsKept_OnlyForATenthOfTheFrame(float frameShare, int kept, int undone)
        {
            Play(34f, Slow);

            Play(34f, Slow * frameShare);

            Assert.That(_quality.Kept, Is.EqualTo(kept));
            Assert.That(_quality.Undone, Is.EqualTo(undone));
        }

        [Test]
        public void PickingAQualityDuringTheTrial_UndoesTheStep()
        {
            Play(34f, Slow);
            _quality.Choice = GraphicsQualityChoice.Medium;

            Play(60f, Slow);

            Assert.That(_quality.Undone, Is.EqualTo(1));
            Assert.That(_quality.Kept, Is.EqualTo(0));
            Assert.That(_quality.StepDowns, Is.EqualTo(1));
        }

        [Test]
        public void ASpikeInEveryWindow_DoesNotStep()
        {
            for (var second = 0; second < 60; second++)
            {
                Play(1f, Fast);
                if (second % 5 == 0)
                {
                    _watcher.Advance(0.2f, Target, true);
                }
            }

            Assert.That(_quality.StepDowns, Is.EqualTo(0));
        }

        [Test]
        public void Hitches_AreLeftOut()
        {
            Play(60f, 0.5f);

            Assert.That(_quality.StepDowns, Is.EqualTo(0));
        }

        [TestCase(8, 0)]
        [TestCase(4, 1)]
        public void ItSteps_OnlyWhenAQuarterOfTheTimeIsInSlowFrames(int fastFramesPerSlowOne, int stepDowns)
        {
            for (var elapsed = 0f; elapsed < 34f; elapsed += Slow + fastFramesPerSlowOne * Fast)
            {
                _watcher.Advance(Slow, Target, true);
                for (var i = 0; i < fastFramesPerSlowOne; i++)
                {
                    _watcher.Advance(Fast, Target, true);
                }
            }

            Assert.That(_quality.StepDowns, Is.EqualTo(stepDowns));
        }

        [Test]
        public void AQualityThePlayerPicked_IsNeverStepped()
        {
            _quality.Choice = GraphicsQualityChoice.High;

            Play(60f, Slow);

            Assert.That(_quality.StepDowns, Is.EqualTo(0));
        }

        [Test]
        public void OutOfPlay_NothingCounts()
        {
            Play(60f, Slow, inPlay: false);

            Assert.That(_quality.StepDowns, Is.EqualTo(0));
        }

        [Test]
        public void APause_KeepsTheStreak_ButSettlesAgain()
        {
            Play(23.5f, Slow);
            _watcher.Advance(Slow, Target, false);

            Play(12f, Slow);
            Assert.That(_quality.StepDowns, Is.EqualTo(0), "the window after the pause waits out the settling");

            Play(1.5f, Slow);
            Assert.That(_quality.StepDowns, Is.EqualTo(1), "two slow windows before the pause, one after");
        }

        [TestCase(120, 1f / 45f)]
        [TestCase(60, 1f / 45f)]
        [TestCase(-1, 1f / 45f)]
        [TestCase(30, 1.5f / 30f)]
        public void ASlowFrame_IsPastTheFloor_OrPastALowTargetByTheFactor(int targetFps, float seconds)
        {
            Assert.That(_watcher.SlowFrameSeconds(targetFps), Is.EqualTo(seconds).Within(1e-6f));
        }

        [Test]
        public void ARunPinnedAt30_IsNotSlow()
        {
            Play(60f, Slow, 30);

            Assert.That(_quality.StepDowns, Is.EqualTo(0));
        }

        private void Play(float seconds, float frame, int target = Target, bool inPlay = true)
        {
            for (var elapsed = 0f; elapsed < seconds; elapsed += frame)
            {
                _watcher.Advance(frame, target, inPlay);
            }
        }

        private sealed class FakeSelection : IGraphicsQualitySelection
        {
            private readonly ReactiveProperty<GraphicsQuality> _current = new(GraphicsQuality.High);

            public IReadOnlyReactiveProperty<GraphicsQuality> Current => _current;
            public IGraphicsQualityTier Tier => null;
            public GraphicsQuality Detected => _current.Value;
            public GraphicsQualityChoice Choice { get; set; } = GraphicsQualityChoice.Auto;
            internal int StepDowns { get; private set; }
            internal int Kept { get; private set; }
            internal int Undone { get; private set; }

            public void Choose(GraphicsQualityChoice choice)
            {
                Choice = choice;
            }

            public void Save()
            {
            }

            public bool StepDownAuto()
            {
                StepDowns++;
                return true;
            }

            public void KeepAutoStep()
            {
                Kept++;
            }

            public void UndoAutoStep()
            {
                Undone++;
            }
        }
    }
}
