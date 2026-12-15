using System;
using System.Threading;
using BalloonParty.Game.Run;
using BalloonParty.Shared;
using Cysharp.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;

namespace BalloonParty.Tests.Game
{
    /// <summary>When the launch screen's Continue costs an ad, and what each way the ad can end does to it.</summary>
    [TestFixture]
    public class ContinueGateTests
    {
        private const int FreeRetries = 3;

        private IRunSave _save;
        private IRunConfig _config;
        private IAdService _ads;
        private ContinueGate _gate;

        [SetUp]
        public void SetUp()
        {
            _save = Substitute.For<IRunSave>();
            _config = Substitute.For<IRunConfig>();
            _config.RetriesBeforeAd.Returns(FreeRetries);
            _ads = Substitute.For<IAdService>();
            _gate = new ContinueGate(_save, _config, _ads);
        }

        [TestCase(true, FreeRetries, true)]
        [TestCase(true, FreeRetries + 2, true)]
        [TestCase(true, FreeRetries - 1, false)]
        [TestCase(false, FreeRetries, false)]
        public void NeedsAd_OnlyForALostRunPastItsFreeRetries(bool lost, int retriesUsed, bool expected)
        {
            Save(lost, retriesUsed);

            Assert.That(_gate.NeedsAd, Is.EqualTo(expected));
        }

        [Test]
        public void NeedsAd_WithNoAdGateOrNoSave_IsFalse()
        {
            Assert.That(_gate.NeedsAd, Is.False, "no run saved");

            Save(lost: true, FreeRetries);
            _config.RetriesBeforeAd.Returns(0);
            Assert.That(_gate.NeedsAd, Is.False, "retries never need an ad");
        }

        [Test]
        public void Passing_WithNoAdNeeded_AsksForNone()
        {
            Save(lost: false, FreeRetries);

            Assert.That(Pass(), Is.True);
            _ads.DidNotReceiveWithAnyArgs().ShowRewardedAsync(default, default);
        }

        [TestCase((int)AdResult.Watched, true)]
        [TestCase((int)AdResult.Unavailable, true)]
        [TestCase((int)AdResult.Skipped, false)]
        public void Passing_FollowsHowTheAdEnded(int result, bool expected)
        {
            Save(lost: true, FreeRetries);
            _ads.ShowRewardedAsync(AdPlacement.RetryGate, Arg.Any<CancellationToken>())
                .Returns(UniTask.FromResult((AdResult)result));

            Assert.That(Pass(), Is.EqualTo(expected));
        }

        [Test]
        public void Passing_WhenTheSdkThrows_NeverCostsThePlayerTheRun()
        {
            Save(lost: true, FreeRetries);
            _ads.ShowRewardedAsync(default, default).ReturnsForAnyArgs(_ => throw new InvalidOperationException("sdk"));

            Assert.That(Pass(), Is.True);
        }

        [Test]
        public void Passing_CalledOff_IsFalse()
        {
            Save(lost: true, FreeRetries);
            _ads.ShowRewardedAsync(default, default).ReturnsForAnyArgs(UniTask.FromResult(AdResult.Watched));
            using var cancelled = new CancellationTokenSource();
            cancelled.Cancel();

            Assert.That(_gate.TryPassAsync(cancelled.Token).GetAwaiter().GetResult(), Is.False);
        }

        private bool Pass()
        {
            return _gate.TryPassAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private void Save(bool lost, int retriesUsed)
        {
            var snapshot = new RunSnapshot { Level = 6, OnGameOver = lost, RetriesUsed = retriesUsed };
            _save.TryLoad(out Arg.Any<RunSnapshot>()).Returns(call =>
            {
                call[0] = snapshot;
                return true;
            });
        }
    }
}
