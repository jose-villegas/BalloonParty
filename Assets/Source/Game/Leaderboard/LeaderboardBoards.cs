using BalloonParty.Configuration.Leaderboard;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>Which board a build sends to, and each target's id.</summary>
    internal static class LeaderboardBoards
    {
        /// <summary>
        ///     The test board for a build with cheats, so no cheat run reaches the players' board; the live one
        ///     otherwise.
        /// </summary>
        internal static LeaderboardBoard ForThisBuild()
        {
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            return LeaderboardBoard.Test;
#else
            return LeaderboardBoard.Live;
#endif
        }

        /// <summary>
        ///     The target's id in the settings, empty when it has none. A build with cheats sends every score, its
        ///     country's too, to the test board, so no cheat run reaches a live country board either.
        /// </summary>
        internal static string IdIn(ILeaderboardSettings settings, LeaderboardTarget target)
        {
            if (settings == null)
            {
                return string.Empty;
            }

            if (target.Board == LeaderboardBoard.Test)
            {
                return settings.TestBoardId;
            }

            if (target.IsWorld)
            {
                return settings.LiveBoardId;
            }

            return settings.TryGetCountryBoard(target.Country, out var id) ? id : string.Empty;
        }

        /// <summary>
        ///     Whether the country has a board on this build's board: listed with an id, or in a build with cheats
        ///     listed at all, since its scores go to the test board.
        /// </summary>
        internal static bool HasCountryBoard(ILeaderboardSettings settings, LeaderboardBoard board, string country)
        {
            if (settings == null || string.IsNullOrEmpty(country) || !settings.TryGetCountryBoard(country, out var id))
            {
                return false;
            }

            return board == LeaderboardBoard.Test || !string.IsNullOrWhiteSpace(id);
        }
    }
}
