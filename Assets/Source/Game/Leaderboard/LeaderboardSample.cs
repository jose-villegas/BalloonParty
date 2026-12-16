using System;
using Shared.Leaderboards;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     The made-up page the Editor and a build with checks or cheats show where there is no leaderboard, the same
    ///     every time, so the scoreboard can be seen and tried before its boards are set up.
    /// </summary>
    internal static class LeaderboardSample
    {
        private const long PlayerRank = 23;

        // A country's made-up page has fewer players than the world's, so a switch between them shows.
        private const int CountryPlayers = 4;

        // The made-up page's players, top first.
        private static readonly string[] Names =
        {
            "Mango", "Kiwi", "Rosa", "Tomas", "Aiko", "Lucia", "Ben", "Noor", "Pita", "Ines",
        };

        /// <summary>
        ///     Fewer players today than this week, fewer this week than of all time, and fewer on a country's board
        ///     than the world's; each a little time or a level behind the one above, and the player below them all.
        /// </summary>
        internal static LeaderboardPage Page(LeaderboardTarget target, LeaderboardSpan span, int count)
        {
            var asked = target.IsWorld ? count : Math.Min(count, CountryPlayers);
            var players = Math.Min(Math.Max(asked, 0), span switch
            {
                LeaderboardSpan.Today => 3,
                LeaderboardSpan.Week => 7,
                _ => Names.Length,
            });
            var rows = new LeaderboardRow[players];
            var level = 30 - (int)(LeaderboardSpan.AllTime - span) * 6;
            var seconds = 900d;
            for (var i = 0; i < players; i++)
            {
                rows[i] = new LeaderboardRow(i + 1, Names[i], LeaderboardEntry.Reached(level, seconds).Pack(), false);
                if (i % 2 == 0)
                {
                    seconds += 47.3d;
                }
                else
                {
                    level--;
                    seconds -= 120d;
                }
            }

            var player = new LeaderboardRow(PlayerRank, "You", LeaderboardEntry.Reached(6, 754.2d).Pack(), true);
            return new LeaderboardPage(rows, true, player);
        }
    }
}
