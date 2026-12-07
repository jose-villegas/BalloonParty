using BalloonParty.Audio.Configuration;
using UnityEngine;

namespace BalloonParty.Audio
{
    /// <summary><see cref="IAudioVolumeStore" /> as one float in <c>PlayerPrefs</c> per volume.</summary>
    internal sealed class PlayerPrefsAudioVolumeStore : IAudioVolumeStore
    {
        private const string DefaultPrefix = "Volume.";

        private readonly string _prefix;

        public PlayerPrefsAudioVolumeStore() : this(DefaultPrefix)
        {
        }

        internal PlayerPrefsAudioVolumeStore(string prefix)
        {
            _prefix = prefix;
        }

        public float Read(AudioVolume volume, float fallback)
        {
            return PlayerPrefs.GetFloat(KeyFor(volume), fallback);
        }

        public void Write(AudioVolume volume, float level)
        {
            PlayerPrefs.SetFloat(KeyFor(volume), level);
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }

        internal string KeyFor(AudioVolume volume)
        {
            return _prefix + volume;
        }
    }
}
