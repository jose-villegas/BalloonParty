using System;
using System.Globalization;
using UnityEngine;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     <see cref="IRunClockStore" /> as one <c>PlayerPrefs</c> string, <c>seed:seconds</c>. A write only sets
    ///     the key, as the clock writes every second of play; the prefs go to disk when the app loses focus, which
    ///     on a phone comes before the OS can kill it.
    /// </summary>
    internal sealed class PlayerPrefsRunClockStore : IRunClockStore, IDisposable
    {
        private const string Key = "RunClock";

        public PlayerPrefsRunClockStore()
        {
            Application.focusChanged += OnFocusChanged;
        }

        public void Dispose()
        {
            Application.focusChanged -= OnFocusChanged;
        }

        public bool TryLoad(int runSeed, out double seconds)
        {
            seconds = 0d;
            var stored = PlayerPrefs.GetString(Key, string.Empty);
            var split = stored.IndexOf(':');
            if (split < 0
                || !int.TryParse(stored.Substring(0, split), NumberStyles.Integer, CultureInfo.InvariantCulture,
                    out var seed)
                || seed != runSeed)
            {
                return false;
            }

            return double.TryParse(stored.Substring(split + 1), NumberStyles.Float, CultureInfo.InvariantCulture,
                out seconds) && seconds >= 0d;
        }

        public void Write(int runSeed, double seconds)
        {
            PlayerPrefs.SetString(Key,
                runSeed.ToString(CultureInfo.InvariantCulture) + ":" + seconds.ToString("R", CultureInfo.InvariantCulture));
        }

        public void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
        }

        private static void OnFocusChanged(bool focused)
        {
            if (!focused)
            {
                PlayerPrefs.Save();
            }
        }
    }
}
