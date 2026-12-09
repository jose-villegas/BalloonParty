using System;
using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Reward;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration.Level;
using BalloonParty.Game.Level;
using BalloonParty.Game.Run;
using BalloonParty.Item.Snipe;
using BalloonParty.Shared;
using BalloonParty.Shared.Messages;
using BalloonParty.Slots.Capabilities;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using UniRx;
using UnityEngine;

namespace BalloonParty.Tests.Item
{
    /// <summary>
    ///     The run's first bonus level's hard pity: a sure Snipe once the level is near its end, a golden balloon or
    ///     disco ball stands and none has been popped on it, once a level, and a retry can give it again.
    /// </summary>
    [TestFixture]
    public class BonusSnipeGiftTests
    {
        private const int FirstBonus = 7;
        private const int Required = 100;
        private const float At = 0.8f;

        private static readonly string[] Colors = { "Red", "Blue" };

        private ISnipeGuarantee _guarantee;
        private IAssistSettings _settings;
        private ILevelProgress _progress;
        private IActiveLevelParameters _level;
        private ILevelParameters _parameters;
        private IPlatedRewardsOnBoard _plated;
        private ReactiveProperty<LevelUpPhase> _phase;
        private IMessageHandler<ActorHitMessage> _hits;
        private BonusSnipeGift _gift;

        [SetUp]
        public void SetUp()
        {
            _guarantee = Substitute.For<ISnipeGuarantee>();
            _settings = Substitute.For<IAssistSettings>();
            _settings.FirstBonusSnipeAtCompletion.Returns(At);
            _phase = new ReactiveProperty<LevelUpPhase>(LevelUpPhase.Playing);
            _progress = Substitute.For<ILevelProgress>();
            _progress.Phase.Returns(_phase);
            _progress.GetRequiredPoints().Returns(Required);
            _parameters = Substitute.For<ILevelParameters>();
            _parameters.IsExtraColorLevel.Returns(true);
            _parameters.AllowedColors.Returns(Colors);
            _level = Substitute.For<IActiveLevelParameters>();
            _level.Current.Returns(_parameters);
            _level.Level.Returns(FirstBonus);
            _plated = Substitute.For<IPlatedRewardsOnBoard>();
            _plated.AnyOnBoard.Returns(true);
            var pacing = Substitute.For<ILevelPacingConfiguration>();
            pacing.IsExtraColorLevel(Arg.Any<int>(), Arg.Any<int>())
                .Returns(c => (int)c[0] == FirstBonus || (int)c[0] == FirstBonus + 5);
            var runSeed = Substitute.For<IRunSeed>();
            var subscriber = Substitute.For<ISubscriber<ActorHitMessage>>();
            subscriber
                .Subscribe(Arg.Do<IMessageHandler<ActorHitMessage>>(h => _hits = h),
                    Arg.Any<MessageHandlerFilter<ActorHitMessage>[]>())
                .Returns(Substitute.For<IDisposable>());
            _gift = new BonusSnipeGift(subscriber, _guarantee, _settings, _progress, _level, _plated, pacing, runSeed);
            _gift.Start();
        }

        [TearDown]
        public void TearDown()
        {
            _gift.Dispose();
        }

        [Test]
        public void NearTheEnd_WithOneStanding_GuaranteesTheNextSnipe()
        {
            Complete(At - 0.1f);
            _gift.Tick();
            _guarantee.DidNotReceive().GuaranteeNext();

            Complete(At);
            _gift.Tick();
            _guarantee.Received(1).GuaranteeNext();
        }

        [Test]
        public void NoneStanding_WaitsForOne()
        {
            _plated.AnyOnBoard.Returns(false);
            Complete(0.9f);
            _gift.Tick();
            _guarantee.DidNotReceive().GuaranteeNext();

            _plated.AnyOnBoard.Returns(true);
            _gift.Tick();
            _guarantee.Received(1).GuaranteeNext();
        }

        [Test]
        public void APoppedGoldenOrDisco_OnTheLevel_GivesNone([Values(BalloonType.Golden, BalloonType.Disco)] BalloonType type)
        {
            Pop(type);
            Complete(0.9f);
            _gift.Tick();

            _guarantee.DidNotReceive().GuaranteeNext();
        }

        [Test]
        public void APoppedHeart_StillGivesIt()
        {
            Pop(BalloonType.Heart);
            Complete(0.9f);
            _gift.Tick();

            _guarantee.Received(1).GuaranteeNext();
        }

        [Test]
        public void APopOnAnEarlierLevel_DoesNotCount()
        {
            _level.Level.Returns(FirstBonus - 3);
            Pop(BalloonType.Golden);
            _level.Level.Returns(FirstBonus);
            Complete(0.9f);
            _gift.Tick();

            _guarantee.Received(1).GuaranteeNext();
        }

        [Test]
        public void OnceGiven_GivesNoMoreThatLevel()
        {
            Complete(At);
            _gift.Tick();
            _gift.Tick();
            Complete(0.9f);
            _gift.Tick();

            _guarantee.Received(1).GuaranteeNext();
        }

        [Test]
        public void ALaterBonusLevel_GivesNone()
        {
            _level.Level.Returns(FirstBonus + 5);
            Complete(At);
            _gift.Tick();

            _guarantee.DidNotReceive().GuaranteeNext();
        }

        [Test]
        public void AnOrdinaryLevel_GivesNone()
        {
            _parameters.IsExtraColorLevel.Returns(false);
            Complete(At);
            _gift.Tick();

            _guarantee.DidNotReceive().GuaranteeNext();
        }

        [Test]
        public void OutsidePlay_GivesNone()
        {
            _phase.Value = LevelUpPhase.Transitioning;
            Complete(1f);
            _gift.Tick();

            _guarantee.DidNotReceive().GuaranteeNext();
        }

        [Test]
        public void Zero_TurnsItOff()
        {
            _settings.FirstBonusSnipeAtCompletion.Returns(0f);
            Complete(1f);
            _gift.Tick();

            _guarantee.DidNotReceive().GuaranteeNext();
        }

        [Test]
        public void Retry_GivesItAgain_EvenAfterAPop()
        {
            Complete(At);
            _gift.Tick();
            Pop(BalloonType.Disco);
            _gift.ResetRun(1);
            _gift.Tick();

            _guarantee.Received(2).GuaranteeNext();
        }

        private void Pop(BalloonType type)
        {
            var balloon = Substitute.For<IBalloonModel>();
            balloon.TypeName.Returns(type);
            _hits.Handle(new ActorHitMessage(balloon, Vector3.zero, Vector3.zero, HitOutcome.Pop));
        }

        // Every colour the same share of its goal, so the level's completion is that share.
        private void Complete(float share)
        {
            foreach (var color in (IReadOnlyList<string>)Colors)
            {
                _progress.GetProgress(color).Returns((int)(share * Required));
            }
        }
    }
}
