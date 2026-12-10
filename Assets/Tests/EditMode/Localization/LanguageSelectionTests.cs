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

        [TestCase("es-ES", SystemLanguage.Spanish, "es-ES")]
        [TestCase("pt-BR", SystemLanguage.Portuguese, "pt-BR")]
        [TestCase("en-US", SystemLanguage.Spanish, "es")]
        [TestCase("", SystemLanguage.ChineseTraditional, "zh-Hant")]
        [TestCase("", SystemLanguage.Chinese, "zh")]
        [TestCase("fi-FI", SystemLanguage.Unknown, "fi-FI")]
        public void DeviceLocale_TakesTheCulture_WhenItsLanguageIsTheSystems(string culture, SystemLanguage system,
            string expected)
        {
            Assert.AreEqual(expected, DeviceLocale.Choose(culture, system));
        }

        [Test]
        public void NothingKept_FollowsTheDevice()
        {
            var selection = new LanguageSelection(_localizer, _store, "es-ES");

            Assert.IsNull(selection.Choice);
            Assert.AreEqual("es", selection.Detected.Code);
            Assert.AreEqual("es", _localizer.Language.Value.Code);
        }

        [Test]
        public void ADeviceLanguageNoTableHas_ReadsTheSource()
        {
            var selection = new LanguageSelection(_localizer, _store, "ko-KR");

            Assert.AreEqual("en", selection.Detected.Code);
            Assert.AreEqual("en", _localizer.Language.Value.Code);
        }

        [Test]
        public void AKeptChoice_IsLaidOnTheLocalizerAtOnce()
        {
            _store.Kept = "zh-Hans";

            var selection = new LanguageSelection(_localizer, _store, "es-ES");

            Assert.AreEqual("zh-Hans", selection.Choice.Code);
            Assert.AreEqual("zh-Hans", _localizer.Language.Value.Code);
        }

        [Test]
        public void AKeptCodeNoTableHasAnyMore_ReadsAsAuto()
        {
            _store.Kept = "xx";

            var selection = new LanguageSelection(_localizer, _store, "es-ES");

            Assert.IsNull(selection.Choice);
            Assert.AreEqual("es", _localizer.Language.Value.Code);
        }

        [Test]
        public void Choose_SwitchesTheLanguageAndKeepsItsCode()
        {
            var selection = new LanguageSelection(_localizer, _store, "en-US");

            selection.Choose(_localizer.Set.Find("es"));

            Assert.AreEqual("es", _localizer.Language.Value.Code);
            Assert.AreEqual("es", _store.Kept);
        }

        [Test]
        public void ChooseAuto_GoesBackToTheDevicesLanguage_AndKeepsNoCode()
        {
            _store.Kept = "en";
            var selection = new LanguageSelection(_localizer, _store, "zh-CN");

            selection.Choose(null);

            Assert.AreEqual("zh-Hans", _localizer.Language.Value.Code);
            Assert.AreEqual(string.Empty, _store.Kept);
        }

        [Test]
        public void Save_FlushesTheStore()
        {
            var selection = new LanguageSelection(_localizer, _store, "en-US");

            selection.Save();

            Assert.AreEqual(1, _store.Flushes);
        }

        private sealed class FakeStore : ILanguageStore
        {
            public string Kept { get; set; } = string.Empty;
            public int Flushes { get; private set; }

            public string Read()
            {
                return Kept;
            }

            public void Write(string code)
            {
                Kept = code;
            }

            public void Flush()
            {
                Flushes++;
            }
        }
    }
}
