using BalloonParty.Shared.Diagnostics;
using Shared.Leaderboards;
using VContainer;

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     The app scope's leaderboard, from the shared package: the service the game sends to and the launch screen
    ///     reads, the boards both use (<see cref="LeaderboardTargets" />, the world's and the player's country's), and
    ///     the <see cref="LeaderboardSubmitter" /> that keeps each board's best score until it is sent.
    /// </summary>
    internal static class LeaderboardRegistration
    {
        private const string LogTag = "Leaderboard";

        // The key scores waiting to be sent have always been kept under: a phone's waiting score still goes.
        private const string UnsentKey = "LeaderboardUnsent";

        /// <summary>
        ///     Play Games on an Android device when the build's board has an id and the run isn't one that plays
        ///     itself; <see cref="NoLeaderboardService" /> everywhere else, so an Android build without the Play
        ///     Console set up never starts Play Games.
        /// </summary>
        internal static void RegisterLeaderboard(this IContainerBuilder builder, ILeaderboardSettings settings,
            bool playsItself)
        {
            LeaderboardLog.Info = message => Log.Info(LogTag, message);
            LeaderboardLog.Warn = message => Log.Warn(LogTag, message);
            var targets = LeaderboardTargets.For(settings, ThisBuildsBoard(), DeviceCountry.Code());
            var service = PlayGamesLeaderboards.CreateOr(StandIn(), settings, targets, !playsItself);
            var submitter = new LeaderboardSubmitter(service, new PlayerPrefsUnsentScoreStore(UnsentKey), targets);
            builder.RegisterInstance(targets);
            builder.RegisterInstance(service);
            builder.RegisterInstance(submitter);
            builder.RegisterDisposeCallback(_ => submitter.Dispose());
        }

        // The test board for a build with cheats, so no cheat run reaches the players' boards, its country's
        // included; the live one otherwise.
        private static LeaderboardBoard ThisBuildsBoard()
        {
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            return LeaderboardBoard.Test;
#else
            return LeaderboardBoard.Live;
#endif
        }

        // The Editor and a build with checks or cheats show a made-up page; a players' build has no board to show.
        private static ILeaderboardService StandIn()
        {
#if UNITY_EDITOR || UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            return new NoLeaderboardService(LeaderboardSample.Page);
#else
            return new NoLeaderboardService();
#endif
        }
    }
}
