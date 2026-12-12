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

        /// <summary>The board builds with cheats send to, their country scores too.</summary>
        string TestBoardId { get; }

        /// <summary>
        ///     Whether the country (an ISO 3166 code, <c>BR</c>) is listed for a board of its own, and that board's id:
        ///     empty until the board is made in the Play Console.
        /// </summary>
        bool TryGetCountryBoard(string country, out string boardId);
    }
}
