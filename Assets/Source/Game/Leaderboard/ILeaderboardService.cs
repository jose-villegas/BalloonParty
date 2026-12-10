using System.Threading;
using Cysharp.Threading.Tasks;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>Which leaderboard a score goes to.</summary>
    internal enum LeaderboardBoard
    {
        /// <summary>The players' board.</summary>
        Live,

        /// <summary>
        ///     The board for builds with cheats, so the whole path can be tried on a device without a cheat run
        ///     reaching the players' board.
        /// </summary>
        Test
    }

    /// <summary>
    ///     The seam a leaderboard service (Google Play Games) plugs into. The service keeps each player's best, so a
    ///     score lower than one already there changes nothing. <see cref="NoLeaderboardService" /> stands in for it
    ///     in the Editor and in runs that play themselves.
    /// </summary>
    internal interface ILeaderboardService
    {
        /// <summary>
        ///     Sends a packed <see cref="LeaderboardEntry" />. True once the service has it; false when it couldn't be
        ///     sent (offline, not signed in), for the caller to send again later.
        /// </summary>
        UniTask<bool> SubmitAsync(LeaderboardBoard board, long value, CancellationToken ct);
    }
}
