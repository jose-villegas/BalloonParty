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
    ///     Ads through Google Mobile Ads (AdMob), a kind for each placement: a plain retry plays an interstitial,
    ///     which can be closed after a few seconds, and a bonus retry a rewarded ad, which is longer and earns its
    ///     reward only when watched through. One of each is kept loaded from launch, so a game over rarely waits for
    ///     one; a retry that finds none loaded waits <see cref="IRunConfig.AdLoadTimeout" /> for it, then goes on as
    ///     <see cref="AdResult.Unavailable" />. Registered on Android devices only: the Editor and self-playing runs
    ///     keep <see cref="NoAdService" />.
    /// </summary>
    internal sealed class AdMobAdService : IAdService, IStartable, IDisposable
    {
        // Google's published test units: they serve test ads to any app, and clicking one can't get an account banned.
        internal const string TestRewardedUnit = "ca-app-pub-3940256099942544/5224354917";
        internal const string TestInterstitialUnit = "ca-app-pub-3940256099942544/1033173712";

        private readonly IRunConfig _config;
        private readonly AdSlot<InterstitialAd> _interstitial;
        private readonly AdSlot<RewardedAd> _rewarded;

        public AdMobAdService(IRunConfig config)
        {
            _config = config;
            _interstitial = new AdSlot<InterstitialAd>("interstitial",
                loaded => InterstitialAd.Load(UnitId(_config.RetryAdUnitAndroid, TestInterstitialUnit), new AdRequest(), loaded),
                ad => ad.CanShowAd(), ad => ad.Destroy());
            _rewarded = new AdSlot<RewardedAd>("rewarded",
                loaded => RewardedAd.Load(UnitId(_config.RewardedAdUnitAndroid, TestRewardedUnit), new AdRequest(), loaded),
                ad => ad.CanShowAd(), ad => ad.Destroy());
        }

        public void Start()
        {
            // Callbacks otherwise arrive on Android's threads, where nothing of Unity may be touched.
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(_ =>
            {
                _interstitial.Open();
                _rewarded.Open();
            });
        }

        public void Dispose()
        {
            _interstitial.Dispose();
            _rewarded.Dispose();
        }

        public async UniTask<AdResult> ShowAsync(AdPlacement placement, CancellationToken ct)
        {
            var result = placement == AdPlacement.BonusRetry
                ? await _rewarded.ShowAsync(PlayRewarded, _config.AdLoadTimeout, ct)
                : await _interstitial.ShowAsync(PlayInterstitial, _config.AdLoadTimeout, ct);
            Log.Info("Ads", $"{placement}: {result}");
            return result;
        }

        // Both are up full screen once shown, so the token no longer stops them: a reward earned is reported, and
        // what a cancelled screen does with it is the caller's call.
        private static UniTask<AdResult> PlayRewarded(RewardedAd ad)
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

        // The SDK decides when an interstitial may be closed, so closing it is having watched it.
        private static UniTask<AdResult> PlayInterstitial(InterstitialAd ad)
        {
            var done = new UniTaskCompletionSource<AdResult>();
            ad.OnAdFullScreenContentClosed += () => done.TrySetResult(AdResult.Watched);
            ad.OnAdFullScreenContentFailed += error =>
            {
                Log.Warn("Ads", $"interstitial failed to show: {error.GetMessage()}");
                done.TrySetResult(AdResult.Unavailable);
            };
            ad.Show();
            return done.Task;
        }

        private static string UnitId(string unit, string testUnit)
        {
#if UNITY_ENABLE_CHECKS
            // A checked build is a developer's: live ads there are clicks on our own ads.
            return testUnit;
#else
            return string.IsNullOrWhiteSpace(unit) ? testUnit : unit;
#endif
        }

        /// <summary>One kind of ad: the one kept loaded, and the next loading after each is shown.</summary>
        private sealed class AdSlot<TAd> : IDisposable where TAd : class
        {
            private readonly string _kind;
            private readonly Action<Action<TAd, LoadAdError>> _load;
            private readonly Func<TAd, bool> _canShow;
            private readonly Action<TAd> _destroy;

            private bool _open;
            private bool _loading;
            private TAd _ad;

            private bool CanShow => _ad != null && _canShow(_ad);

            internal AdSlot(
                string kind, Action<Action<TAd, LoadAdError>> load, Func<TAd, bool> canShow, Action<TAd> destroy)
            {
                _kind = kind;
                _load = load;
                _canShow = canShow;
                _destroy = destroy;
            }

            public void Dispose()
            {
                _open = false;
                Drop();
            }

            /// <summary>Starts loading, once the SDK is ready for it.</summary>
            internal void Open()
            {
                _open = true;
                Load();
            }

            internal async UniTask<AdResult> ShowAsync(
                Func<TAd, UniTask<AdResult>> play, float timeout, CancellationToken ct)
            {
                Load();
                var deadline = Time.realtimeSinceStartup + timeout;
                while (!CanShow && Time.realtimeSinceStartup < deadline)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }

                if (!CanShow)
                {
                    Log.Warn("Ads", $"no {_kind} ad loaded within {timeout} s");
                    Load();
                    return AdResult.Unavailable;
                }

                var ad = _ad;
                _ad = null;
                var result = await play(ad);
                _destroy(ad);
                Load();
                return result;
            }

            private void Load()
            {
                if (!_open || _loading || CanShow)
                {
                    return;
                }

                _loading = true;
                _load(OnLoaded);
            }

            private void OnLoaded(TAd ad, LoadAdError error)
            {
                _loading = false;
                if (error != null || ad == null)
                {
                    Log.Warn("Ads", $"{_kind} ad failed to load: {error}");
                    return;
                }

                Drop();
                if (_open)
                {
                    _ad = ad;
                }
                else
                {
                    _destroy(ad);
                }
            }

            private void Drop()
            {
                if (_ad != null)
                {
                    _destroy(_ad);
                    _ad = null;
                }
            }
        }
    }
}
