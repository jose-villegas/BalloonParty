using System.Collections.Generic;
using System.Text.RegularExpressions;
using BalloonParty.Localization;
using NUnit.Framework;
using UniRx;
using UnityEngine;
using UnityEngine.TestTools;

namespace BalloonParty.Tests.Localization
{
    [TestFixture]
    public class LocalizerTests
    {
        private const string English = "launch.play = play\n" +
                                       "launch.settings = settings\n" +
                                       "gameover.level = Level {level}\n" +
                                       "gameover.points.one = {count:N0} point\n" +
                                       "gameover.points.other = {count:N0} points\n" +
                                       "gameover.best = best: level {level}, {points:N0} points\n" +
                                       "only.english = English only";

        private const string Spanish = "launch.play = jugar\n" +
                                       "launch.settings = ajustes\n" +
                                       "gameover.level = Nivel {level}\n" +
                                       "gameover.points.one = {count:N0} punto\n" +
                                       "gameover.points.other = {count:N0} puntos\n" +
                                       "gameover.best = récord: {points:N0} puntos, nivel {level}\n" +
                                       "headsup.shattered.other = x{count} rotos";

        private const string Chinese = "launch.play = 开始\n" +
                                       "gameover.level = 第{level}关\n" +
                                       "gameover.points = {count:N0}分";

        private const string LatinAmerican = "launch.settings = configuración";

        private const string Russian = "gameover.points.one = {count} очко\n" +
                                       "gameover.points.few = {count} очка\n" +
                                       "gameover.points.many = {count} очков\n" +
                                       "gameover.points.other = {count} очка";

        private const string Polish = "gameover.points.one = {count} punkt\n" +
                                      "gameover.points.few = {count} punkty\n" +
                                      "gameover.points.many = {count} punktów\n" +
                                      "gameover.points.other = {count} punktu";

        private const string Portuguese = "gameover.points.one = {count} ponto\n" +
                                          "gameover.points.other = {count} pontos";

        private Localizer _localizer;

        [SetUp]
        public void SetUp()
        {
            _localizer = TestLocalizer.FromTables(
                TestLocalizer.Table("en", "English", "one", English),
                TestLocalizer.Table("es", "Español", "one", Spanish),
                TestLocalizer.Table("es-419", "Español (Latinoamérica)", "one", LatinAmerican, "@inherits = es\n"),
                TestLocalizer.Table("zh-Hans", "简体中文", "none", Chinese),
                TestLocalizer.Table("ru", "Русский", "east-slavic", Russian),
                TestLocalizer.Table("pl", "Polski", "polish", Polish),
                TestLocalizer.Table("pt-BR", "Português (Brasil)", "zero-one", Portuguese),
                TestLocalizer.Table("pt-PT", "Português (Portugal)", "one", Portuguese));
        }

        [TearDown]
        public void TearDown()
        {
            _localizer.Dispose();
        }

        [Test]
        public void TheFirstTable_IsTheSourceAndTheStartingLanguage()
        {
            Assert.AreEqual("en", _localizer.Language.Value.Code);
            Assert.AreEqual(8, _localizer.Languages.Count);
        }

        [Test]
        public void Get_ReadsTheCurrentLanguagesTable()
        {
            Assert.AreEqual("play", _localizer.Get("launch.play"));

            _localizer.UseCode("es");
            Assert.AreEqual("jugar", _localizer.Get("launch.play"));

            _localizer.UseCode("zh-Hans");
            Assert.AreEqual("开始", _localizer.Get("launch.play"));
        }

