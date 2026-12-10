using BalloonParty.Localization;
using NUnit.Framework;

namespace BalloonParty.Tests.Localization
{
    [TestFixture]
    public class StringTableTests
    {
        [Test]
        public void Parse_ReadsKeyValueLines_TrimmingAroundEach()
        {
            var table = StringTable.Parse("  launch.play =  play \nsettings.done=Done");

            Assert.IsTrue(table.TryGet("launch.play", out var play));
            Assert.AreEqual("play", play);
            Assert.IsTrue(table.TryGet("settings.done", out var done));
            Assert.AreEqual("Done", done);
            Assert.AreEqual(2, table.Count);
        }

        [Test]
        public void Parse_SkipsCommentsAndBlankLines()
        {
            var table = StringTable.Parse("# the launch screen\n\nlaunch.play = play\n   # indented comment");

            Assert.AreEqual(1, table.Count);
            CollectionAssert.IsEmpty(table.Malformed);
        }

        [Test]
        public void Parse_TurnsBackslashNIntoALineBreak()
        {
            var table = StringTable.Parse("headsup.Ricochet.detail = one\\ntwo");

            Assert.IsTrue(table.TryGet("headsup.Ricochet.detail", out var text));
            Assert.AreEqual("one\ntwo", text);
        }

        [Test]
        public void Parse_KeepsAnEqualsSignInsideTheValue()
        {
            var table = StringTable.Parse("a = b = c");

            Assert.IsTrue(table.TryGet("a", out var text));
            Assert.AreEqual("b = c", text);
        }

        [Test]
        public void Parse_ReadsWindowsLineEndings()
        {
            var table = StringTable.Parse("a = one\r\nb = two\r\n");

            Assert.IsTrue(table.TryGet("a", out var text));
            Assert.AreEqual("one", text);
            Assert.IsTrue(table.Contains("b"));
        }

        [Test]
        public void Parse_ReportsAKeyGivenTwice_KeepingTheLast()
        {
            var table = StringTable.Parse("a = first\na = second");

            CollectionAssert.AreEqual(new[] { "a" }, table.Duplicates);
            Assert.IsTrue(table.TryGet("a", out var text));
            Assert.AreEqual("second", text);
        }

        [Test]
        public void Parse_ReportsLinesWithNoKey_ByLineNumber()
        {
            var table = StringTable.Parse("a = one\nno equals sign\n= no key");

            CollectionAssert.AreEqual(new[] { 2, 3 }, table.Malformed);
            Assert.AreEqual(1, table.Count);
        }

        [Test]
        public void Parse_EmptyText_IsAnEmptyTable()
        {
            Assert.AreEqual(0, StringTable.Parse(string.Empty).Count);
            Assert.AreEqual(0, StringTable.Parse(null).Count);
        }
    }
}
