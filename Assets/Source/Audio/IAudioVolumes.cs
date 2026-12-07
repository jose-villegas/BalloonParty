using BalloonParty.Audio.Configuration;
using UniRx;

namespace BalloonParty.Audio
{
    /// <summary>The player's volumes, 0 (silent) to 1 (as mixed), kept between launches.</summary>
    internal interface IAudioVolumes
    {
        IReadOnlyReactiveProperty<float> Of(AudioVolume volume);

        /// <summary>Sets a volume, kept to 0..1. It holds at once; <see cref="Save" /> keeps it past a kill.</summary>
        void Set(AudioVolume volume, float level);

        /// <summary>Writes the volumes to the device's storage, which a slider's every move would be too often for.</summary>
        void Save();
    }
}
