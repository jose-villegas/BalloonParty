using System;
using Baiyuandian.BounceLight;
using BalloonParty.Configuration.Balloons;
using UnityEngine;

namespace BalloonParty.Display
{
    internal sealed class RingLight : IDisposable
    {
        private static readonly int RingId = Shader.PropertyToID("_Ring");
        private static readonly int DiscoTrailId = Shader.PropertyToID("_DiscoTrail");

        private readonly FieldLight _light;
        private readonly IDisposable _registration;

        internal RingLight(LightField field, Vector3 center, Color color, float halfWidth, float falloff)
        {
            // The field culls against Radius, so it must include the glow outside the ring.
            // Only our FieldAccumulate shader interprets a negative end radius as a ring half-width.
            _light = FieldLight.Segment(center, center, halfWidth, 0f, new LightTint(color), falloff, -halfWidth);
            _registration = field.RegisterLight(_light);
        }

        public void Dispose()
        {
            _registration.Dispose();
        }

        internal void Set(float radius, float intensity)
        {
            _light.Radius = radius - _light.EndRadius;
            _light.Intensity = intensity;
        }

        internal void SetBeads(int count, float turnsPerUnit, float growth, float length)
        {
            // Only Disco has a nonzero endpoint on a ring. It runs one wave at a time, so both
            // the field and the visible trails can read its path in units of the ring half-width.
            var width = -_light.EndRadius;
            _light.EndPosition = _light.Position + Vector3.right * (count / 16f * width);
            if (count > 0)
            {
                Shader.SetGlobalVector(DiscoTrailId, new Vector4(turnsPerUnit * width, growth * width, length / width, 0f));
            }
        }

        internal static void Draw(ref RingLight light, LightField field, RingLightSettings settings, Vector3 center,
            Color tint, float radius, float fade, MaterialPropertyBlock block)
        {
            var intensity = radius > 0f ? settings.Intensity * fade : 0f;
            if (intensity > 0f)
            {
                light ??= new RingLight(field, center, tint, settings.HalfWidth, settings.Falloff);
                light.Set(radius, intensity);
            }
            else
            {
                light?.Dispose();
                light = null;
            }

            block.SetVector(RingId, new Vector4(radius, settings.HalfWidth, settings.CoreWidth, intensity));
        }
    }
}
