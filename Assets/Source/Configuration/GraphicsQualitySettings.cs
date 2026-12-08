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

        public IReadOnlyList<GpuQualityRule> GpuRules => _gpuRules;
        public GraphicsQuality UnknownGpu => _unknownGpu;
        public int LowBelowMemoryMb => _lowBelowMemoryMb;
        public int HighFromMemoryMb => _highFromMemoryMb;
        public GraphicsQuality FallbackApiCap => _fallbackApiCap;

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
