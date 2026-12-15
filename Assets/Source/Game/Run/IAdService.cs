using System.Threading;
using Cysharp.Threading.Tasks;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     Where in the game an ad is asked for, which decides its kind: what the player gets for it is what it asks of
    ///     them.
    /// </summary>
    internal enum AdPlacement
    {
        /// <summary>
        ///     A retry past the run's free ones (<see cref="Shared.IRunConfig.RetriesBeforeAd" />), from the
        ///     game-over screen or by continuing a lost run from the launch screen. A short ad, which counts as
        ///     watched however soon the player closes it.
        /// </summary>
        RetryGate,

        /// <summary>
        ///     A retry with a bonus card for that attempt, chosen from the game-over screen. A rewarded ad: longer, and
        ///     closed early it earns nothing.
        /// </summary>
        BonusRetry
    }

    /// <summary>How an ad ended.</summary>
    internal enum AdResult
    {
        /// <summary>The player watched what its placement asks: what it buys is earned.</summary>
        Watched,

        /// <summary>The player closed a rewarded ad early, or the ad was called off before it showed.</summary>
        Skipped,

        /// <summary>No ad could be shown (no fill, not loaded, SDK error). Not the player's doing.</summary>
        Unavailable
    }

    /// <summary>
    ///     The seam an ad SDK plugs into. The game shows ads only on failure, so the only call is an
    ///     ad the player chose to watch. It reports what happened; what that costs the player is
    ///     the caller's call (<see cref="IFailureOffers" />, <see cref="IContinueGate" />).
    ///     <see cref="AdMobAdService" /> shows real ads on Android devices;
    ///     <see cref="NoAdService" /> stands in for it in the Editor and in runs that play themselves.
    /// </summary>
    internal interface IAdService
    {
        UniTask<AdResult> ShowAsync(AdPlacement placement, CancellationToken ct);
    }
}
