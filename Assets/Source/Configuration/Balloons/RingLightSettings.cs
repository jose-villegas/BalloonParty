using System;
using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    [Serializable]
    public sealed class RingLightSettings
    {
        [Tooltip("World distance the light reaches on either side of the wave front.")]
        [SerializeField, Min(0.05f)] private float _halfWidth = 0.57f;
        [SerializeField, Min(0f)] private float _intensity = 1.65f;
        [SerializeField, Min(0.1f)] private float _falloff = 1.7f;
        [Tooltip("World width of the bright line between balloons, independent of the light's reach.")]
        [SerializeField, Min(0f)] private float _coreWidth = 0.045f;
        [SerializeField, Min(0f)] private float _speckImpulse = 2.4f;
        [SerializeField, Range(0, 1024)] private int _speckCount = 384;

        public float HalfWidth => _halfWidth;
        public float Intensity => _intensity;
        public float Falloff => _falloff;
        public float CoreWidth => _coreWidth;
        public float SpeckImpulse => _speckImpulse;
        public int SpeckCount => _speckCount;
    }
}
