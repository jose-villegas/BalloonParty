using System;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>Where a score goes: the build's board (<see cref="LeaderboardBoard" />), the world's or one country's.</summary>
    internal readonly struct LeaderboardTarget : IEquatable<LeaderboardTarget>
    {
        private readonly string _country;

        internal LeaderboardBoard Board { get; }

        /// <summary>The country's ISO 3166 code (<c>BR</c>); empty for the world's board.</summary>
        internal string Country => _country ?? string.Empty;

        internal bool IsWorld => Country.Length == 0;

        private LeaderboardTarget(LeaderboardBoard board, string country)
        {
            Board = board;
            _country = country ?? string.Empty;
        }

        internal static LeaderboardTarget World(LeaderboardBoard board)
        {
            return new LeaderboardTarget(board, string.Empty);
        }

        internal static LeaderboardTarget In(LeaderboardBoard board, string country)
        {
            return new LeaderboardTarget(board, country);
        }

        public bool Equals(LeaderboardTarget other)
        {
            return Board == other.Board && string.Equals(Country, other.Country, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is LeaderboardTarget other && Equals(other);
        }

        public override int GetHashCode()
        {
            return ((int)Board * 397) ^ StringComparer.Ordinal.GetHashCode(Country);
        }

        /// <summary><c>Live</c> for the world's board, <c>Live/BR</c> for a country's: how it is logged and kept.</summary>
        public override string ToString()
        {
            return IsWorld ? Board.ToString() : Board + "/" + Country;
        }
    }
}