        [Test]
        public void Get_AnInheritingTable_ReadsItsOwnKeysThenItsParents_WithNoWarning()
        {
            _localizer.UseCode("es-419");

            Assert.AreEqual("configuración", _localizer.Get("launch.settings"));
            Assert.AreEqual("jugar", _localizer.Get("launch.play"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Get_AKeyOnlyTheSourceHas_FallsBackToItAndWarnsOnce()
        {
            _localizer.UseCode("es");
            LogAssert.Expect(LogType.Warning, new Regex("'only.english' has no es text"));

            Assert.AreEqual("English only", _localizer.Get("only.english"));
            Assert.AreEqual("English only", _localizer.Get("only.english"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Get_AKeyNoTableHas_WritesTheKeyAndLogsAnErrorOnce()
        {
            LogAssert.Expect(LogType.Error, new Regex("'no.such.key' is in no string table"));

            Assert.AreEqual("no.such.key", _localizer.Get("no.such.key"));
            Assert.AreEqual("no.such.key", _localizer.Get("no.such.key"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TryGet_AMissingKey_IsFalseAndLogsNothing()
        {
            Assert.IsFalse(_localizer.TryGet("no.such.key", out _));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Format_FillsPlaceholdersByName_WhereverTheTranslationPutsThem()
        {
            _localizer.UseCode("es");

            Assert.AreEqual("Nivel 4", _localizer.Format("gameover.level", LocalizationArgs.Level, 4));
            Assert.AreEqual("récord: 1.200 puntos, nivel 7", _localizer.Format("gameover.best",
                LocalizationArgs.Level, 7, LocalizationArgs.Points, 1200));
        }

        [Test]
        public void Format_WritesNumbersInTheLanguagesCulture()
        {
            Assert.AreEqual("best: level 7, 1,200 points", _localizer.Format("gameover.best",
                LocalizationArgs.Level, 7, LocalizationArgs.Points, 1200));
        }

        [TestCase(1, "1 point")]
        [TestCase(0, "0 points")]
        [TestCase(2, "2 points")]
        public void Plural_English_TakesOneForExactlyOne(long count, string expected)
        {
            Assert.AreEqual(expected, _localizer.Plural("gameover.points", count));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void Plural_Chinese_ReadsItsOneTextForEveryCount(long count)
        {
            _localizer.UseCode("zh-Hans");

            Assert.AreEqual(count + "分", _localizer.Plural("gameover.points", count));
        }

        [TestCase(1, "1 очко")]
        [TestCase(21, "21 очко")]
        [TestCase(3, "3 очка")]
        [TestCase(24, "24 очка")]
        [TestCase(5, "5 очков")]
        [TestCase(11, "11 очков")]
        [TestCase(12, "12 очков")]
        [TestCase(0, "0 очков")]
        public void Plural_Russian_TakesOneFewOrMany(long count, string expected)
        {
            _localizer.UseCode("ru");

            Assert.AreEqual(expected, _localizer.Plural("gameover.points", count));
        }

        [TestCase(1, "1 punkt")]
        [TestCase(2, "2 punkty")]
        [TestCase(22, "22 punkty")]
        [TestCase(5, "5 punktów")]
        [TestCase(12, "12 punktów")]
        [TestCase(21, "21 punktów")]
        public void Plural_Polish_TakesOneFewOrMany(long count, string expected)
        {
            _localizer.UseCode("pl");

            Assert.AreEqual(expected, _localizer.Plural("gameover.points", count));
        }

        [TestCase("pt-BR", 0, "0 ponto")]
        [TestCase("pt-PT", 0, "0 pontos")]
        [TestCase("pt-BR", 1, "1 ponto")]
        [TestCase("pt-PT", 1, "1 ponto")]
        public void Plural_BrazilReadsZeroAsOne_PortugalDoesNot(string code, long count, string expected)
        {
            _localizer.UseCode(code);

            Assert.AreEqual(expected, _localizer.Plural("gameover.points", count));
        }

        [Test]
        public void Plural_ATableWithOnlyTheOtherForm_UsesItForOne()
        {
            _localizer.UseCode("es");

            Assert.AreEqual("x1 rotos", _localizer.Plural("headsup.shattered", 1));
        }

        [Test]
        public void Use_PublishesTheNewLanguage()
        {
            var seen = new List<string>();
            using (_localizer.Language.Subscribe(language => seen.Add(language.Code)))
            {
                _localizer.UseCode("zh-Hans");
            }

            CollectionAssert.AreEqual(new[] { "en", "zh-Hans" }, seen);
        }
    }
}
