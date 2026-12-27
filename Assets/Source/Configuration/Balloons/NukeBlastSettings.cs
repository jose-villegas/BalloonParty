using System;
using BalloonParty.Nudge;
using BalloonParty.Shared;
using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    [Serializable]
    public class NukeBlastSettings : INukeBlastSettings
    {
        [Tooltip("Seconds the blast takes to reach the farthest slot from the nuke, easing out: fast at first, " +
                 "slowing at the far side. Lines that land meanwhile are cleared by the last sweep.")]
        [SerializeField] [Min(0.05f)] private float _seconds = 1f;

        [Tooltip("The outward nudge each balloon and grid actor gets just before the edge reaches it, away from " +
                 "the nuke. Applies To must include Wave. Empty falls back to the global nudge.")]
        [SerializeField] private NudgeOverride[] _nudgeOverrides = { new(NudgeType.Wave, 0.35f, 0.3f) };

        [Tooltip("World units ahead of the edge at which a balloon is nudged outward, so the board flinches before " +
                 "the edge arrives.")]
        [SerializeField] [Min(0f)] private float _nudgeLead = 1.2f;

        [Tooltip("The disc's material (BalloonParty/Sprite/NukeBlast), which draws the white flood, the core and " +
                 "the shock ring. Required: with none the blast clears the board but draws nothing.")]
        [SerializeField] private Material _blastMaterial;

        [Tooltip("Sorting layer for the disc and the cloud.")]
        [SortingLayerName]
        [SerializeField] private string _sortingLayerName = "Balloons";

        [Tooltip("The disc's sorting order on that layer: below the balloons, so the blast sweeps through the gaps.")]
        [SerializeField] private int _sortingOrder = -1;

        [Tooltip("The scene light the blast carries, centred on the nuke with its radius following the disc: its " +
                 "peak strength as the disc starts. The field caps what it adds, so past that ceiling it only " +
                 "holds the board white for longer.")]
        [SerializeField] [Min(0f)] private float _lightIntensity = 6f;

        [Tooltip("World units the light reaches past the disc's edge.")]
        [SerializeField] [Min(0f)] private float _lightReach = 2f;

        [Tooltip("Seconds the light takes to fade once the disc covers the board.")]
        [SerializeField] [Min(0f)] private float _lightLinger = 0.6f;

        [Tooltip("The share of the light's intensity left when the disc reaches the board's far edge: blinding while " +
                 "it spreads, easing toward this as it slows.")]
        [SerializeField] [Range(0f, 1f)] private float _lightAtEdge = 0.5f;

        [Tooltip("World radius of the disturbance field's push at the blast.")]
        [SerializeField] [Min(0f)] private float _pushRadius = 12f;

        [Tooltip("The push's strength: the strongest on the field (the bomb's profile is 5).")]
        [SerializeField] [Min(0f)] private float _pushStrength = 9f;

        [Tooltip("Seconds the push ramps over, its radius growing with it.")]
        [SerializeField] [Min(0f)] private float _pushSeconds = 0.8f;

        [Tooltip("World radius the blast throws aside what it lands in, reported with the push's impact: on water, " +
                 "its crater's edge is WaterRipple's Crater Radius (0.85) times this. Past the board's half width, " +
                 "so the water it throws piles against the sides.")]
        [SerializeField] [Min(0f)] private float _impactRadius = 3.5f;

        [Tooltip("How hard it throws, a bomb being 1: on water, the depth of the crater (WaterRipple's Crater " +
                 "Depth is per unit of this). 0 reports no blast.")]
        [SerializeField] [Min(0f)] private float _impactStrength = 1.5f;

        [Tooltip("Seconds it goes on throwing it aside, hardest at the start: on water the crater opens at once and " +
                 "is held open against the water flooding back for the rest. It closes about a second after.")]
        [SerializeField] [Min(0f)] private float _impactSeconds = 1f;

        [Tooltip("The mushroom cloud's material (BalloonParty/Sprite/NukeCloud). Required: with none no cloud rises.")]
        [SerializeField] private Material _cloudMaterial;

        [Tooltip("Seconds the cloud takes to rise, cool and erode away.")]
        [SerializeField] [Min(0.1f)] private float _cloudSeconds = 5f;

        [Tooltip("Sparks drawn into the fuse and thrown out over the mushroom cloud. Some drift down as ash.")]
        [SerializeField, Range(0, 512)] private int _embers = 160;

        [Tooltip("Half the side of the cloud's square quad around the blast, in world units. It should hold the " +
                 "material's dust ring and the cap's shadow.")]
        [SerializeField] [Min(0.5f)] private float _cloudReach = 5.5f;

        [Tooltip("The cloud's sorting order on the sorting layer: above the balloons.")]
        [SerializeField] private int _cloudSortingOrder = 40;

        [Tooltip("Physics layer the cloud draws on. Effects is the layer the main camera's effects map clears under the glass over a ball.")]
        [SerializeField] private string _cloudLayerName = "Effects";

        public float Seconds => _seconds;
        public NudgeOverride[] NudgeOverrides => _nudgeOverrides;
        public float NudgeLead => _nudgeLead;
        public Material BlastMaterial => _blastMaterial;
        public string SortingLayerName => _sortingLayerName;
        public int SortingOrder => _sortingOrder;
        public float LightIntensity => _lightIntensity;
        public float LightReach => _lightReach;
        public float LightLinger => _lightLinger;
        public float LightAtEdge => _lightAtEdge;
        public float PushRadius => _pushRadius;
        public float PushStrength => _pushStrength;
        public float PushSeconds => _pushSeconds;
        public float ImpactRadius => _impactRadius;
        public float ImpactStrength => _impactStrength;
        public float ImpactSeconds => _impactSeconds;
        public Material CloudMaterial => _cloudMaterial;
        public float CloudSeconds => _cloudSeconds;
        public int Embers => _embers;
        public float CloudReach => _cloudReach;
        public int CloudSortingOrder => _cloudSortingOrder;
        public string CloudLayerName => _cloudLayerName;
    }
}
