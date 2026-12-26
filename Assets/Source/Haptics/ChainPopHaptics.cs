using System;
using BalloonParty.Audio;
using BalloonParty.Shared.Extensions;
using BalloonParty.Shared.Messages;
using MessagePipe;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Haptics
{
    /// <summary>
    ///     A click along a lightning chain as it pops its balloons, at most once per
    ///     <see cref="IHapticsSettings.ChainPopIntervalSeconds" /> so a long chain crackles rather than buzzes. Those
    ///     pops sound as any other, so no sound cue of theirs can carry the pulse (<see cref="HapticSoundPlayer" />).
    /// </summary>
    internal sealed class ChainPopHaptics : IStartable, IDisposable
    {
        private readonly ISubscriber<ActorHitMessage> _hitSubscriber;
        private readonly IHapticPlayer _haptics;
        private readonly ShotFocus _focus;
        private readonly IHapticsSettings _settings;
        private readonly Func<double> _clock;

        private IDisposable _subscription;
        private double _lastPulse = double.NegativeInfinity;

        [Inject]
        public ChainPopHaptics(ISubscriber<ActorHitMessage> hitSubscriber, IHapticPlayer haptics,
            IHapticsSettings settings, ShotFocus focus)
            : this(hitSubscriber, haptics, settings, focus, () => Time.realtimeSinceStartupAsDouble)
        {
        }

        /// <param name="clock">Real seconds.</param>
        internal ChainPopHaptics(ISubscriber<ActorHitMessage> hitSubscriber, IHapticPlayer haptics,
            IHapticsSettings settings, ShotFocus focus, Func<double> clock)
        {
            _hitSubscriber = hitSubscriber;
            _haptics = haptics;
            _focus = focus;
            _settings = settings;
            _clock = clock;
        }

        public void Start()
        {
            _subscription = _hitSubscriber.Subscribe(OnActorHit);
        }

        public void Dispose()
        {
            _subscription?.Dispose();
        }

        private void OnActorHit(ActorHitMessage message)
        {
            if (!message.IsChainPop() || !_focus.IsOpening(message.Context.Projectile))
            {
                return;
            }

            var now = _clock();
            if (now - _lastPulse < _settings.ChainPopIntervalSeconds)
            {
                return;
            }

            _lastPulse = now;
            _haptics.Play(_settings.ChainPop);
        }
    }
}
