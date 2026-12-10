using System.Threading;
using BalloonParty.Shared.Diagnostics;
using Cysharp.Threading.Tasks;
using UniRx;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     Where there is no leaderboard (the Editor, a run that plays itself, a build whose board has no id): no one
    ///     signs in, and a score goes nowhere and counts as sent, so nothing waits to be sent again.
    /// </summary>
    internal sealed class NoLeaderboardService : ILeaderboardService
    {
        private readonly ReactiveProperty<bool> _signedIn = new(false);

        public IReadOnlyReactiveProperty<bool> SignedIn => _signedIn;

        public UniTask<bool> SignInAsync(CancellationToken ct)
        {
            return UniTask.FromResult(false);
        }

        public UniTask<bool> SubmitAsync(LeaderboardBoard board, long value, CancellationToken ct)
        {
            var entry = LeaderboardEntry.Unpack(value);
            Log.Info("Leaderboard", $"No leaderboard: level {entry.Level} at {entry.Seconds:0.0} s to {board} goes nowhere");
            return UniTask.FromResult(true);
        }
    }
}
