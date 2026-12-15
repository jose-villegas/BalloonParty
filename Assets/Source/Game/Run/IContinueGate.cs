using System.Threading;
using Cysharp.Threading.Tasks;

namespace BalloonParty.Game.Run
{
    /// <summary>What the launch screen's Continue costs, settled before the launch screen goes.</summary>
    internal interface IContinueGate
    {
        /// <summary>The saved run was lost, and the retry that goes on with it needs a rewarded ad.</summary>
        bool NeedsAd { get; }

        /// <summary>
        ///     Shows the ad when Continue needs one. False when the player skipped it or <paramref name="ct" /> is
        ///     cancelled: the run isn't continued. An ad that can't be shown never costs the player the run.
        /// </summary>
        UniTask<bool> TryPassAsync(CancellationToken ct);
    }
}
