using BalloonParty.Shared;
using Shared.Ads;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     What each way back from a loss costs: once both cost an ad, the one that gives more asks for more, so the
    ///     two stay a choice.
    /// </summary>
    internal static class RetryAds
    {
        /// <summary>A plain retry past the free ones, or Continue on a lost run: a short ad.</summary>
        internal const AdKind Retry = AdKind.Interstitial;

        /// <summary>A retry with a bonus card for that attempt: an ad to watch through.</summary>
        internal const AdKind Bonus = AdKind.Rewarded;

        /// <summary>Whether a run that has used <paramref name="retriesUsed" /> retries pays an ad for the next.</summary>
        internal static bool RetryNeedsAd(this IRunConfig config, int retriesUsed)
        {
            return AdRules.NeedsAd(config.RetriesBeforeAd, retriesUsed);
        }
    }
}
