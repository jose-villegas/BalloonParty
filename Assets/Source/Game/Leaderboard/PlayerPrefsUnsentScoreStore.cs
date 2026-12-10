using System;
using System.Globalization;
using UnityEngine;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary><see cref="IUnsentScoreStore" /> as one <c>PlayerPrefs</c> string, <c>board:value</c>.</summary>
    internal sealed class PlayerPrefsUnsentScoreStore : IUnsentScoreStore
    {
        private const string Key = "LeaderboardUnsent";

        public bool TryLoad(out LeaderboardBoard board, out long value)
        {
            board = LeaderboardBoard.Live;
            value = 0L;
            var stored = PlayerPrefs.GetString(Key, string.Empty);
            var split = stored.IndexOf(':');
            return split > 0
                   && Enum.TryParse(stored.Substring(0, split), out board)
                   && Enum.IsDefined(typeof(LeaderboardBoard), board)
                   && long.TryParse(stored.Substring(split + 1), NumberStyles.Integer, CultureInfo.InvariantCulture,
                       out value);
        }

        // Saved at once: the score is waiting because the app may not get another chance this launch.
        public void Write(LeaderboardBoard board, long value)
        {
            PlayerPrefs.SetString(Key, board + ":" + value.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            if (!PlayerPrefs.HasKey(Key))
            {
                return;
            }

            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
