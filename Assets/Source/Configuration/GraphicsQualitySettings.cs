using System.Collections.Generic;
using BalloonParty.Shared.Quality;
using UnityEngine;

namespace BalloonParty.Configuration
{
    [CreateAssetMenu(menuName = "Configuration/Graphics Quality Settings", fileName = "GraphicsQualitySettings")]
    internal class GraphicsQualitySettings : ScriptableObject, IGraphicsQualitySettings
    {
        [Header("Qualities")]
        [Tooltip("The game as it is made. Keep every share at 1.")]
        [SerializeField] private GraphicsQualityTierSettings _high = new(1f, 0, 1f, 1f, 1f);

        [SerializeField] private GraphicsQualityTierSettings _medium = new(0.85f, 60, 0.75f, 1f, 0.5f);
        [SerializeField] private GraphicsQualityTierSettings _low = new(0.7f, 60, 0.5f, 2f, 0.25f);

        [Header("Auto")]
        [Tooltip("Checked in order; the first rule the GPU's family and model fall in picks the quality. A model past " +
                 "every range is left to the unknown GPU's quality, so a new generation isn't guessed.")]
        [SerializeField] private List<GpuQualityRule> _gpuRules = new()
        {
            new GpuQualityRule("Adreno", 820, 899, GraphicsQuality.High),
            new GpuQualityRule("Adreno", 800, 819, GraphicsQuality.Medium),
            new GpuQualityRule("Adreno", 730, 799, GraphicsQuality.High),
            new GpuQualityRule("Adreno", 640, 729, GraphicsQuality.Medium),
            new GpuQualityRule("Adreno", 0, 639, GraphicsQuality.Low),
            new GpuQualityRule("Immortalis", 0, 999, GraphicsQuality.High),
            new GpuQualityRule("G1-Ultra", -1, 99, GraphicsQuality.High),
            new GpuQualityRule("G1-Premium", -1, 99, GraphicsQuality.Medium),
            new GpuQualityRule("G1-Pro", -1, 99, GraphicsQuality.Medium),
            new GpuQualityRule("Mali-G", 700, 999, GraphicsQuality.High),
            new GpuQualityRule("Mali-G", 600, 699, GraphicsQuality.Medium),
            new GpuQualityRule("Mali-G", 68, 79, GraphicsQuality.Medium),
            new GpuQualityRule("Mali-G", 0, 599, GraphicsQuality.Low),
            new GpuQualityRule("Mali-T", 0, 9999, GraphicsQuality.Low),
            new GpuQualityRule("Xclipse", 900, 999, GraphicsQuality.High),
            new GpuQualityRule("Xclipse", 0, 899, GraphicsQuality.Medium),
            new GpuQualityRule("PowerVR Rogue", 0, 99999, GraphicsQuality.Low)
        };

        [SerializeField] private GraphicsQuality _unknownGpu = GraphicsQuality.Medium;

        [Tooltip("A phone reports less than it is sold with: a 3 GB phone about 2800, a 4 GB one 3500 to 3800.")]
        [Min(0)]
        [SerializeField] private int _lowBelowMemoryMb = 3000;

        [Min(0)]
        [SerializeField] private int _highFromMemoryMb = 5000;

        [SerializeField] private GraphicsQuality _fallbackApiCap = GraphicsQuality.Medium;

        [Header("Auto, in play")]
        [Tooltip("A frame slower than this rate is slow. Below the 60 the lower qualities cap at, so a phone that " +
                 "holds 60, or the thermal governor's lowest rung, is never slow.")]
        [Min(1)]
        [SerializeField] private int _slowBelowFps = 45;

        [Tooltip("Under a target below the slow rate (a run pinned at 30), a frame is slow only past this many times " +
                 "the target's length.")]
        [Min(1f)]
        [SerializeField] private float _missedTargetFactor = 1.5f;

        [Min(1f)]
        [SerializeField] private float _windowSeconds = 10f;

        [Range(0.05f, 1f)]
        [SerializeField] private float _slowTimeShare = 0.25f;

        [Tooltip("Slow windows in a row that step Auto down, so it takes this many windows of sustained slowness.")]
        [Min(1)]
        [SerializeField] private int _slowWindowsToStep = 3;

        [Tooltip("How much shorter frames must get under the lower quality for the step to be kept, judged over as " +
                 "many windows as it took. A smaller gain means quality isn't what was slow, so it is taken back.")]
        [Range(0f, 0.5f)]
        [SerializeField] private float _minStepGain = 0.1f;

        [Tooltip("A frame longer than this is a load or a return from the background, and is left out.")]
        [Min(0.05f)]
        [SerializeField] private float _hitchSeconds = 0.25f;

        [Tooltip("Left out after play starts or resumes, or the quality changes: shaders warm and buffers resize.")]
        [Min(0f)]
        [SerializeField] private float _settleSeconds = 3f;

        public IReadOnlyList<GpuQualityRule> GpuRules => _gpuRules;
        public GraphicsQuality UnknownGpu => _unknownGpu;
        public int LowBelowMemoryMb => _lowBelowMemoryMb;
        public int HighFromMemoryMb => _highFromMemoryMb;
        public GraphicsQuality FallbackApiCap => _fallbackApiCap;
        public int SlowBelowFps => _slowBelowFps;
        public float MissedTargetFactor => _missedTargetFactor;
        public float WindowSeconds => _windowSeconds;
        public float SlowTimeShare => _slowTimeShare;
        public int SlowWindowsToStep => _slowWindowsToStep;
        public float MinStepGain => _minStepGain;
        public float HitchSeconds => _hitchSeconds;
        public float SettleSeconds => _settleSeconds;

        public IGraphicsQualityTier TierFor(GraphicsQuality quality)
        {
            return quality switch
            {
                GraphicsQuality.Low => _low,
                GraphicsQuality.Medium => _medium,
                _ => _high
            };
        }
    }
}
