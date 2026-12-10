using BalloonParty.Game.Leaderboard;
using NUnit.Framework;

namespace BalloonParty.Tests.Game
{
    [TestFixture]
    public class LeaderboardEntryTests
    {
        [Test]
        public void Pack_ThenUnpack_KeepsTheLevelAndTime()
        {
            var entry = LeaderboardEntry.Reached(14, 751.38d);

            var unpacked = LeaderboardEntry.Unpack(entry.Pack());

            Assert.AreEqual(14, unpacked.Level);
            Assert.AreEqual(7513L, unpacked.Tenths, "cut to the tenth below");
            Assert.AreEqual(751.3d, unpacked.Seconds, 1e-9);
        }

        [Test]
        public void AHigherLevel_RanksHigher_HoweverLongItTook()
        {
            var slow = LeaderboardEntry.Reached(15, 9_000_000d).Pack();
            var fast = LeaderboardEntry.Reached(14, 0d).Pack();

            Assert.Greater(slow, fast);
        }

        [Test]
        public void OnTheSameLevel_TheShorterTime_RanksHigher()
        {
            var faster = LeaderboardEntry.Reached(14, 600d).Pack();
            var slower = LeaderboardEntry.Reached(14, 600.5d).Pack();

            Assert.Greater(faster, slower);
        }

        [Test]
        public void ATimePastTheRoomForIt_IsClampedAndStillBelowTheNextLevel()
        {
            var entry = LeaderboardEntry.Reached(14, 1e12d);

            Assert.AreEqual(LeaderboardEntry.MaxTenths, entry.Tenths);
            Assert.AreEqual(14, LeaderboardEntry.Unpack(entry.Pack()).Level);
            Assert.Less(entry.Pack(), LeaderboardEntry.Reached(15, 1e12d).Pack());
        }

        [Test]
        public void ANegativeTime_CountsAsZero()
        {
            Assert.AreEqual(0L, LeaderboardEntry.Reached(3, -5d).Tenths);
        }
    }
}
