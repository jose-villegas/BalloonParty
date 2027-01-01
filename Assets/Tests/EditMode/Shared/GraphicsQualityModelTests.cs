using BalloonParty.Configuration;
using BalloonParty.Shared.Quality;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Shared
{
    /// <summary>
    ///     The quality the game draws at: on Auto the device's, under any ceiling play has found, otherwise the player's
    ///     choice, which holds at once and is kept between launches.
    /// </summary>
    [TestFixture]
    public class GraphicsQualityModelTests
    {
        private static readonly DeviceProfile MidPhone = new(true, "Adreno (TM) 650", 8000, false);

        private GraphicsQualitySettings _settings;
        private FakeStore _store;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<GraphicsQualitySettings>();
            _store = new FakeStore();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void NothingSaved_IsAuto_AtTheDevicesQuality()
        {
            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);

            Assert.That(model.Choice, Is.EqualTo(GraphicsQualityChoice.Auto));
            Assert.That(model.Detected, Is.EqualTo(GraphicsQuality.Medium));
            Assert.That(model.Current.Value, Is.EqualTo(GraphicsQuality.Medium));
        }

        [Test]
        public void ASavedChoice_HoldsFromLaunch()
        {
            _store.Saved = GraphicsQualityChoice.High;

            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);

            Assert.That(model.Current.Value, Is.EqualTo(GraphicsQuality.High));
            Assert.That(model.Detected, Is.EqualTo(GraphicsQuality.Medium), "Auto still names the device's");
        }

        [Test]
        public void AChoice_HoldsAtOnce_AndIsWrittenButNotYetFlushed()
        {
            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);

            model.Choose(GraphicsQualityChoice.Low);

            Assert.That(model.Current.Value, Is.EqualTo(GraphicsQuality.Low));
            Assert.That(_store.Saved, Is.EqualTo(GraphicsQualityChoice.Low));
            Assert.That(_store.Flushes, Is.EqualTo(0));
        }

        [Test]
        public void BackToAuto_IsTheDevicesQualityAgain()
        {
            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);
            model.Choose(GraphicsQualityChoice.High);

            model.Choose(GraphicsQualityChoice.Auto);

            Assert.That(model.Current.Value, Is.EqualTo(GraphicsQuality.Medium));
        }

        [Test]
        public void Save_Flushes()
        {
            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);

            model.Save();

            Assert.That(_store.Flushes, Is.EqualTo(1));
        }

        [Test]
        public void TheTier_FollowsTheQuality()
        {
            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);

            model.Choose(GraphicsQualityChoice.Low);

            Assert.That(model.Tier, Is.SameAs(_settings.TierFor(GraphicsQuality.Low)));
        }

        [Test]
        public void ACeiling_LowersAuto_FromLaunch()
        {
            _store.Ceiling = GraphicsQuality.Low;

            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);

            Assert.That(model.Detected, Is.EqualTo(GraphicsQuality.Low));
            Assert.That(model.Current.Value, Is.EqualTo(GraphicsQuality.Low));
        }

        [Test]
        public void ACeilingAboveThePick_ChangesNothing()
        {
            _store.Ceiling = GraphicsQuality.High;

            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);

            Assert.That(model.Detected, Is.EqualTo(GraphicsQuality.Medium));
        }

        [Test]
        public void ACeiling_LeavesAnExplicitChoiceAlone()
        {
            _store.Ceiling = GraphicsQuality.Low;
            _store.Saved = GraphicsQualityChoice.High;

            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);

            Assert.That(model.Current.Value, Is.EqualTo(GraphicsQuality.High));
        }

        [Test]
        public void SteppingAutoDown_LowersItAtOnce_AndKeepsItForTheNextLaunchOnceItHelped()
        {
            using (var model = new GraphicsQualityModel(_settings, _store, MidPhone))
            {
                Assert.That(model.StepDownAuto(), Is.True);

                Assert.That(model.Current.Value, Is.EqualTo(GraphicsQuality.Low));
                Assert.That(model.Detected, Is.EqualTo(GraphicsQuality.Low));
                Assert.That(_store.Ceiling, Is.Null, "on trial: a launch now would forget it");

                model.KeepAutoStep();

                Assert.That(_store.Ceiling, Is.EqualTo(GraphicsQuality.Low));
                Assert.That(_store.Flushes, Is.EqualTo(1), "kept now, not when the menu next closes");
            }

            using var next = new GraphicsQualityModel(_settings, _store, MidPhone);
            Assert.That(next.Current.Value, Is.EqualTo(GraphicsQuality.Low));
        }

        [Test]
        public void UndoingAStep_GivesTheQualityBack_AndSavesNothing()
        {
            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);
            model.StepDownAuto();

            model.UndoAutoStep();

            Assert.That(model.Current.Value, Is.EqualTo(GraphicsQuality.Medium));
            Assert.That(model.Detected, Is.EqualTo(GraphicsQuality.Medium));
            Assert.That(_store.Ceiling, Is.Null);
            Assert.That(_store.Flushes, Is.EqualTo(0));
        }

        [Test]
        public void UndoingAStep_AfterThePlayerPicked_LeavesTheirPick()
        {
            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);
            model.StepDownAuto();
            model.Choose(GraphicsQualityChoice.High);

            model.UndoAutoStep();

            Assert.That(model.Current.Value, Is.EqualTo(GraphicsQuality.High));
            Assert.That(model.Detected, Is.EqualTo(GraphicsQuality.Medium));
        }

        [Test]
        public void KeepingOrUndoing_WithNoStepOnTrial_ChangesNothing()
        {
            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);

            model.UndoAutoStep();
            model.KeepAutoStep();

            Assert.That(model.Detected, Is.EqualTo(GraphicsQuality.Medium));
            Assert.That(_store.Ceiling, Is.Null);
        }

        [Test]
        public void SteppingAutoDown_OffAuto_ChangesNothing()
        {
            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);
            model.Choose(GraphicsQualityChoice.High);

            Assert.That(model.StepDownAuto(), Is.False);
            Assert.That(model.Current.Value, Is.EqualTo(GraphicsQuality.High));
            Assert.That(_store.Ceiling, Is.Null);
        }

        [Test]
        public void SteppingAutoDown_AtLow_ChangesNothing()
        {
            _store.Ceiling = GraphicsQuality.Low;
            using var model = new GraphicsQualityModel(_settings, _store, MidPhone);

            Assert.That(model.StepDownAuto(), Is.False);
            Assert.That(model.Current.Value, Is.EqualTo(GraphicsQuality.Low));
            Assert.That(_store.Flushes, Is.EqualTo(0));
        }

        private sealed class FakeStore : IGraphicsQualityStore
        {
            internal GraphicsQualityChoice Saved { get; set; }
            internal GraphicsQuality? Ceiling { get; set; }
            internal int Flushes { get; private set; }

            public GraphicsQualityChoice Read()
            {
                return Saved;
            }

            public void Write(GraphicsQualityChoice choice)
            {
                Saved = choice;
            }

            public GraphicsQuality? ReadAutoCeiling()
            {
                return Ceiling;
            }

            public void WriteAutoCeiling(GraphicsQuality ceiling)
            {
                Ceiling = ceiling;
            }

            public void Flush()
            {
                Flushes++;
            }
        }
    }
}
