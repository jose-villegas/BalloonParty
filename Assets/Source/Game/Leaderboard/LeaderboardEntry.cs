using System;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     A run's place on the leaderboard: the level it reached and the run clock when it got there, packed into
    ///     the one whole number a leaderboard ranks, higher better. The level is in the high digits and the time,
    ///     inverted, in the low ones, so a higher level always ranks above a lower one and on the same level a
    ///     shorter time ranks higher.
    /// </summary>
    internal readonly struct LeaderboardEntry
    {
        // The low digits hold tenths of a second: room for about 115 days of play.
        internal const long TimeSlots = 100_000_000L;
        internal const long MaxTenths = TimeSlots - 1L;

        internal int Level { get; }

        /// <summary>The run clock when the level was reached, in tenths of a second.</summary>
        internal long Tenths { get; }

        internal double Seconds => Tenths / 10d;

        internal LeaderboardEntry(int level, long tenths)
        {
            Level = level;
            Tenths = tenths;
        }

        /// <summary>The level reached at that many seconds on the run clock, the time cut to the tenth below.</summary>
        internal static LeaderboardEntry Reached(int level, double seconds)
        {
            // Clamped before the cast: NaN or a time past the room would cast to a value of another level.
            var tenths = seconds > 0d ? Math.Min(Math.Floor(seconds * 10d), MaxTenths) : 0d;
            return new LeaderboardEntry(level, (long)tenths);
        }

        internal static LeaderboardEntry Unpack(long value)
        {
            return new LeaderboardEntry((int)(value / TimeSlots), MaxTenths - value % TimeSlots);
        }

        internal long Pack()
        {
            return Level * TimeSlots + (MaxTenths - Tenths);
        }
    }
}
