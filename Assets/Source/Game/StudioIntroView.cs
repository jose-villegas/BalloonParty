using BalloonParty.Audio;
using BalloonParty.Audio.Configuration;
using Shared.Baiyuandian;
using VContainer;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The studio's logo, the package's <see cref="BaiyuandianIntro" />: played once as the app opens, over the launch
    ///     screen. Coming back to the launch screen from a run loads the Launcher scene again, and the logo doesn't
    ///     play then.
    /// </summary>
    internal sealed class StudioIntroView : BaiyuandianIntro
    {
        // The logo's sound goes through the effects' group, so the player's effects volume sets it.
        [Inject]
        internal void Construct(IAudioMixerRouter mixer)
        {
            Sound.outputAudioMixerGroup = mixer.GroupFor(SfxChannel.UI);
        }
    }
}
