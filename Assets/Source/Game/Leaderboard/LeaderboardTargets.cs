using System.Collections.Generic;
using BalloonParty.Configuration.Leaderboard;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     The boards this build sends to and the scoreboard reads: the world's, and the player's country's when the
    ///     settings give that country a board (<see cref="LeaderboardBoards.HasCountryBoard" />). Fixed for the launch:
    ///     the country is read once.
    /// </summary>
    internal sealed class LeaderboardTargets
    {
        private readonly List<LeaderboardTarget> _all = new(2);

        internal LeaderboardTarget World { get; }

        internal bool HasCountry { get; }

        /// <summary>The player's country's board; the world's when <see cref="HasCountry" /> is false.</summary>
        internal LeaderboardTarget Country { get; }

        /// <summary>The world's, then the country's when there is one.</summary>
        internal IReadOnlyList<LeaderboardTarget> All => _all;

        /// <summary>An empty <paramref name="country" /> means no country board; <see cref="For" /> asks the settings.</summary>
        internal LeaderboardTargets(LeaderboardBoard board, string country)
        {
            World = LeaderboardTarget.World(board);
            HasCountry = !string.IsNullOrEmpty(country);
            Country = HasCountry ? LeaderboardTarget.In(board, country) : World;
            _all.Add(World);
            if (HasCountry)
            {
                _all.Add(Country);
            }
        }

        internal static LeaderboardTargets For(ILeaderboardSettings settings, LeaderboardBoard board, string country)
        {
            return new LeaderboardTargets(board,
                LeaderboardBoards.HasCountryBoard(settings, board, country) ? country : string.Empty);
        }
    }
}
