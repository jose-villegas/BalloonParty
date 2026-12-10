using TMPro;
using UnityEngine;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>One row of the scoreboard: rank, name, and the level reached with its time; the player's own marked.</summary>
    public class ScoreboardRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _rank;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _reached;

        [Tooltip("Shown behind the player's own row.")]
        [SerializeField] private GameObject _mine;

        internal void Show(ScoreboardRow row)
        {
            _rank.text = row.Rank;
            _name.text = row.Name;
            _reached.text = row.Reached;
            _mine.SetActive(row.IsPlayer);
        }
    }
}
