using BalloonParty.Configuration;
using UniRx;

namespace BalloonParty.Shared.Quality
{
    /// <summary>The quality the game draws at: the player's choice, or on Auto the one the device was found to get.</summary>
    internal interface IGraphicsQuality
    {
        IReadOnlyReactiveProperty<GraphicsQuality> Current { get; }

        /// <summary>What <see cref="Current" /> costs: the share of each effect's resolution, refresh and count.</summary>
        IGraphicsQualityTier Tier { get; }
    }
}
