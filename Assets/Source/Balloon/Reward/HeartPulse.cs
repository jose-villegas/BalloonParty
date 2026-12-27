using System;
using Baiyuandian.BounceLight;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Game.Run;
using BalloonParty.Shared.Messages;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Capabilities;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace BalloonParty.Balloon.Reward
{
    internal sealed class HeartPulse : IStartable, ITickable, IRunResettable, IDisposable
    {
        private readonly ISubscriber<ActorHitMessage> _hits;
        private readonly HeartPulseSettings _settings;
        private readonly LightField _field;
        private readonly SpeckField _specks;

        private IDisposable _subscription;
        private IDisposable _registration;
        private FieldLight _light;
        private float _elapsed;

        public int ResetOrder => RunResetOrder.Quiesce;

        public HeartPulse(ISubscriber<ActorHitMessage> hits, IBalloonsConfiguration balloons,
            LightField field, SpeckField specks)
        {
            _hits = hits;
            _settings = balloons.HeartPulse;
            _field = field;
            _specks = specks;
        }

        public void Start()
        {
            _subscription = _hits.Subscribe(OnHit);
        }

        public void Tick()
        {
            if (_light != null)
            {
                Advance(Time.deltaTime);
            }
        }

        public void ResetRun(int generation)
        {
            Stop();
        }

        public void Dispose()
        {
            _subscription?.Dispose();
            Stop();
        }

        internal void OnHit(ActorHitMessage hit)
        {
            if (hit.Outcome != HitOutcome.Pop || hit.Actor is not HeartBalloonModel)
            {
                return;
            }

            Stop();
            _elapsed = 0f;
            _light = new FieldLight(hit.WorldPosition, 0f, 0f, new LightTint(_settings.Tint), _settings.Falloff);
            if (_settings.Intensity > 0f)
            {
                _registration = _field.RegisterLight(_light);
            }
        }

        internal void Advance(float seconds)
        {
            if (_light == null || seconds <= 0f)
            {
                return;
            }

            // Only the light contracts. Even when a frame straddles the peak, emit all the way to it.
            var expand = _settings.ExpandSeconds;
            var previous = _elapsed;
            _elapsed += seconds;
            if (previous < expand)
            {
                var from = BoardDisc.RadiusAt(1f, previous / expand);
                var to = BoardDisc.RadiusAt(1f, Mathf.Min(1f, _elapsed / expand));
                var fresh = Mathf.FloorToInt(to * _settings.SpeckCount) - Mathf.FloorToInt(from * _settings.SpeckCount);
                _specks.Sweep(_light.Position, new Vector4(from, to, 0f, 0f) * _settings.Radius,
                    _settings.SpeckImpulse, _settings.Tint, fresh);
            }

            var scale = ScaleAt(_elapsed, _settings);
            _light.Radius = _light.EndRadius = _settings.Radius * scale;
            _light.Intensity = _settings.Intensity * scale;
            if (scale <= 0f)
            {
                Stop();
            }
        }

        internal static float ScaleAt(float seconds, HeartPulseSettings settings)
        {
            var t = seconds <= settings.ExpandSeconds
                ? seconds / settings.ExpandSeconds
                : 1f - (seconds - settings.ExpandSeconds) / settings.ContractSeconds;
            return BoardDisc.RadiusAt(1f, Mathf.Clamp01(t));
        }

        private void Stop()
        {
            _registration?.Dispose();
            _registration = null;
            _light = null;
        }
    }
}
