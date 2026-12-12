#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Threading;
using BalloonParty.Configuration.Leaderboard;
using BalloonParty.Shared.Diagnostics;
using Cysharp.Threading.Tasks;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using UniRx;
using UnityEngine.SocialPlatforms;
using VContainer.Unity;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     The leaderboard through Google Play Games Services (the Play Games plugin for Unity, v2). At launch it
    ///     activates the plugin and signs the player in without a prompt, as Play Games v2 does for a player with a
    ///     Play Games profile; <see cref="SignInAsync" /> is the sign-in the player asks for. A score is sent and the
    ///     board read only while signed in: a page is the board's public top scores, the player's own score from the
    ///     same answer, and the players' names, read in a second call. The plugin raises its callbacks on Unity's main
    ///     thread; a page it hasn't answered within <see cref="LoadTimeoutSeconds" /> counts as no connection.
    ///     Registered on an Android device only, and only when the build's board has an id (<see cref="LeaderboardRegistration" />), so a build
    ///     without the Play Console set up never starts Play Games.
    /// </summary>
    internal sealed class PlayGamesLeaderboardService : ILeaderboardService, IStartable
    {
        private const float LoadTimeoutSeconds = 10f;

        private readonly ILeaderboardSettings _settings;
        private readonly ReactiveProperty<bool> _signedIn = new(false);

        public IReadOnlyReactiveProperty<bool> SignedIn => _signedIn;

        public PlayGamesLeaderboardService(ILeaderboardSettings settings)
        {
            _settings = settings;
        }

        public void Start()
        {
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.Authenticate(OnSignIn);
        }

        public UniTask<bool> SignInAsync(CancellationToken ct)
        {
            if (_signedIn.Value)
            {
                return UniTask.FromResult(true);
            }

            var done = new UniTaskCompletionSource<bool>();
            PlayGamesPlatform.Instance.ManuallyAuthenticate(status =>
            {
                OnSignIn(status);
                done.TrySetResult(status == SignInStatus.Success);
            });
            return done.Task.AttachExternalCancellation(ct);
        }

        public UniTask<bool> SubmitAsync(LeaderboardTarget target, long value, CancellationToken ct)
        {
            if (!_signedIn.Value)
            {
                return UniTask.FromResult(false);
            }

            var id = LeaderboardBoards.IdIn(_settings, target);
            if (string.IsNullOrWhiteSpace(id))
            {
                Log.Warn("Leaderboard", $"No id for the {target} board in the leaderboard settings: nothing sent");
                return UniTask.FromResult(false);
            }

            var done = new UniTaskCompletionSource<bool>();
            PlayGamesPlatform.Instance.ReportScore(value, id, sent => done.TrySetResult(sent));
            return done.Task.AttachExternalCancellation(ct);
        }

        public async UniTask<LeaderboardPage> LoadAsync(LeaderboardTarget target, LeaderboardSpan span, int count,
            CancellationToken ct)
        {
            if (!_signedIn.Value)
            {
                return LeaderboardPage.Without(LeaderboardStatus.SignedOut);
            }

            var id = LeaderboardBoards.IdIn(_settings, target);
            if (string.IsNullOrWhiteSpace(id))
            {
                return LeaderboardPage.Without(LeaderboardStatus.Unavailable);
            }

            // The plugin may never call back, so a page that takes too long is given up on.
            using var waiting = CancellationTokenSource.CreateLinkedTokenSource(ct);
            waiting.CancelAfter(TimeSpan.FromSeconds(LoadTimeoutSeconds));
            LeaderboardScoreData scores;
            IScore[] top;
            Dictionary<string, string> names;
            try
            {
                var loaded = new UniTaskCompletionSource<LeaderboardScoreData>();
                PlayGamesPlatform.Instance.LoadScores(id, LeaderboardStart.TopScores, count,
                    LeaderboardCollection.Public, TimeSpanOf(span), data => loaded.TrySetResult(data));
                scores = await loaded.Task.AttachExternalCancellation(waiting.Token);
                if (scores == null || !scores.Valid)
                {
                    Log.Warn("Leaderboard", $"Play Games couldn't load the {target} board: {scores?.Status}");
                    return LeaderboardPage.Without(LeaderboardStatus.Failed);
                }

                top = scores.Scores ?? Array.Empty<IScore>();
                names = await NamesAsync(top, waiting.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                Log.Warn("Leaderboard", $"Play Games didn't answer for the {target} board in {LoadTimeoutSeconds} s");
                return LeaderboardPage.Without(LeaderboardStatus.Failed);
            }

            var self = PlayGamesPlatform.Instance.localUser.id;
            var rows = new List<LeaderboardRow>(top.Length);
            foreach (var score in top)
            {
                var mine = score.userID == self;
                names.TryGetValue(score.userID ?? string.Empty, out var name);
                rows.Add(new LeaderboardRow(score.rank, mine ? PlayGamesPlatform.Instance.GetUserDisplayName() : name,
                    score.value, mine));
            }

            var own = scores.PlayerScore;
            if (own == null || own.rank <= 0)
            {
                return new LeaderboardPage(rows, false, default);
            }

            var player = new LeaderboardRow(own.rank, PlayGamesPlatform.Instance.GetUserDisplayName(), own.value, true);
            return new LeaderboardPage(rows, true, player);
        }

        private static LeaderboardTimeSpan TimeSpanOf(LeaderboardSpan span)
        {
            return span switch
            {
                LeaderboardSpan.Today => LeaderboardTimeSpan.Daily,
                LeaderboardSpan.Week => LeaderboardTimeSpan.Weekly,
                _ => LeaderboardTimeSpan.AllTime,
            };
        }

        // A score carries its player's id, not their name. The plugin answers only once it has heard back about every
        // id, so with none it would never answer: an empty page asks for nothing.
        private static async UniTask<Dictionary<string, string>> NamesAsync(IReadOnlyList<IScore> scores,
            CancellationToken ct)
        {
            var names = new Dictionary<string, string>();
            var ids = new List<string>(scores.Count);
            foreach (var score in scores)
            {
                if (!string.IsNullOrEmpty(score.userID) && !ids.Contains(score.userID))
                {
                    ids.Add(score.userID);
                }
            }

            if (ids.Count == 0)
            {
                return names;
            }

            var loaded = new UniTaskCompletionSource<IUserProfile[]>();
            PlayGamesPlatform.Instance.LoadUsers(ids.ToArray(), users => loaded.TrySetResult(users));
            var profiles = await loaded.Task.AttachExternalCancellation(ct);
            foreach (var profile in profiles ?? System.Array.Empty<IUserProfile>())
            {
                if (profile != null && !string.IsNullOrEmpty(profile.id))
                {
                    names[profile.id] = profile.userName;
                }
            }

            return names;
        }

        // The launch sign-in and one the player asks for can overlap; a failure answering late mustn't undo a success.
        private void OnSignIn(SignInStatus status)
        {
            if (status == SignInStatus.Success)
            {
                _signedIn.Value = true;
            }

            Log.Info("Leaderboard", $"Play Games sign-in: {status}");
        }
    }
}
#endif
