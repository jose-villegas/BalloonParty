using System;
using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    [Serializable]
    public sealed class HeartPulseSettings
    {
        [SerializeField] private Color _tint = new(1f, 0.04f, 0.075f);
        [Tooltip("Peak radius in world units. The specks follow the outward part of the beat.")]
        [SerializeField, Min(0.01f)] private float _radius = 2.2f;
        [SerializeField, Min(0.01f)] private float _expandSeconds = 0.24f;
        [SerializeField, Min(0.01f)] private float _contractSeconds = 0.19f;
        [SerializeField, Min(0f)] private float _intensity = 3.6f;
        [SerializeField, Min(0.1f)] private float _falloff = 1.45f;
        [SerializeField, Range(0, 1024)] private int _speckCount = 256;
        [SerializeField, Min(0f)] private float _speckImpulse = 3.2f;

        public Color Tint => _tint;
        public float Radius => _radius;
        public float ExpandSeconds => _expandSeconds;
        public float ContractSeconds => _contractSeconds;
        public float Intensity => _intensity;
        public float Falloff => _falloff;
        public int SpeckCount => _speckCount;
        public float SpeckImpulse => _speckImpulse;
    }
}
