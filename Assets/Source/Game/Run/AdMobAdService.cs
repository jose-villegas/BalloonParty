using System;
using System.Threading;
using BalloonParty.Shared;
using BalloonParty.Shared.Diagnostics;
using Cysharp.Threading.Tasks;
using GoogleMobileAds.Api;
using UnityEngine;
using VContainer.Unity;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     Rewarded ads through Google Mobile Ads (AdMob). One ad is kept loaded from launch, so a game over rarely
    ///     waits for one; a retry that finds none loaded waits <see cref="IRunConfig.AdLoadTimeout" /> for it, then
    ///     goes on as <see cref="AdResult.Unavailable" />. Registered on Android devices only: the Editor and
    ///     self-playing runs keep <see cref="NoAdService" />.
    /// </summary>
    internal sealed class AdMobAdService : IAdService, IStartable, IDisposable
    {
        // Google's published test unit: it serves test ads to any app, and clicking one can't get an account banned.
        internal const string TestRewardedUnit = "ca-app-pub-3940256099942544/5224354917";

        private readonly IRunConfig _config;
        private bool _ready;
        private bool _loading;
        private RewardedAd _ad;

        public AdMobAdService(IRunConfig config)
        {
            _config = config;
        }

        public void Start()
        {
            // Callbacks otherwise arrive on Android's threads, where nothing of Unity may be touched.
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(_ =>
            {
                _ready = true;
                Load();
            });
        }

        public void Dispose()
        {
            _ad?.Destroy();
            _ad = null;
        }

        public async UniTask<AdResult> ShowRewardedAsync(AdPlacement placement, CancellationToken ct)
        {
            if (!await WaitForAdAsync(ct))
            {
                Log.Warn("Ads", $"{placement}: no rewarded ad loaded within {_config.AdLoadTimeout} s");
                Load();
                return AdResult.Unavailable;
            }

            var ad = _ad;
            _ad = null;
            var result = await ShowAsync(ad);
            ad.Destroy();
            Log.Info("Ads", $"{placement}: {result}");
            Load();
            return result;
        }

        // The ad is up full screen once shown, so the token no longer stops it: a reward earned is reported, and
        // what a cancelled screen does with it is the caller's call.
        private static UniTask<AdResult> ShowAsync(RewardedAd ad)
        {
            var done = new UniTaskCompletionSource<AdResult>();
            var rewarded = false;
            ad.OnAdFullScreenContentClosed += () => done.TrySetResult(rewarded ? AdResult.Watched : AdResult.Skipped);
            ad.OnAdFullScreenContentFailed += error =>
            {
                Log.Warn("Ads", $"rewarded ad failed to show: {error.GetMessage()}");
                done.TrySetResult(rewarded ? AdResult.Watched : AdResult.Unavailable);
            };
            ad.Show(_ => rewarded = true);
            return done.Task;
        }

        private async UniTask<bool> WaitForAdAsync(CancellationToken ct)
        {
            Load();
            var deadline = Time.realtimeSinceStartup + _config.AdLoadTimeout;
            while (!CanShow() && Time.realtimeSinceStartup < deadline)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            return CanShow();
        }

        private bool CanShow()
        {
            return _ad != null && _ad.CanShowAd();
        }

        private void Load()
        {
            if (!_ready || _loading || CanShow())
            {
                return;
            }

            _loading = true;
            RewardedAd.Load(UnitId(), new AdRequest(), OnLoaded);
        }

        private void OnLoaded(RewardedAd ad, LoadAdError error)
        {
            _loading = false;
            if (error != null || ad == null)
            {
                Log.Warn("Ads", $"rewarded ad failed to load: {error}");
                return;
            }

            _ad?.Destroy();
            _ad = ad;
        }

        private string UnitId()
        {
#if UNITY_ENABLE_CHECKS
            // A checked build is a developer's: live ads there are clicks on our own ads.
            return TestRewardedUnit;
#else
            var unit = _config.RewardedAdUnitAndroid;
            return string.IsNullOrWhiteSpace(unit) ? TestRewardedUnit : unit;
#endif
        }
    }
}
