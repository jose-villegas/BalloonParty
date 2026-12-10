using System.Text.RegularExpressions;
using BalloonParty.Localization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BalloonParty.Tests.Localization
{
    [TestFixture]
    public class LanguageSetTests
    {
        private static readonly string[] Tables =
        {
            TestLocalizer.Table("en", "English", "one", "a = a"),
            TestLocalizer.Table("es", "Español (España)", "one", "a = a", "@matches = es es-ES\n"),
            TestLocalizer.Table("es-419", "Español (Latinoamérica)", "one", "", "@matches = es-MX es-AR\n@inherits = es\n"),
            TestLocalizer.Table("pt-BR", "Português (Brasil)", "zero-one", "a = a"),
            TestLocalizer.Table("pt-PT", "Português (Portugal)", "one", "a = a", "@matches = pt pt-PT\n"),
            TestLocalizer.Table("zh-Hans", "简体中文", "none", "a = a",
                "@matches = zh zh-CN zh-SG zh-Hans\n@fonts = zcool-kuaile lxgw-bright\n"),
            TestLocalizer.Table("zh-Hant", "繁體中文", "none", "a = a", "@matches = zh-TW zh-HK zh-MO zh-Hant\n")
        };

        [Test]
        public void TheHeader_MakesTheLanguage()
        {
            var set = LanguageSet.Parse(Tables);
            var chinese = set.Find("zh-hans");

            Assert.AreEqual("zh-Hans", chinese.Code);
            Assert.AreEqual("简体中文", chinese.Name);
            Assert.AreEqual("none", chinese.Plural.Id);
            CollectionAssert.AreEqual(new[] { "zcool-kuaile", "lxgw-bright" }, chinese.Fonts);
            Assert.AreSame(set.Find("es"), set.ParentOf(set.Find("es-419")));
            Assert.IsNull(set.ParentOf(set.Find("es")));
            Assert.AreEqual("en", set.Source.Code);
        }

        [Test]
        public void TheHeader_IsNotAKey()
        {
            var table = StringTable.Parse("@code = en\na = b");

            Assert.AreEqual("en", table.Header["code"]);
            Assert.IsFalse(table.Contains("@code"));
            Assert.AreEqual(1, table.Count);
        }

        [TestCase("pt-BR", "pt-BR")]
        [TestCase("pt_BR", "pt-BR")]
        [TestCase("pt-PT", "pt-PT")]
        [TestCase("pt", "pt-PT")]
        [TestCase("pt-AO", "pt-PT")]
        [TestCase("es-ES", "es")]
        [TestCase("es", "es")]
        [TestCase("es-MX", "es-419")]
        [TestCase("es-419", "es-419")]
        [TestCase("zh", "zh-Hans")]
        [TestCase("zh-CN", "zh-Hans")]
        [TestCase("zh-Hans-CN", "zh-Hans")]
        [TestCase("zh-TW", "zh-Hant")]
        [TestCase("zh-Hant-TW", "zh-Hant")]
        [TestCase("zh-HK", "zh-Hant")]
        [TestCase("zh-Hant", "zh-Hant")]
        [TestCase("en-GB", "en")]
        public void Match_PicksTheMostSpecificPattern(string locale, string expected)
        {
            Assert.AreEqual(expected, LanguageSet.Parse(Tables).Match(locale)?.Code);
        }

        [TestCase("ko-KR")]
        [TestCase("")]
        [TestCase(null)]
        public void Match_ALocaleNoTableIsFor_IsNull(string locale)
        {
            Assert.IsNull(LanguageSet.Parse(Tables).Match(locale));
        }

        [Test]
        public void ATableWithNoCode_IsLeftOutAndLogged()
        {
            LogAssert.Expect(LogType.Error, new Regex("no @code or @name"));

            var set = LanguageSet.Parse(new[] { Tables[0], "@name = Nameless\na = a" });

            Assert.AreEqual(1, set.All.Count);
        }

        [Test]
        public void AnUnknownPluralRule_ReadsAsTheSources()
        {
            LogAssert.Expect(LogType.Error, new Regex("plural rule 'dual' is unknown"));

            var set = LanguageSet.Parse(new[] { Tables[0], TestLocalizer.Table("xx", "X", "dual", "a = a") });

            Assert.AreEqual("one", set.Find("xx").Plural.Id);
        }

        [Test]
        public void NoTables_GiveAnEmptyEnglish()
        {
            var set = LanguageSet.Parse(new string[0]);

            Assert.AreEqual("en", set.Source.Code);
        }
    }
}
