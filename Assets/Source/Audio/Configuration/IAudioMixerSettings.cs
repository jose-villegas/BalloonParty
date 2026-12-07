using UnityEngine.Audio;

namespace BalloonParty.Audio.Configuration
{
    internal interface IAudioMixerSettings
    {
        AudioMixer Mixer { get; }
        float DuckVolumeDb { get; }
        AudioMixerGroup GroupFor(SfxChannel channel);
        string ExposedVolumeParamFor(SfxChannel channel);

        /// <summary>The exposed mixer parameter one of the player's volumes is set on; empty when it has none.</summary>
        string VolumeParamFor(AudioVolume volume);
    }
}
