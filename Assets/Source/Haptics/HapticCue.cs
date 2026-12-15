using System;
using BalloonParty.Audio;
using Shared.Haptics;

namespace BalloonParty.Haptics
{
    /// <summary>The pulse a sound cue plays with it.</summary>
    [Serializable]
    internal struct HapticCue
    {
        public GameSoundId Sound;
        public HapticPulse Pulse;

        public HapticCue(GameSoundId sound, HapticPrimitive primitive, float strength, int milliseconds)
        {
            Sound = sound;
            Pulse = new HapticPulse(primitive, strength, milliseconds);
        }
    }
}
