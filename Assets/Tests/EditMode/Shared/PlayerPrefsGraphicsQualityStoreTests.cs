using BalloonParty.Shared.Quality;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Shared
{
    /// <summary>
    ///     What the saved graphics choice reads back as: kept by name, and anything unreadable falls back to Auto.
    ///     The store runs on a key of the tests' own, so the Editor's saved choice is never touched.
    /// </summary>
    [TestFixture]
    public class PlayerPrefsGraphicsQualityStoreTests
    {
        private const string Key = "Tests.GraphicsQuality";

        private PlayerPrefsGraphicsQualityStore _store;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(Key);
            _store = new PlayerPrefsGraphicsQualityStore(Key);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(Key);
        }

        [Test]
        public void NothingSaved_ReadsAuto()
        {
            Assert.That(_store.Read(), Is.EqualTo(GraphicsQualityChoice.Auto));
        }

        [TestCase((int)GraphicsQualityChoice.Auto)]
        [TestCase((int)GraphicsQualityChoice.Low)]
        [TestCase((int)GraphicsQualityChoice.Medium)]
        [TestCase((int)GraphicsQualityChoice.High)]
        public void AWrittenChoice_ReadsBack(int choice)
        {
            _store.Write((GraphicsQualityChoice)choice);

            Assert.That(_store.Read(), Is.EqualTo((GraphicsQualityChoice)choice));
        }

        [Test]
        public void TheChoice_IsKeptByName()
        {
            _store.Write(GraphicsQualityChoice.Low);

            Assert.That(PlayerPrefs.GetString(Key), Is.EqualTo("Low"));
        }

        [TestCase("Ultra")]
        [TestCase("garbage")]
        [TestCase("")]
        [TestCase("7")]
        [TestCase("-1")]
        public void AnUnknownOrOutOfRangeValue_ReadsAuto(string saved)
        {
            PlayerPrefs.SetString(Key, saved);

            Assert.That(_store.Read(), Is.EqualTo(GraphicsQualityChoice.Auto));
        }
    }
}
