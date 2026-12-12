using System.Threading;
using Cysharp.Threading.Tasks;
using UniRx;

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
    ///     The seam a leaderboard service (Google Play Games) plugs into: the game sends to it, and the launch screen's
    ///     scoreboard reads it. The service keeps each player's best, so a score lower than one already there changes
    ///     nothing. <see cref="NoLeaderboardService" /> stands in for it in the Editor and in runs that play themselves.
    /// </summary>
    internal interface ILeaderboardService
    {
        /// <summary>Whether the player is signed in to the service, which scores can only be sent while they are.</summary>
        IReadOnlyReactiveProperty<bool> SignedIn { get; }

        /// <summary>The sign-in the player asks for; true once signed in.</summary>
        UniTask<bool> SignInAsync(CancellationToken ct);

        /// <summary>
        ///     Sends a packed <see cref="LeaderboardEntry" />. True once the service has it; false when it couldn't be
        ///     sent (offline, not signed in), for the caller to send again later.
        /// </summary>
        UniTask<bool> SubmitAsync(LeaderboardTarget target, long value, CancellationToken ct);

        /// <summary>
        ///     Reads the top <paramref name="count" /> rows of <paramref name="span" /> on the target, with the player's
        ///     own row wherever they stand. A page that couldn't be read says why (<see cref="LeaderboardPage.Status" />)
        ///     rather than throwing.
        /// </summary>
        UniTask<LeaderboardPage> LoadAsync(LeaderboardTarget target, LeaderboardSpan span, int count,
            CancellationToken ct);
    }
}
