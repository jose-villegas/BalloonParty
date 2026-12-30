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
        Material Slivers { get; }
        float SliverSpeed { get; }
        float SliverSpacing { get; }
        float BalloonsPerSliver { get; }
        float SliverSize { get; }
        float OrbitRadius { get; }
        float OrbitPitch { get; }
        float ShellPadding { get; }
        int SpecksPerGap { get; }
        float SpeckSize { get; }
        float SpeckTrailLength { get; }
        float SpeckTrailMax { get; }
        float WispSpeed { get; }
        float WispLength { get; }
        float WispWidth { get; }
        float WispOpacity { get; }
        float WispShadow { get; }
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

        [Header("Wrapped groups")]
        [SerializeField] private Material _slivers;
        [Tooltip("Travel along the paths in slot widths per second.")]
        [SerializeField, Min(0f)] private float _sliverSpeed = 7.5f;
        [Tooltip("Mean gap along the perimeter in slot widths.")]
        [SerializeField, Min(0.5f)] private float _sliverSpacing = 2.3f;
        [Tooltip("Balloons per additional curl travelling across the front of the group.")]
        [SerializeField, Min(0.5f)] private float _balloonsPerSliver = 1.5f;
        [SerializeField, Min(0.01f)] private float _sliverSize = 0.34f;
        [SerializeField, Min(0f)] private float _orbitRadius = 0.085f;
        [Tooltip("Slot widths travelled per revolution around the path tangent.")]
        [SerializeField, Min(0.1f)] private float _orbitPitch = 2.4f;
        [Tooltip("Extra radius in slot widths for the shared foil surface. Does not affect collisions.")]
        [SerializeField, Range(0f, 0.4f)] private float _shellPadding = 0.31f;
        [SerializeField, Range(0, 8)] private int _specksPerGap = 4;
        [SerializeField, Min(0.01f)] private float _speckSize = 0.072f;
        [Tooltip("Stretch each grain along its motion by speed times this duration. Zero keeps round dots.")]
        [SerializeField, Min(0f)] private float _speckTrailLength = 0.055f;
        [Tooltip("Maximum added length in world units, as for the reward specks in SpeckField.")]
        [SerializeField, Min(0f)] private float _speckTrailMax = 0.15f;
        [Tooltip("Travel of the fine currents around the rim and through creases in slot widths per second.")]
        [SerializeField, Min(0f)] private float _wispSpeed = 4.5f;
        [Tooltip("Length of each current in slot widths, limited to leave gaps around the rim.")]
        [SerializeField, Range(0f, 3f)] private float _wispLength = 1.9f;
        [SerializeField, Min(0f)] private float _wispWidth = 0.034f;
        [SerializeField, Range(0f, 1f)] private float _wispOpacity = 0.78f;
        [Tooltip("Strength of the soft shadow beneath each strand, relative to its opacity.")]
        [SerializeField, Range(0f, 1f)] private float _wispShadow = 0.46f;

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
        public Material Slivers => _slivers;
        public float SliverSpeed => _sliverSpeed;
        public float SliverSpacing => _sliverSpacing;
        public float BalloonsPerSliver => _balloonsPerSliver;
        public float SliverSize => _sliverSize;
        public float OrbitRadius => _orbitRadius;
        public float OrbitPitch => _orbitPitch;
        public float ShellPadding => _shellPadding;
        public int SpecksPerGap => _specksPerGap;
        public float SpeckSize => _speckSize;
        public float SpeckTrailLength => _speckTrailLength;
        public float SpeckTrailMax => _speckTrailMax;
        public float WispSpeed => _wispSpeed;
        public float WispLength => _wispLength;
        public float WispWidth => _wispWidth;
        public float WispOpacity => _wispOpacity;
        public float WispShadow => _wispShadow;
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
