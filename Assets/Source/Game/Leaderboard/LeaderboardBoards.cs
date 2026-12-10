using BalloonParty.Configuration.Leaderboard;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>Which board a build sends to, and its id.</summary>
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

        /// <summary>The board's id in the settings, empty when it has none.</summary>
        internal static string IdIn(ILeaderboardSettings settings, LeaderboardBoard board)
        {
            if (settings == null)
            {
                return string.Empty;
            }

            return board == LeaderboardBoard.Test ? settings.TestBoardId : settings.LiveBoardId;
        }
    }
}
