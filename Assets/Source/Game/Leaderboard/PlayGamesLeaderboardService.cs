#if UNITY_ANDROID && !UNITY_EDITOR
using System.Threading;
using BalloonParty.Configuration.Leaderboard;
using BalloonParty.Shared.Diagnostics;
using Cysharp.Threading.Tasks;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using UniRx;
using VContainer.Unity;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     The leaderboard through Google Play Games Services (the Play Games plugin for Unity, v2). At launch it
    ///     activates the plugin and signs the player in without a prompt, as Play Games v2 does for a player with a
    ///     Play Games profile; <see cref="SignInAsync" /> is the sign-in the player asks for. A score is sent only
    ///     while signed in; the plugin raises its callbacks on Unity's main thread. Registered on an Android device
    ///     only, and only when the build's board has an id (<see cref="LeaderboardRegistration" />), so a build
    ///     without the Play Console set up never starts Play Games.
    /// </summary>
    internal sealed class PlayGamesLeaderboardService : ILeaderboardService, IStartable
    {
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

        public UniTask<bool> SubmitAsync(LeaderboardBoard board, long value, CancellationToken ct)
        {
            if (!_signedIn.Value)
            {
                return UniTask.FromResult(false);
            }

            var id = LeaderboardBoards.IdIn(_settings, board);
            if (string.IsNullOrWhiteSpace(id))
            {
                Log.Warn("Leaderboard", $"No id for the {board} board in the leaderboard settings: nothing sent");
                return UniTask.FromResult(false);
            }

            var done = new UniTaskCompletionSource<bool>();
            PlayGamesPlatform.Instance.ReportScore(value, id, sent => done.TrySetResult(sent));
            return done.Task.AttachExternalCancellation(ct);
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
