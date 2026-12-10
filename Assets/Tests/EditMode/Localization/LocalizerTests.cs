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
                                       "gameover.level = Level {0}\n" +
                                       "gameover.points.one = {0} point\n" +
                                       "gameover.points.other = {0} points\n" +
                                       "gameover.best = best: level {0}, {1} points\n" +
                                       "only.english = English only";

        private const string Spanish = "launch.play = jugar\n" +
                                       "gameover.level = Nivel {0}\n" +
                                       "gameover.points.one = {0} punto\n" +
                                       "gameover.points.other = {0} puntos\n" +
                                       "gameover.best = mejor: nivel {0}, {1} puntos\n" +
                                       "headsup.Shattered.other = ×{0} rotos";

        private const string Chinese = "launch.play = 开始\n" +
                                       "gameover.level = 第{0}关\n" +
                                       "gameover.points = {0}分";

        private Localizer _localizer;

        [SetUp]
        public void SetUp()
        {
            _localizer = TestLocalizer.Create(English, Spanish, Chinese);
        }

        [TearDown]
        public void TearDown()
        {
            _localizer.Dispose();
        }

        [Test]
        public void Get_ReadsTheCurrentLanguagesTable()
        {
            Assert.AreEqual("play", _localizer.Get("launch.play"));

            _localizer.Use(Language.Spanish);
            Assert.AreEqual("jugar", _localizer.Get("launch.play"));

            _localizer.Use(Language.ChineseSimplified);
            Assert.AreEqual("开始", _localizer.Get("launch.play"));
        }

        [Test]
        public void Get_AKeyOnlyEnglishHas_FallsBackToEnglish()
        {
            _localizer.Use(Language.Spanish);

            Assert.AreEqual("English only", _localizer.Get("only.english"));
        }

        [Test]
        public void Get_AKeyNoTableHas_WritesTheKeyAndLogsAnError()
        {
            LogAssert.Expect(LogType.Error, new Regex("'no.such.key' is in no string table"));

            Assert.AreEqual("no.such.key", _localizer.Get("no.such.key"));
        }

        [Test]
        public void Get_AMissingKey_IsReportedOnce()
        {
            LogAssert.Expect(LogType.Error, new Regex("'no.such.key'"));

            _localizer.Get("no.such.key");
            _localizer.Get("no.such.key");

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TryGet_AMissingKey_IsFalseAndLogsNothing()
        {
            Assert.IsFalse(_localizer.TryGet("no.such.key", out _));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Format_FillsTheTemplatesPlaceholders()
        {
            _localizer.Use(Language.Spanish);

            Assert.AreEqual("Nivel 4", _localizer.Format("gameover.level", 4));
            Assert.AreEqual("mejor: nivel 7, 120 puntos", _localizer.Format("gameover.best", 7, 120));
        }

        [TestCase(1, "1 point")]
        [TestCase(0, "0 points")]
        [TestCase(2, "2 points")]
        public void Plural_English_TakesOneForExactlyOne(long count, string expected)
        {
            Assert.AreEqual(expected, _localizer.Plural("gameover.points", count));
        }

        [TestCase(1, "1 punto")]
        [TestCase(5, "5 puntos")]
        public void Plural_Spanish_TakesOneForExactlyOne(long count, string expected)
        {
            _localizer.Use(Language.Spanish);

            Assert.AreEqual(expected, _localizer.Plural("gameover.points", count));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void Plural_Chinese_ReadsItsOneFormForEveryCount(long count)
        {
            _localizer.Use(Language.ChineseSimplified);

            Assert.AreEqual(count + "分", _localizer.Plural("gameover.points", count));
        }

        [Test]
        public void Plural_ATableWithOnlyTheOtherForm_UsesItForOne()
        {
            _localizer.Use(Language.Spanish);

            Assert.AreEqual("×1 rotos", _localizer.Plural("headsup.Shattered", 1));
        }

        [Test]
        public void Use_PublishesTheNewLanguage()
        {
            var seen = new List<Language>();
            using (_localizer.Language.Subscribe(seen.Add))
            {
                _localizer.Use(Language.ChineseSimplified);
            }

            CollectionAssert.AreEqual(new[] { Language.English, Language.ChineseSimplified }, seen);
        }
    }
}
