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

        [Tooltip("The test leaderboard's id. Builds with cheats (Checked) send to it; empty, they have no online " +
                 "leaderboard.")]
        [SerializeField] private string _testBoardId;

        public string LiveBoardId => _liveBoardId ?? string.Empty;
        public string TestBoardId => _testBoardId ?? string.Empty;
    }
}
