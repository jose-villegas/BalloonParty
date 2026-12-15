using BalloonParty.Shared.Quality;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Shared
{
    /// <summary>
    ///     What the saved graphics choice and Auto's ceiling read back as: kept by name, and anything unreadable falls
    ///     back to Auto and no ceiling.
    ///     The store runs on a key of the tests' own, so the Editor's saved choice is never touched.
    /// </summary>
    [TestFixture]
    public class PlayerPrefsGraphicsQualityStoreTests
    {
        private const string Key = "Tests.GraphicsQuality";
        private const string CeilingKey = Key + ".AutoCeiling";

        private const string Build = "build1";

        private PlayerPrefsGraphicsQualityStore _store;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(CeilingKey);
            _store = new PlayerPrefsGraphicsQualityStore(Key, Build);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(CeilingKey);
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

        [Test]
        public void NoCeilingSaved_ReadsNone()
        {
            Assert.That(_store.ReadAutoCeiling(), Is.Null);
        }

        [Test]
        public void AWrittenCeiling_ReadsBack_ByName_BesideTheChoice()
        {
            _store.Write(GraphicsQualityChoice.Auto);

            _store.WriteAutoCeiling(GraphicsQuality.Medium);

            Assert.That(_store.ReadAutoCeiling(), Is.EqualTo(GraphicsQuality.Medium));
            Assert.That(PlayerPrefs.GetString(CeilingKey), Does.StartWith("Medium"));
            Assert.That(_store.Read(), Is.EqualTo(GraphicsQualityChoice.Auto));
        }

        [Test]
        public void AnotherBuildsCeiling_ReadsNone()
        {
            _store.WriteAutoCeiling(GraphicsQuality.Low);

            var updated = new PlayerPrefsGraphicsQualityStore(Key, "build2");

            Assert.That(updated.ReadAutoCeiling(), Is.Null, "an update may be faster");
            Assert.That(_store.ReadAutoCeiling(), Is.EqualTo(GraphicsQuality.Low), "the same build keeps it");
        }

        [TestCase("Low", Description = "Saved without its build")]
        [TestCase("Ultra " + Build)]
        [TestCase("7 " + Build)]
        public void AnUnknownCeiling_ReadsNone(string saved)
        {
            PlayerPrefs.SetString(CeilingKey, saved);

            Assert.That(_store.ReadAutoCeiling(), Is.Null);
        }
    }
}
