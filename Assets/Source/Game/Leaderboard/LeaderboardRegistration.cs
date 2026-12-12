using BalloonParty.Configuration.Leaderboard;
using VContainer;
#if UNITY_ANDROID && !UNITY_EDITOR
using VContainer.Unity;
#endif

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     The app scope's leaderboard: the service the game sends to and the launch screen reads, and the boards
    ///     both use (<see cref="LeaderboardTargets" />, the world's and the player's country's).
    /// </summary>
    internal static class LeaderboardRegistration
    {
        /// <summary>
        ///     Play Games on an Android device when the build's board has an id and the run isn't one that plays
        ///     itself; <see cref="NoLeaderboardService" /> everywhere else, so an Android build without the Play
        ///     Console set up never starts Play Games.
        /// </summary>
        internal static void RegisterLeaderboard(this IContainerBuilder builder, ILeaderboardSettings settings,
            bool playsItself)
        {
            builder.Register<IUnsentScoreStore, PlayerPrefsUnsentScoreStore>(Lifetime.Singleton);
            var targets = LeaderboardTargets.For(settings, LeaderboardBoards.ForThisBuild(), DeviceCountry.Code());
            builder.RegisterInstance(targets);
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!playsItself && !string.IsNullOrWhiteSpace(LeaderboardBoards.IdIn(settings, targets.World)))
            {
                builder.RegisterInstance(settings);
                builder.RegisterEntryPoint<PlayGamesLeaderboardService>().As<ILeaderboardService>();
                return;
            }
#endif
            builder.Register<ILeaderboardService, NoLeaderboardService>(Lifetime.Singleton);
        }
    }
}
