using BalloonParty.Audio;
using Shared.Haptics;

namespace BalloonParty.Haptics
{
    /// <summary>
    ///     The pulses the game plays: one for each sound cue that has one, the pops' of a lightning
    ///     chain, a lance's, lost hearts' and the settings menu's sliders'.
    /// </summary>
    internal interface IHapticsSettings
    {
        /// <summary>The pulse of the balloons a lightning chain pops.</summary>
        HapticPulse ChainPop { get; }

        /// <summary>The least time between two of a chain's pulses, in real seconds.</summary>
        float ChainPopIntervalSeconds { get; }

        /// <summary>The pulse of a line that costs hearts.</summary>
        HapticPulse HeartLoss { get; }

        /// <summary>How strong a lance's swell is as it reaches its wall, at full intensity.</summary>
        float LanceStrength { get; }

        /// <summary>The pulse of a volume slider at each tenth it passes.</summary>
        HapticPulse SliderNotch { get; }

        /// <summary>The pulse the vibration slider plays at its new strength as it moves.</summary>
        HapticPulse Preview { get; }

        /// <summary>The least time between two of the slider's pulses, in real seconds.</summary>
        float PreviewIntervalSeconds { get; }

        /// <returns>Whether the sound cue plays a pulse with it.</returns>
        bool TryGetCue(GameSoundId sound, out HapticPulse pulse);
    }
}
