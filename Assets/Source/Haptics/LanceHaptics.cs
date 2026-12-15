using System;
using System.Collections.Generic;
using BalloonParty.Item.Snipe;
using BalloonParty.Projectile;
using BalloonParty.Projectile.Controller;
using BalloonParty.Projectile.Model;
using BalloonParty.Shared;
using BalloonParty.Shared.Messages;
using MessagePipe;
using Shared.Haptics;
using UniRx;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Haptics
{
    /// <summary>
    ///     A Snipe lance's vibration: a swell that lasts as long as the lance flies to the first wall ahead and peaks
    ///     there, its length worked out as the run begins from its distance, the lance's speed and the slow motion it
    ///     flies in. A run begins as a ball in flight is armed, as a ball armed in the thrower is fired, and as a banked
    ///     charge re-arms a lance at its discharge wall. A lance that turns to its last breath on the way flies longer,
    ///     so its swell starts over at the glide's length. Cruise-earned pierces have none.
    /// </summary>
    internal sealed class LanceHaptics : ISnipeLanceArming, IStartable, IDisposable
    {
        private readonly IHapticPlayer _haptics;
        private readonly IHapticsSettings _settings;
        private readonly IProjectileRegistry _projectiles;
        private readonly IProjectileFlightConfig _config;
        private readonly ProjectileTapResolver _taps;
        private readonly ISubscriber<ProjectileFiredMessage> _firedSubscriber;
        private readonly ISubscriber<ProjectileDoomedStartedMessage> _doomedSubscriber;
        private readonly WallLimits _walls;
        private readonly CompositeDisposable _subscriptions = new();
        private readonly HashSet<IProjectileModel> _armedBeforeLaunch = new();

        // When each lance's swell ends, in real seconds.
        private readonly Dictionary<IProjectileModel, double> _swellEnds = new();

        internal Func<double> Clock { get; set; } = () => Time.realtimeSinceStartupAsDouble;

        internal Func<float> TimeScale { get; set; } = () => Time.timeScale;

        [Inject]
        internal LanceHaptics(
            IHapticPlayer haptics,
            IHapticsSettings settings,
            IProjectileRegistry projectiles,
            IProjectileFlightConfig config,
            ProjectileTapResolver taps,
            ISubscriber<ProjectileFiredMessage> firedSubscriber,
            ISubscriber<ProjectileDoomedStartedMessage> doomedSubscriber)
        {
            _haptics = haptics;
            _settings = settings;
            _projectiles = projectiles;
            _config = config;
            _taps = taps;
            _firedSubscriber = firedSubscriber;
            _doomedSubscriber = doomedSubscriber;
            _walls = new WallLimits(config.LimitsClockwise);
        }

        public void Start()
        {
            _firedSubscriber.Subscribe(OnFired).AddTo(_subscriptions);
            _doomedSubscriber.Subscribe(OnDoomed).AddTo(_subscriptions);
            _projectiles.Retired.Subscribe(OnRetired).AddTo(_subscriptions);
        }

        public void Dispose()
        {
            _subscriptions.Dispose();
        }

        public void OnLanceArmed(IProjectileModel shot)
        {
            if (_projectiles.TryGetInFlightPosition(shot, out var position))
            {
                OnLanceArmedAt(shot, position);
                return;
            }

            _armedBeforeLaunch.Add(shot);
        }

        public void OnLanceArmedAt(IProjectileModel shot, Vector3 point)
        {
            PlayRun(shot, point, shot.Direction, TimeScale(), float.PositiveInfinity);
        }

        // The discharge that re-arms it slows the game from this moment (PierceDischargeEffects), whichever of the two
        // hears of it first.
        public void OnLanceRearmed(IProjectileModel shot, Vector3 wall)
        {
            PlayRun(shot, wall, shot.Direction, Mathf.Min(1f, _config.PierceDischargeTimeScale),
                _config.PierceDischargeTimeScaleDuration);
        }

        private void OnFired(ProjectileFiredMessage message)
        {
            if (_armedBeforeLaunch.Remove(message.Projectile))
            {
                PlayRun(message.Projectile, message.WorldPosition, message.Direction, TimeScale(),
                    float.PositiveInfinity);
            }
        }

        private void OnDoomed(ProjectileDoomedStartedMessage message)
        {
            if (_swellEnds.TryGetValue(message.Projectile, out var end) && Clock() < end)
            {
                Play(message.Projectile,
                    LanceFlight.GlideSeconds(_config, _projectiles.FliesAlone(message.Projectile)));
            }
        }

        private void OnRetired(IProjectileModel shot)
        {
            _armedBeforeLaunch.Remove(shot);
            _swellEnds.Remove(shot);
        }

        private void PlayRun(IProjectileModel shot, Vector3 from, Vector3 direction, float timeScale, float slowSeconds)
        {
            var speed = _taps.SettledSpeed(shot);
            if (speed <= 0f || !_walls.TryFindCrossing(from, direction, out var wall, out _))
            {
                return;
            }

            Play(shot, LanceFlight.RunSeconds(Vector3.Distance(from, wall) / speed, timeScale, slowSeconds));
        }

        private void Play(IProjectileModel shot, float seconds)
        {
            _swellEnds[shot] = Clock() + seconds;
            _haptics.Play(new HapticPulse(
                HapticPrimitive.Swell, _settings.LanceStrength, Mathf.RoundToInt(seconds * 1000f)));
        }
    }
}
