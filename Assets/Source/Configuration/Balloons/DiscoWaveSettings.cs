using System;
using BalloonParty.Nudge;
using BalloonParty.Shared;
using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    [Serializable]
    public class DiscoWaveSettings : IDiscoWaveSettings
    {
        [Tooltip("Seconds the disc takes to reach the farthest slot from the pop, easing out: fast at first, " +
                 "settling as it reaches the far side. The glissando plays a note each tenth of it, so under about " +
                 "0.6 s its notes crowd the sound service's burst window and detune.")]
        [SerializeField] [Min(0.05f)] private float _seconds = 0.9f;

        [Tooltip("The nudge each balloon gets as the disc's edge reaches it, away from the pop. Applies To must " +
                 "include Wave. Empty falls back to the global nudge.")]
        [SerializeField] private NudgeOverride[] _nudgeOverrides = { new(NudgeType.Wave, 0.2f, 0.18f) };

        [Tooltip("A painted balloon's burst of its old colour, as a share of a pop's size: smaller, as the " +
                 "balloon stays.")]
        [SerializeField] [Range(0f, 2f)] private float _burstScale = 0.6f;

        [Tooltip("How many clock lines after the pop arrive rainbow, so the party outlasts the wave. A line that " +
                 "brings no balloon (a full board) doesn't count; paint-immune balloons keep their look, as under " +
                 "the wave. 0 turns it off.")]
        [SerializeField] [Min(0)] private int _rainbowLines = 3;

        [SerializeField] private RingLightSettings _ringLight = new();

        [Header("Spiral")]
        [Tooltip("Switch off to use the continuous white ring.")]
        [SerializeField] private bool _spiral = true;
        [SerializeField, Range(3, 32)] private int _beadCount = 12;
        [SerializeField, Min(0.01f)] private float _beadRadius = 0.095f;
        [Tooltip("Initial turns per world unit. Negative values reverse the spiral.")]
        [SerializeField, Range(-0.5f, 0.5f)] private float _turnsPerUnit = 0.145f;
        [Tooltip("How quickly the rotation slows with radius. Zero keeps a constant pitch.")]
        [SerializeField, Range(0f, 1f)] private float _periodGrowth = 0.18f;
        [Tooltip("Seconds each light leaves behind it. The trail shortens as the wave slows. Zero disables it.")]
        [SerializeField, Range(0f, 0.5f)] private float _trailSeconds = 0.16f;

        [Header("Drawing")]
        [Tooltip("The disc's material (BalloonParty/Sprite/DiscoWave), which holds its edge and wash. Required: " +
                 "with none the wave paints the board but draws nothing.")]
        [SerializeField] private Material _discMaterial;

        [Tooltip("Sorting layer for the disc.")]
        [SortingLayerName]
        [SerializeField] private string _sortingLayerName = "Balloons";

        [Tooltip("Sorting order on that layer: below the balloons, so the disc sweeps through the gaps between the " +
                 "ones it paints.")]
        [SerializeField] private int _sortingOrder = -1;

        public float Seconds => _seconds;
        public NudgeOverride[] NudgeOverrides => _nudgeOverrides;
        public float BurstScale => _burstScale;
        public int RainbowLines => _rainbowLines;
        public RingLightSettings RingLight => _ringLight;
        public bool Spiral => _spiral;
        public int BeadCount => _beadCount;
        public float BeadRadius => _beadRadius;
        public float TurnsPerUnit => _turnsPerUnit;
        public float PeriodGrowth => _periodGrowth;
        public float TrailSeconds => _trailSeconds;
        public Material DiscMaterial => _discMaterial;
        public string SortingLayerName => _sortingLayerName;
        public int SortingOrder => _sortingOrder;
    }
}
