using UnityEngine;

namespace BalloonParty.Haptics
{
    /// <summary><see cref="IVibrationStore" /> as one float in <c>PlayerPrefs</c>.</summary>
    internal sealed class PlayerPrefsVibrationStore : IVibrationStore
    {
        internal const string Key = "Haptics.Intensity";

        public float Read(float fallback)
        {
            return PlayerPrefs.GetFloat(Key, fallback);
        }

        public void Write(float level)
        {
            PlayerPrefs.SetFloat(Key, level);
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }
    }
}
