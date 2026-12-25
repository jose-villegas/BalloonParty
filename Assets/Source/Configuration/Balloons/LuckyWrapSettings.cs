using System;
using System.Collections.Generic;
using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    public interface ILuckyWrapSettings
    {
        int SureLevel { get; }
        float Chance { get; }
        IReadOnlyList<float> PurpleChances { get; }
        float GoldChance { get; }
        int SilverMultiplier { get; }
        int GoldMultiplier { get; }
        float ReleaseSeconds { get; }
        float CatchSeconds { get; }
        float SweepSeconds { get; }
        float ReturnSeconds { get; }
        float WindSeconds { get; }
        Color SilverLight { get; }
        Color GoldLight { get; }
        RingLightSettings RingLight { get; }
        Material Foil { get; }
        Material Streamer { get; }
        Material GiftMaterial { get; }
        Sprite Gift { get; }
        Sprite Silver { get; }
        Sprite Gold { get; }
        ParticleSystem SilverParticles { get; }
        ParticleSystem GoldParticles { get; }
    }

    [Serializable]
    public sealed class LuckyWrapSettings : ILuckyWrapSettings
    {
        [SerializeField, Min(1)] private int _sureLevel = 7;
        [SerializeField, Range(0, 1)] private float _chance = 0.2f;
        [SerializeField] private float[] _purpleChances = { 1f, 0.3f, 0.18f };
        [SerializeField, Range(0, 1)] private float _goldChance = 0.2f;
        [SerializeField, Min(2)] private int _silverMultiplier = 3;
        [SerializeField, Min(3)] private int _goldMultiplier = 7;
        [SerializeField, Min(0.01f)] private float _releaseSeconds = 0.18f;
        [SerializeField, Min(0f)] private float _catchSeconds = 0.21f;
        [SerializeField, Min(0.01f)] private float _sweepSeconds = 0.62f;
        [SerializeField, Min(0f)] private float _returnSeconds = 0.16f;
        [SerializeField, Min(0.01f)] private float _windSeconds = 0.13f;

        [Header("Outcome colours")]
        [SerializeField] private Color _silverLight = new(0.69f, 0.86f, 1f);
        [SerializeField] private Color _goldLight = new(1f, 0.65f, 0.16f);
        [SerializeField] private RingLightSettings _ringLight = new();

        [Header("Artwork")]
        [SerializeField] private Material _foil;
        [SerializeField] private Material _streamer;
        [SerializeField] private Material _giftMaterial;
        [SerializeField] private Sprite _gift;
        [SerializeField] private Sprite _silver;
        [SerializeField] private Sprite _gold;
        [SerializeField] private ParticleSystem _silverParticles;
        [SerializeField] private ParticleSystem _goldParticles;

        public int SureLevel => _sureLevel;
        public float Chance => _chance;
        public IReadOnlyList<float> PurpleChances => _purpleChances;
        public float GoldChance => _goldChance;
        public int SilverMultiplier => _silverMultiplier;
        public int GoldMultiplier => Mathf.Max(_goldMultiplier, _silverMultiplier + 1);
        public float ReleaseSeconds => _releaseSeconds;
        public float CatchSeconds => _catchSeconds;
        public float SweepSeconds => _sweepSeconds;
        public float ReturnSeconds => _returnSeconds;
        public float WindSeconds => _windSeconds;
        public Color SilverLight => _silverLight;
        public Color GoldLight => _goldLight;
        public RingLightSettings RingLight => _ringLight;
        public Material Foil => _foil;
        public Material Streamer => _streamer;
        public Material GiftMaterial => _giftMaterial;
        public Sprite Gift => _gift;
        public Sprite Silver => _silver;
        public Sprite Gold => _gold;
        public ParticleSystem SilverParticles => _silverParticles;
        public ParticleSystem GoldParticles => _goldParticles;
    }
}
