using BalloonParty.Audio.Configuration;
using UnityEngine.Audio;

namespace BalloonParty.Audio
{
    internal interface IAudioMixerRouter
    {
        AudioMixerGroup GroupFor(SfxChannel channel);
        void SetChannelDucked(SfxChannel channel, bool ducked);

        /// <summary>Sets one of the player's volumes on the mixer, 0 (silent) to 1 (as mixed).</summary>
        void SetVolume(AudioVolume volume, float level);
    }
}
