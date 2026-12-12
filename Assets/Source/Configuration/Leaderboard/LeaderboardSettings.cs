using System;
using UnityEngine;

namespace BalloonParty.Configuration.Leaderboard
{
    /// <summary>Inspector-authored <see cref="ILeaderboardSettings" />.</summary>
    [CreateAssetMenu(menuName = "Configuration/Leaderboard Settings", fileName = "LeaderboardSettings")]
    internal sealed class LeaderboardSettings : ScriptableObject, ILeaderboardSettings
    {
        [Tooltip("The players' leaderboard id, from Play Console > Play Games Services > Leaderboards. Builds " +
                 "without cheats send to it; empty, they have no online leaderboard.")]
        [SerializeField] private string _liveBoardId;

        [Tooltip("The test leaderboard's id. Builds with cheats (Checked) send to it, their country scores too; " +
                 "empty, they have no online leaderboard.")]
        [SerializeField] private string _testBoardId;

        [Tooltip("The countries with a board of their own, each its ISO 3166 code (BR) and its board's id. A player " +
                 "whose phone is in a listed country sends to its board as well as the world's, and the scoreboard " +
                 "has a tab for it; a listed country without an id has neither until it gets one, except in builds " +
                 "with cheats, which send country scores to the test board.")]
        [SerializeField] private CountryBoard[] _countryBoards = Array.Empty<CountryBoard>();

        public string LiveBoardId => _liveBoardId ?? string.Empty;
        public string TestBoardId => _testBoardId ?? string.Empty;

        public bool TryGetCountryBoard(string country, out string boardId)
        {
            boardId = string.Empty;
            if (string.IsNullOrEmpty(country) || _countryBoards == null)
            {
                return false;
            }

            foreach (var board in _countryBoards)
            {
                if (string.Equals(board.Country, country, StringComparison.OrdinalIgnoreCase))
                {
                    boardId = board.BoardId;
                    return true;
                }
            }

            return false;
        }

        [Serializable]
        private struct CountryBoard
        {
            [SerializeField] private string _country;
            [SerializeField] private string _boardId;

            internal string Country => _country ?? string.Empty;
            internal string BoardId => _boardId ?? string.Empty;
        }
    }
}
