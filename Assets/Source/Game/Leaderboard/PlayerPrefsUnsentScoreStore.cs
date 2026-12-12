using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     <see cref="IUnsentScoreStore" /> as one <c>PlayerPrefs</c> string, each board's <c>target:value</c>,
    ///     separated by <c>;</c> (<c>Live:2000000123;Live/BR:2000000123</c>). The string of a single
    ///     <c>board:value</c> kept before country boards reads as that board's world target.
    /// </summary>
    internal sealed class PlayerPrefsUnsentScoreStore : IUnsentScoreStore
    {
        private const string Key = "LeaderboardUnsent";

        public bool TryLoad(LeaderboardTarget target, out long value)
        {
            return Read().TryGetValue(target, out value);
        }

        // Saved at once: the score is waiting because the app may not get another chance this launch.
        public void Write(LeaderboardTarget target, long value)
        {
            var kept = Read();
            kept[target] = value;
            Save(kept);
        }

        public void Clear(LeaderboardTarget target)
        {
            var kept = Read();
            if (kept.Remove(target))
            {
                Save(kept);
            }
        }

        /// <summary>The kept scores in a stored string; an entry that doesn't read is skipped.</summary>
        internal static Dictionary<LeaderboardTarget, long> Parse(string stored)
        {
            var kept = new Dictionary<LeaderboardTarget, long>();
            foreach (var entry in (stored ?? string.Empty).Split(';'))
            {
                var split = entry.LastIndexOf(':');
                if (split <= 0
                    || !TryParseTarget(entry.Substring(0, split), out var target)
                    || !long.TryParse(entry.Substring(split + 1), NumberStyles.Integer, CultureInfo.InvariantCulture,
                        out var value))
                {
                    continue;
                }

                kept[target] = value;
            }

            return kept;
        }

        internal static string Format(IReadOnlyDictionary<LeaderboardTarget, long> kept)
        {
            var text = new StringBuilder();
            foreach (var (target, value) in kept)
            {
                if (text.Length > 0)
                {
                    text.Append(';');
                }

                text.Append(target).Append(':').Append(value.ToString(CultureInfo.InvariantCulture));
            }

            return text.ToString();
        }

        private static bool TryParseTarget(string text, out LeaderboardTarget target)
        {
            target = default;
            var slash = text.IndexOf('/');
            var boardText = slash < 0 ? text : text.Substring(0, slash);
            if (!Enum.TryParse(boardText, out LeaderboardBoard board) || !Enum.IsDefined(typeof(LeaderboardBoard), board))
            {
                return false;
            }

            target = slash < 0 ? LeaderboardTarget.World(board) : LeaderboardTarget.In(board, text.Substring(slash + 1));
            return true;
        }

        private static Dictionary<LeaderboardTarget, long> Read()
        {
            return Parse(PlayerPrefs.GetString(Key, string.Empty));
        }

        private static void Save(IReadOnlyDictionary<LeaderboardTarget, long> kept)
        {
            if (kept.Count == 0)
            {
                PlayerPrefs.DeleteKey(Key);
            }
            else
            {
                PlayerPrefs.SetString(Key, Format(kept));
            }

            PlayerPrefs.Save();
        }
    }
}
