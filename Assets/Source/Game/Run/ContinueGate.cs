using System.Threading;
using BalloonParty.Shared;
using Cysharp.Threading.Tasks;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     Continuing a run saved on the game-over screen spends a retry (<see cref="RunSnapshot.SpendRetry" />), so
    ///     past the run's free ones it costs the ad the game-over screen's Retry would. A run left mid-level
    ///     continues for nothing.
    /// </summary>
    internal sealed class ContinueGate : IContinueGate
    {
        private readonly IRunSave _save;
        private readonly IRunConfig _config;
        private readonly IAdService _ads;

        public bool NeedsAd =>
            _save.TryLoad(out var snapshot) && snapshot.OnGameOver && _config.RetryNeedsAd(snapshot.RetriesUsed);

        public ContinueGate(IRunSave save, IRunConfig config, IAdService ads)
        {
            _save = save;
            _config = config;
            _ads = ads;
        }

        public async UniTask<bool> TryPassAsync(CancellationToken ct)
        {
            if (!NeedsAd)
            {
                return true;
            }

            var result = await _ads.TryShowRewardedAsync(AdPlacement.RetryGate, ct);
            return result != AdResult.Skipped && !ct.IsCancellationRequested;
        }
    }
}
