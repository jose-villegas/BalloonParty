using System;
using System.Threading;
using BalloonParty.Shared;
using BalloonParty.Shared.Diagnostics;
using Cysharp.Threading.Tasks;

namespace BalloonParty.Game.Run
{
    internal static class AdExtensions
    {
        /// <summary>
        ///     Whether a run that has used <paramref name="retriesUsed" /> retries pays an ad for the next: the first
        ///     <see cref="IRunConfig.RetriesBeforeAd" /> are free, and 0 of them means none ever needs one.
        /// </summary>
        internal static bool RetryNeedsAd(this IRunConfig config, int retriesUsed)
        {
            return config.RetriesBeforeAd > 0 && retriesUsed >= config.RetriesBeforeAd;
        }

        /// <summary>Shows the ad. A cancelled one reads as skipped, and a broken SDK as no ad.</summary>
        internal static async UniTask<AdResult> TryShowRewardedAsync(
            this IAdService ads, AdPlacement placement, CancellationToken ct)
        {
            try
            {
                return await ads.ShowRewardedAsync(placement, ct);
            }
            catch (OperationCanceledException)
            {
                return AdResult.Skipped;
            }
            catch (Exception e)
            {
                Log.Warn("Ads", $"{placement} ad failed: {e.Message}");
                return AdResult.Unavailable;
            }
        }
    }
}
