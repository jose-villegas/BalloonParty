using System;
using BalloonParty.Localization;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Localization
{
    [TestFixture]
    public class LanguageSelectionTests
    {
        private Localizer _localizer;
        private FakeStore _store;

        [SetUp]
        public void SetUp()
        {
            _localizer = TestLocalizer.Create("a = a");
            _store = new FakeStore();
        }

        [TearDown]
        public void TearDown()
        {
            _localizer.Dispose();
        }

        [TestCase(SystemLanguage.Spanish, nameof(Language.Spanish))]
        [TestCase(SystemLanguage.Chinese, nameof(Language.ChineseSimplified))]
        [TestCase(SystemLanguage.ChineseSimplified, nameof(Language.ChineseSimplified))]
        [TestCase(SystemLanguage.ChineseTraditional, nameof(Language.ChineseSimplified))]
        [TestCase(SystemLanguage.English, nameof(Language.English))]
        [TestCase(SystemLanguage.French, nameof(Language.English))]
        [TestCase(SystemLanguage.Unknown, nameof(Language.English))]
        public void DeviceLanguage_MapsTheSystemsLanguage(SystemLanguage system, string expected)
        {
            Assert.AreEqual(Enum.Parse<Language>(expected), DeviceLanguage.From(system));
        }

        [Test]
        public void NothingKept_FollowsTheDevice()
        {
            var selection = new LanguageSelection(_localizer, _store, Language.Spanish);

            Assert.AreEqual(LanguageChoice.Auto, selection.Choice);
            Assert.AreEqual(Language.Spanish, _localizer.Language.Value);
        }

        [Test]
        public void AKeptChoice_IsLaidOnTheLocalizerAtOnce()
        {
            _store.Kept = LanguageChoice.ChineseSimplified;

            var selection = new LanguageSelection(_localizer, _store, Language.Spanish);

            Assert.AreEqual(LanguageChoice.ChineseSimplified, selection.Choice);
            Assert.AreEqual(Language.ChineseSimplified, _localizer.Language.Value);
        }

        [Test]
        public void Choose_SwitchesTheLanguageAndKeepsTheChoice()
        {
            var selection = new LanguageSelection(_localizer, _store, Language.English);

            selection.Choose(LanguageChoice.Spanish);

            Assert.AreEqual(Language.Spanish, _localizer.Language.Value);
            Assert.AreEqual(LanguageChoice.Spanish, _store.Kept);
        }

        [Test]
        public void ChooseAuto_GoesBackToTheDevicesLanguage()
        {
            _store.Kept = LanguageChoice.English;
            var selection = new LanguageSelection(_localizer, _store, Language.ChineseSimplified);

            selection.Choose(LanguageChoice.Auto);

            Assert.AreEqual(Language.ChineseSimplified, _localizer.Language.Value);
            Assert.AreEqual(Language.ChineseSimplified, selection.Detected);
        }

        [Test]
        public void Save_FlushesTheStore()
        {
            var selection = new LanguageSelection(_localizer, _store, Language.English);

            selection.Save();

            Assert.AreEqual(1, _store.Flushes);
        }

        private sealed class FakeStore : ILanguageStore
        {
            public LanguageChoice Kept { get; set; }
            public int Flushes { get; private set; }

            public LanguageChoice Read()
            {
                return Kept;
            }

            public void Write(LanguageChoice choice)
            {
                Kept = choice;
            }

            public void Flush()
            {
                Flushes++;
            }
        }
    }
}
