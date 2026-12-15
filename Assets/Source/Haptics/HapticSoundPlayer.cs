using BalloonParty.Audio;
using UnityEngine;

namespace BalloonParty.Haptics
{
    /// <summary>
    ///     The game's <see cref="ISoundPlayer" />: hands every call to the sound service, and plays a sound cue's pulse
    ///     (<see cref="IHapticsSettings" />) whenever it is asked to sound, so every router's events vibrate without
    ///     knowing of haptics. The pulse plays even where the sound itself is throttled or muted.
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
            float volumeScale = 1f)
        {
            if (_settings.TryGetCue(id, out var pulse))
            {
                _haptics.Play(pulse);
            }

            return _sounds.Play(id, position, melodicStreak, semitoneOffset, volumeScale);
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
