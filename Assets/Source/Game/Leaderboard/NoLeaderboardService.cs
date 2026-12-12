using System;
using System.Threading;
using BalloonParty.Shared.Diagnostics;
using Cysharp.Threading.Tasks;
using UniRx;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     Where there is no leaderboard (the Editor, a run that plays itself, a build whose board has no id): no one
    ///     signs in, and a score goes nowhere and counts as sent, so nothing waits to be sent again. In the Editor and
    ///     a build with checks it serves a made-up page, the same every time (a country's shorter than the world's),
    ///     so the scoreboard can be seen and tried without a device; a release build has no board to show
    ///     (<see cref="LeaderboardStatus.Unavailable" />).
    /// </summary>
    internal sealed class NoLeaderboardService : ILeaderboardService
    {
        private const long SamplePlayerRank = 23;

        // A country's made-up page has fewer players than the world's, so a switch between them shows.
        private const int CountryPlayers = 4;

        // The made-up page's players, top first.
        private static readonly string[] SampleNames =
        {
            "Mango", "Kiwi", "Rosa", "Tomas", "Aiko", "Lucia", "Ben", "Noor", "Pita", "Ines",
        };

        private readonly ReactiveProperty<bool> _signedIn = new(false);

        public IReadOnlyReactiveProperty<bool> SignedIn => _signedIn;

        public UniTask<bool> SignInAsync(CancellationToken ct)
        {
            return UniTask.FromResult(false);
        }

        public UniTask<bool> SubmitAsync(LeaderboardTarget target, long value, CancellationToken ct)
        {
            var entry = LeaderboardEntry.Unpack(value);
            Log.Info("Leaderboard", $"No leaderboard: level {entry.Level} at {entry.Seconds:0.0} s to {target} goes nowhere");
            return UniTask.FromResult(true);
        }

        public UniTask<LeaderboardPage> LoadAsync(LeaderboardTarget target, LeaderboardSpan span, int count,
            CancellationToken ct)
        {
#if UNITY_EDITOR || UNITY_ENABLE_CHECKS
            return UniTask.FromResult(SamplePage(span, target.IsWorld ? count : Math.Min(count, CountryPlayers)));
#else
            return UniTask.FromResult(LeaderboardPage.Without(LeaderboardStatus.Unavailable));
#endif
        }

        /// <summary>
        ///     The made-up page: fewer players today than this week, fewer this week than of all time, each a little
        ///     time or a level behind the one above, and the player below them all.
        /// </summary>
        internal static LeaderboardPage SamplePage(LeaderboardSpan span, int count)
        {
            var players = Math.Min(Math.Max(count, 0), span switch
            {
                LeaderboardSpan.Today => 3,
                LeaderboardSpan.Week => 7,
                _ => SampleNames.Length,
            });
            var rows = new LeaderboardRow[players];
            var level = 30 - (int)(LeaderboardSpan.AllTime - span) * 6;
            var seconds = 900d;
            for (var i = 0; i < players; i++)
            {
                rows[i] = new LeaderboardRow(i + 1, SampleNames[i], LeaderboardEntry.Reached(level, seconds).Pack(),
                    false);
                if (i % 2 == 0)
                {
                    seconds += 47.3d;
                }
                else
                {
                    level--;
                    seconds -= 120d;
                }
            }

            var player = new LeaderboardRow(SamplePlayerRank, "You", LeaderboardEntry.Reached(6, 754.2d).Pack(), true);
            return new LeaderboardPage(rows, true, player);
        }
    }
}
