using System.Collections.Generic;
using BalloonParty.Shared.Quality;

namespace BalloonParty.Configuration
{
    /// <summary>How <c>GraphicsQualityDetection</c> picks a phone's quality for Auto.</summary>
    internal interface IGraphicsQualityDetectionSettings
    {
        /// <summary>Checked in order; the first rule the GPU's family and model fall in picks the quality.</summary>
        IReadOnlyList<GpuQualityRule> GpuRules { get; }

        /// <summary>The quality a phone gets when no rule knows its GPU.</summary>
        GraphicsQuality UnknownGpu { get; }

        /// <summary>A phone with less memory than this is Low, whatever its GPU.</summary>
        int LowBelowMemoryMb { get; }

        /// <summary>A phone with less memory than this is at most Medium.</summary>
        int HighFromMemoryMb { get; }

        /// <summary>The highest quality a phone that runs the game on OpenGL ES gets.</summary>
        GraphicsQuality FallbackApiCap { get; }
    }
}
