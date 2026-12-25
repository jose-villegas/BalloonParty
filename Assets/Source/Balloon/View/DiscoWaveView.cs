using Baiyuandian.BounceLight;
using BalloonParty.Balloon.Reward;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Display;
using BalloonParty.Slots.Actor;
using UnityEngine;
using VContainer;

namespace BalloonParty.Balloon.View
{
    /// <summary>
    ///     Draws the disco ball's wave on the <c>BalloonParty/Sprite/DiscoWave</c> material, whose shader draws the
    ///     white front and the rainbow wash behind it (<see cref="GrowingDiscView" />).
    /// </summary>
    internal sealed class DiscoWaveView : GrowingDiscView, IDiscoWaveView
    {
        private static readonly int FadeFromId = Shader.PropertyToID("_FadeFrom");
        private static readonly int BeadsId = Shader.PropertyToID("_Beads");

        [Inject] private SpeckField _specks;

        private LightField _field;
        private IDiscoWaveSettings _wave;
        private RingLightSettings _settings;
        private RingLight _ring;
        private float _fadeFrom;
        private float _radius;
        private int _emitted;

        protected override void OnDestroy()
        {
            _ring?.Dispose();
            base.OnDestroy();
        }

        [Inject]
        internal void Construct(IBalloonsConfiguration balloons, LightField field)
        {
            var settings = balloons.DiscoWave;
            _field = field;
            _wave = settings;
            _settings = settings.RingLight;
            EdgeMargin = _settings.HalfWidth;
            _fadeFrom = settings.DiscMaterial != null ? settings.DiscMaterial.GetFloat(FadeFromId) : 1f;
            Build(settings.DiscMaterial, settings.SortingLayerName, settings.SortingOrder, "DiscoWaveView");
        }

        public override void SetRadius(float radius, float progress)
        {
            var fade = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(_fadeFrom, 1f, progress));
            RingLight.Draw(ref _ring, _field, _settings, transform.position, Color.white, radius, fade, Block);
            var count = _wave.Spiral ? _wave.BeadCount : 0;
            if (_ring != null)
            {
                var previous = Mathf.Max(0f, progress - _wave.TrailSeconds / _wave.Seconds);
                var reach = radius / BoardDisc.RadiusAt(1f, progress);
                var length = radius - BoardDisc.RadiusAt(reach, previous);
                _ring.SetBeads(count, _wave.TurnsPerUnit, _wave.PeriodGrowth, length);
            }

            Block.SetVector(BeadsId, new Vector4(count, _wave.BeadRadius, 0f, 0f));
            var total = Mathf.FloorToInt(BoardDisc.RadiusAt(_settings.SpeckCount, progress));
            if (radius > _radius)
            {
                _specks.Sweep(transform.position, new Vector4(_radius, radius, 0f, 0f),
                    _settings.SpeckImpulse, Color.white, total - _emitted);
            }

            _emitted = total;
            _radius = radius;
            base.SetRadius(radius, progress);
        }

        public override void Hide()
        {
            _ring?.Dispose();
            _ring = null;
            base.Hide();
        }
    }
}
