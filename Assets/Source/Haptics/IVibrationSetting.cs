using UniRx;

namespace BalloonParty.Haptics
{
    /// <summary>The player's vibration strength, 0 (off) to 1 (each pulse at its full strength), kept between launches.</summary>
    internal interface IVibrationSetting
    {
        IReadOnlyReactiveProperty<float> Level { get; }

        /// <summary>The device can vibrate: the settings menu hides the slider where it can't.</summary>
        bool Supported { get; }

        /// <summary>Sets the strength, kept to 0..1. It holds at once; <see cref="Save" /> keeps it past a kill.</summary>
        void Set(float level);

        /// <summary>Plays the slider's pulse at the strength set, unless one played too recently.</summary>
        void Preview();

        /// <summary>Plays the pulse of another slider passing one of its notches.</summary>
        void Notch();

        /// <summary>Writes the strength to the device's storage, which a slider's every move would be too often for.</summary>
        void Save();
    }
}
