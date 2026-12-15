using System;
using BalloonParty.Shared.Messages;
using MessagePipe;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Haptics
{
    /// <summary>
    ///     One knock as a line costs hearts. The cue heard then (<c>GameSoundId.HeartDrain</c>) sounds for every balloon
    ///     the line turns away, which on a full board would knock without a rest.
    /// </summary>
    internal sealed class HeartLossHaptics : IStartable, IDisposable
    {
        private readonly ISubscriber<WaveDamageMessage> _damageSubscriber;
        private readonly IHapticPlayer _haptics;
        private readonly IHapticsSettings _settings;

        private IDisposable _subscription;

        [Inject]
        internal HeartLossHaptics(ISubscriber<WaveDamageMessage> damageSubscriber, IHapticPlayer haptics,
            IHapticsSettings settings)
        {
            _damageSubscriber = damageSubscriber;
            _haptics = haptics;
            _settings = settings;
        }

        public void Start()
        {
            _subscription = _damageSubscriber.Subscribe(_ => _haptics.Play(_settings.HeartLoss));
        }

        public void Dispose()
        {
            _subscription?.Dispose();
        }
    }
}
