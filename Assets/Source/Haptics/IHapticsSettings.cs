using BalloonParty.Audio;
using Shared.Haptics;

namespace BalloonParty.Haptics
{
    /// <summary>The pulses the game plays: one for each sound cue that has one, and the vibration slider's.</summary>
    internal interface IHapticsSettings
    {
        /// <summary>The pulse the vibration slider plays at its new strength as it moves.</summary>
        HapticPulse Preview { get; }

        /// <summary>The least time between two of the slider's pulses, in real seconds.</summary>
        float PreviewIntervalSeconds { get; }

        /// <returns>Whether the sound cue plays a pulse with it.</returns>
        bool TryGetCue(GameSoundId sound, out HapticPulse pulse);
    }
}
