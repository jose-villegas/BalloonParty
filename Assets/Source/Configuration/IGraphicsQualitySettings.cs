using BalloonParty.Shared.Quality;

namespace BalloonParty.Configuration
{
    /// <summary>The three qualities' costs, and how Auto picks one for the device.</summary>
    internal interface IGraphicsQualitySettings : IGraphicsQualityDetectionSettings
    {
        IGraphicsQualityTier TierFor(GraphicsQuality quality);
    }
}
