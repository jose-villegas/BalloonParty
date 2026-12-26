using System;
using BalloonParty.Configuration;
using BalloonParty.Configuration.Level;
using BalloonParty.Scenario;
using BalloonParty.Shared;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Messages;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace BalloonParty.Audio.Routing
{
    internal sealed class DisturbanceSoundRouter : IStartable, IPostTickable, IDisposable
    {
        private const float MinimumDisplacement = 1f;

        private readonly ISoundPlayer _player;
        private readonly IActiveScenario _scenario;
        private readonly INavigation _navigation;
        private readonly ImpactEventBus _bus;
        private readonly IGameDisplayConfiguration _display;
        private readonly ISubscriber<PierceDischargedMessage> _discharges;

        private IDisposable _subscription;
        private Vector3 _position;
        private float _gain;

        public DisturbanceSoundRouter(ISoundPlayer player, IActiveScenario scenario, INavigation navigation,
            ImpactEventBus bus, IGameDisplayConfiguration display, ISubscriber<PierceDischargedMessage> discharges)
        {
            _player = player;
            _scenario = scenario;
            _navigation = navigation;
            _bus = bus;
            _display = display;
            _discharges = discharges;
        }

        public void Start()
        {
            _subscription = _discharges.Subscribe(OnDischarged);
        }

        public void PostTick()
        {
            var cue = _scenario.Current.Value.Kind switch
            {
                ScenarioKind.Sky => GameSoundId.SkyGust,
                ScenarioKind.Ground => GameSoundId.GrassRustle,
                ScenarioKind.Water => GameSoundId.WaterSurge,
                _ => GameSoundId.None
            };
            if (cue == GameSoundId.None || _navigation.Current.Value != NavigationState.Game)
            {
                _gain = 0f;
                return;
            }

            // Read alongside WaterImpactCollector, before LateTick clears the frame.
            // A piercing wake reports two stretches per step, even in a single flight.
            var impacts = _bus.Pending;
            for (var i = 0; i < impacts.Count; i++)
            {
                var impact = impacts[i];
                var blast = impact.Blast;
                if (!blast.IsBlast || blast.Line.sqrMagnitude > 0f)
                {
                    continue;
                }

                // Crater volume scales with area times depth. A wide stamp alone barely moves water.
                var displacement = blast.Radius * blast.Radius * blast.Strength;
                if (displacement >= MinimumDisplacement)
                {
                    Consider(impact.Position, Math.Min(1f, 0.6f + 0.1f * displacement));
                }
            }

            if (_gain > 0f)
            {
                _player.Play(cue, _position, volumeScale: _gain);
                _gain = 0f;
            }
        }

        public void Dispose()
        {
            _subscription?.Dispose();
        }

        private void OnDischarged(PierceDischargedMessage message)
        {
            // The shockwave is centred on the shattered line, behind the wall contact.
            if (message.ToughCount > 0)
            {
                Consider(message.Center, Math.Min(0.9f, 0.6f + 0.06f * message.ToughCount));
            }
        }

        private void Consider(Vector3 position, float gain)
        {
            if (gain <= _gain)
            {
                return;
            }

            var half = _display.ViewSize() * 0.5f;
            if (Math.Abs(position.x) <= half.x && Math.Abs(position.y) <= half.y)
            {
                _position = position;
                _gain = gain;
            }
        }
    }
}
