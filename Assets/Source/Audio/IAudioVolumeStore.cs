using BalloonParty.Audio.Configuration;

namespace BalloonParty.Audio
{
    /// <summary>Where <see cref="AudioVolumes" /> keeps the player's volumes between launches.</summary>
    internal interface IAudioVolumeStore
    {
        float Read(AudioVolume volume, float fallback);

        void Write(AudioVolume volume, float level);

        void Flush();
    }
}
