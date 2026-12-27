using BalloonParty.Audio;
using UnityEngine;

namespace BalloonParty.Haptics
{
    /// <summary>
    ///     Only admitted voices can pulse. Muting the mixer leaves the player's vibration setting independent.
    /// </summary>
    internal sealed class HapticSoundPlayer : ISoundPlayer
    {
        private readonly ISoundPlayer _sounds;
        private readonly IHapticPlayer _haptics;
        private readonly IHapticsSettings _settings;

        internal HapticSoundPlayer(ISoundPlayer sounds, IHapticPlayer haptics, IHapticsSettings settings)
        {
            _sounds = sounds;
            _haptics = haptics;
            _settings = settings;
        }

        public SoundHandle Play(GameSoundId id, Vector3? position, int? melodicStreak = null, int semitoneOffset = 0,
            float volumeScale = 1f, bool background = false)
        {
            var handle = _sounds.Play(id, position, melodicStreak, semitoneOffset, volumeScale, background);
            if (!background && handle.IsValid && _settings.TryGetCue(id, out var pulse))
            {
                _haptics.Play(pulse);
            }

            return handle;
        }

        public void SetVolumeFactor(SoundHandle handle, float factor)
        {
            _sounds.SetVolumeFactor(handle, factor);
        }

        public void SetPitch(SoundHandle handle, float pitch, float seconds = 0f)
        {
            _sounds.SetPitch(handle, pitch, seconds);
        }

        public void Stop(SoundHandle handle)
        {
            _sounds.Stop(handle);
        }

        public bool IsAlive(SoundHandle handle)
        {
            return _sounds.IsAlive(handle);
        }
    }
}
