namespace BalloonParty.Configuration.Leaderboard
{
    /// <summary>
    ///     The leaderboards' ids from the Play Console (see <c>Game/Leaderboard/README.md</c>). A board without an id
    ///     leaves the build that sends to it without an online leaderboard.
    /// </summary>
    internal interface ILeaderboardSettings
    {
        /// <summary>The players' board, sent to by builds without cheats.</summary>
        string LiveBoardId { get; }

        /// <summary>The board builds with cheats send to.</summary>
        string TestBoardId { get; }
    }
}
