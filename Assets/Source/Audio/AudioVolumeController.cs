using System;
using BalloonParty.Audio.Configuration;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Audio
{
    /// <summary>
    ///     Lays the player's volumes (<see cref="IAudioVolumes" />) on the mixer as they change, from the first frame:
    ///     each volume is one exposed parameter on its own group, so it scales every voice of its channels, playing
    ///     or not, under any fade a voice runs itself.
    /// </summary>
    internal sealed class AudioVolumeController : IStartable, IDisposable
    {
        private readonly IAudioVolumes _volumes;
        private readonly IAudioMixerRouter _mixerRouter;
        private readonly CompositeDisposable _subscriptions = new();

        public AudioVolumeController(IAudioVolumes volumes, IAudioMixerRouter mixerRouter)
        {
            _volumes = volumes;
            _mixerRouter = mixerRouter;
        }

        public void Start()
        {
            foreach (AudioVolume volume in Enum.GetValues(typeof(AudioVolume)))
            {
                _volumes.Of(volume).Subscribe(level => _mixerRouter.SetVolume(volume, level)).AddTo(_subscriptions);
            }
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
        }
    }
}
