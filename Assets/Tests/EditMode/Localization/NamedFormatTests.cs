using System.Globalization;
using BalloonParty.Localization;
using NUnit.Framework;

namespace BalloonParty.Tests.Localization
{
    [TestFixture]
    public class NamedFormatTests
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        [Test]
        public void Apply_FillsEachNameWhereverItStands()
        {
            Assert.AreEqual("第7关", NamedFormat.Apply(Invariant, "第{level}关", "level", 7));
            Assert.AreEqual("3 a 7", NamedFormat.Apply(Invariant, "{b} a {a}", "a", 7, "b", 3));
        }

        [Test]
        public void Apply_TakesAFormatAfterTheColon_InTheGivenCulture()
        {
            Assert.AreEqual("1,234 points", NamedFormat.Apply(Invariant, "{count:N0} points", "count", 1234));
            Assert.AreEqual("1.234 puntos", NamedFormat.Apply(CultureInfo.GetCultureInfo("es-ES"),
                "{count:N0} puntos", "count", 1234));
        }

        [Test]
        public void Apply_DoubledBraces_WriteABrace()
        {
            Assert.AreEqual("{7}", NamedFormat.Apply(Invariant, "{{{level}}}", "level", 7));
        }

        [Test]
        public void Apply_ANameWithNoValue_StaysAsWritten()
        {
            Assert.AreEqual("Level {levle}", NamedFormat.Apply(Invariant, "Level {levle}", "level", 7));
        }

        [Test]
        public void Apply_TextWithNoBraces_IsReturnedAsItIs()
        {
            const string text = "Game Over";

            Assert.AreSame(text, NamedFormat.Apply(Invariant, text, "level", 7));
        }

        [Test]
        public void Names_ListsEachPlaceholderOnce_WithoutItsFormat()
        {
            CollectionAssert.AreEqual(new[] { "level", "points" },
                NamedFormat.Names("best: level {level}, {points:N0} points ({level}) {{not}}"));
        }
    }
}
