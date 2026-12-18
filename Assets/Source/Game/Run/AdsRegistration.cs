using BalloonParty.Shared;
using BalloonParty.Shared.Diagnostics;
using Shared.Ads;
using VContainer;
using VContainer.Unity;

namespace BalloonParty.Game.Run
{
    /// <summary>Registers the shared package's ad service with the game's units and log.</summary>
    internal static class AdsRegistration
    {
        private const string LogTag = "Ads";

        /// <summary>
        ///     Real ads on an Android device, the first loading from launch. The Editor shows none, and a run that plays
        ///     itself (<paramref name="playsItself" />) has no one to close one, so both count every ad as watched.
        /// </summary>
        internal static void RegisterAds(this IContainerBuilder builder, IRunConfig config, bool playsItself)
        {
            AdLog.Info = message => Log.Info(LogTag, message);
            AdLog.Warn = message => Log.Warn(LogTag, message);
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!playsItself)
            {
                // Made by the container, which disposes it with the app's scope.
                builder.Register<IAdService>(_ => new AdMobAdService(Units(config), config.AdLoadTimeout),
                    Lifetime.Singleton);
                builder.RegisterBuildCallback(resolver => ((AdMobAdService)resolver.Resolve<IAdService>()).Start());
                return;
            }
#endif
            // Made here, not by the container: IL2CPP strips a constructor only reflection calls, and the scope
            // then fails to build on a device.
            builder.Register<IAdService>(_ => new NoAdService(), Lifetime.Singleton);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AdMobUnits Units(IRunConfig config)
        {
#if UNITY_ENABLE_CHECKS
            // A checked build is a developer's: live ads there are clicks on our own ads.
            return AdMobUnits.TestAds;
#else
            return new AdMobUnits(config.RetryAdUnitAndroid, config.RewardedAdUnitAndroid);
#endif
        }
#endif
    }
}
