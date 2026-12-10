using System.Threading;
using BalloonParty.Shared.Diagnostics;
using Cysharp.Threading.Tasks;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     Where there is no leaderboard (the Editor, a run that plays itself): a score goes nowhere and counts as
    ///     sent, so nothing waits to be sent again.
    /// </summary>
    internal sealed class NoLeaderboardService : ILeaderboardService
    {
        public UniTask<bool> SubmitAsync(LeaderboardBoard board, long value, CancellationToken ct)
        {
            var entry = LeaderboardEntry.Unpack(value);
            Log.Info("Leaderboard", $"No leaderboard: level {entry.Level} at {entry.Seconds:0.0} s to {board} goes nowhere");
            return UniTask.FromResult(true);
        }
    }
}
