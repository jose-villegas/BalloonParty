using BalloonParty.Shared.Quality;

namespace BalloonParty.Configuration
{
    /// <summary>The three qualities' costs, how Auto picks one for the device, and when it gives one up.</summary>
    internal interface IGraphicsQualitySettings : IGraphicsQualityDetectionSettings, IGraphicsQualityWatchSettings
    {
        IGraphicsQualityTier TierFor(GraphicsQuality quality);
    }
}
