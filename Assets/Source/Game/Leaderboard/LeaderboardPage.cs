using System;
using System.Collections.Generic;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>Which scores a page of the board holds: the service's own time spans, so nothing is counted by us.</summary>
    internal enum LeaderboardSpan
    {
        Today,
        Week,
        AllTime
    }

    /// <summary>How a page's loading went.</summary>
    internal enum LeaderboardStatus
    {
        /// <summary>The page came back; it may have no rows.</summary>
        Loaded,

        /// <summary>The player isn't signed in, and the service shows the board only to those who are.</summary>
        SignedOut,

        /// <summary>The service couldn't be reached, or answered with an error.</summary>
        Failed,

        /// <summary>There is no board here: no service, or none set up for this build.</summary>
        Unavailable
    }

    /// <summary>One player's place on a page: their rank, their name and their packed <see cref="LeaderboardEntry" />.</summary>
    internal readonly struct LeaderboardRow
    {
        internal long Rank { get; }

        /// <summary>The player's name on the service, empty when it couldn't be read.</summary>
        internal string Name { get; }

        internal long Value { get; }

        /// <summary>Whether the row is the player's own.</summary>
        internal bool IsPlayer { get; }

        internal LeaderboardRow(long rank, string name, long value, bool isPlayer)
        {
            Rank = rank;
            Name = name ?? string.Empty;
            Value = value;
            IsPlayer = isPlayer;
        }
    }

    /// <summary>
    ///     A page of the board: the top rows in rank order, and the player's own row wherever they stand, which may be
    ///     among the top rows or far below them.
    /// </summary>
    internal sealed class LeaderboardPage
    {
        internal LeaderboardStatus Status { get; }

        internal IReadOnlyList<LeaderboardRow> Rows { get; }

        /// <summary>Whether the player has a score on this page's span.</summary>
        internal bool HasPlayer { get; }

        internal LeaderboardRow Player { get; }

        internal LeaderboardPage(IReadOnlyList<LeaderboardRow> rows, bool hasPlayer, LeaderboardRow player)
            : this(LeaderboardStatus.Loaded, rows, hasPlayer, player)
        {
        }

        private LeaderboardPage(LeaderboardStatus status, IReadOnlyList<LeaderboardRow> rows, bool hasPlayer,
            LeaderboardRow player)
        {
            Status = status;
            Rows = rows ?? Array.Empty<LeaderboardRow>();
            HasPlayer = hasPlayer;
            Player = player;
        }

        /// <summary>A page that didn't load, for this reason.</summary>
        internal static LeaderboardPage Without(LeaderboardStatus status)
        {
            return new LeaderboardPage(status, Array.Empty<LeaderboardRow>(), false, default);
        }
    }
}
