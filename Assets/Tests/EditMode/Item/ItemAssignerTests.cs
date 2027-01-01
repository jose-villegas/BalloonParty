using System;
using System.Collections.Generic;
using System.Reflection;
using BalloonParty.Balloon.Controller;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration;
using BalloonParty.Game.Assist;
using BalloonParty.Game.Level;
using BalloonParty.Game.Upgrades;
using BalloonParty.Item;
using BalloonParty.Balloon;
using BalloonParty.Shared;
using BalloonParty.Shared.Messages;
using BalloonParty.Slots.Capabilities;
using BalloonParty.Slots.Grid;
using MessagePipe;
using BalloonParty.Thrower;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using BalloonParty.Configuration.Items;
using BalloonParty.Configuration.Level;

namespace BalloonParty.Tests.Item
{
    [TestFixture]
    public class ItemAssignerTests
    {
        private SlotGrid _grid;
        private IActiveLevelParameters _levelParams;
        private ILevelParameters _current;
        private IMessageHandler<ItemCheckMessage> _handler;
        private IWeaponStats _weapon;
        private IPlayerNeed _need;
        private IAssistSettings _assist;
        private IBigItemPacingSettings _pacing;
        private IBoardBeat _beat;
        private BigItemPacer _pacer;
        private ItemAssigner _assigner;

        [SetUp]
        public void SetUp()
        {
            var gameConfig = Substitute.For<ISlotGridConfig>();
            gameConfig.SlotsSize.Returns(new Vector2Int(6, 10));
            gameConfig.SlotSeparation.Returns(new Vector2(1f, 0.85f));
            gameConfig.SlotsOffset.Returns(new Vector2(2.5f, 4f));

            _grid = new SlotGrid(gameConfig, new BalancePathHolder());

            _levelParams = Substitute.For<IActiveLevelParameters>();
            _current = Substitute.For<ILevelParameters>();
            _levelParams.Current.Returns(_current);
            _current.Items.Returns(new List<ItemSettings>());
            _current.ItemCadence.Returns(1);
            _current.ItemCountWeights.Returns(WeightsForCount(1));

            var subscriber = Substitute.For<ISubscriber<ItemCheckMessage>>();
            subscriber
                .Subscribe(
                    Arg.Do<IMessageHandler<ItemCheckMessage>>(h => _handler = h),
                    Arg.Any<MessageHandlerFilter<ItemCheckMessage>[]>())
                .Returns(Substitute.For<IDisposable>());

            // Chain planning off: these tests are about the weighted draw, and a planner with no
            // thrower would quietly do nothing anyway.
            var runConfig = Substitute.For<IRunConfig>();
            runConfig.PlanShieldChains.Returns(false);

            _weapon = Substitute.For<IWeaponStats>();
            _need = Substitute.For<IPlayerNeed>();
            _assist = Substitute.For<IAssistSettings>();
            var itemPity = Substitute.For<IPitySettings>();
            itemPity.GrowthPerMiss.Returns(1f);
            itemPity.MaxChance.Returns(0.9f);
            _assist.ItemPity.Returns(itemPity);

            _pacing = Substitute.For<IBigItemPacingSettings>();
            _pacing.PerCycle.Returns(1);
            _pacing.MaxWaiting.Returns(3);
            var itemConfig = Substitute.For<IItemConfiguration>();
            itemConfig.BigItemPacing.Returns(_pacing);
            _beat = Substitute.For<IBoardBeat>();
            _pacer = new BigItemPacer(_grid, _beat, itemConfig);
            _assigner = new ItemAssigner(
                _levelParams, _grid, Substitute.For<ISlotGridConfig>(),
                new BalloonContactRadii(null, 0.375f),
                Substitute.For<IProjectileFlightConfig>(), runConfig, _weapon,
                new ThrowerOriginProvider(), null, subscriber, _need, _assist, _pacer);
            _assigner.Start();
        }

        [Test]
        public void RollWaveCount_OutOfNeed_KeepsTheCurvesDraw()
        {
            for (var i = 0; i < 5; i++)
            {
                Assert.AreEqual(0, _assigner.RollWaveCount(EvenOdds(), 0f, 0f), "no need, no pity, no lift");
            }

            Assert.AreEqual(1, _assigner.RollWaveCount(EvenOdds(), 0.99f, 0.99f));
        }

        [Test]
        public void RollWaveCount_InNeed_AMissRaisesTheNextWavesChanceOfAny()
        {
            _need.Need.Returns(1f);

            Assert.AreEqual(0, _assigner.RollWaveCount(EvenOdds(), 0f, 0f), "no pity yet: the curve's miss stands");

            // 0.5 raised by 1 × 1 pity × 1 need to 1, capped at 0.9: a miss lifts with (0.9 - 0.5) / (1 - 0.5) = 0.8.
            Assert.AreEqual(1, _assigner.RollWaveCount(EvenOdds(), 0f, 0.79f));
        }

        [Test]
        public void RollWaveCount_InNeed_ALiftDrawPastTheRaisedShare_StaysAMiss()
        {
            _need.Need.Returns(1f);
            _assigner.RollWaveCount(EvenOdds(), 0f, 0f);

            Assert.AreEqual(0, _assigner.RollWaveCount(EvenOdds(), 0f, 0.81f));
        }

        [Test]
        public void RollWaveCount_AWaveWithAnItem_ClearsThePity()
        {
            _need.Need.Returns(1f);
            _assigner.RollWaveCount(EvenOdds(), 0f, 0f);
            _assigner.RollWaveCount(EvenOdds(), 0.99f, 0f);

            Assert.AreEqual(0, _assigner.RollWaveCount(EvenOdds(), 0f, 0.01f), "the hit cleared it: nothing to lift");
        }

        [Test]
        public void RollWaveCount_ACurveThatNeverGivesItems_BuildsNoPity()
        {
            _need.Need.Returns(1f);
            for (var i = 0; i < 5; i++)
            {
                Assert.AreEqual(0, _assigner.RollWaveCount(WeightsForCount(0), 0f, 0f));
            }

            Assert.AreEqual(0, _assigner.RollWaveCount(EvenOdds(), 0f, 0.01f), "a level without items owes none");
        }

        [Test]
        public void ResetRun_ClearsTheItemPity()
        {
            _need.Need.Returns(1f);
            _assigner.RollWaveCount(EvenOdds(), 0f, 0f);

            _assigner.ResetRun(1);

            Assert.AreEqual(0, _assigner.RollWaveCount(EvenOdds(), 0f, 0.01f));
        }

        [Test]
        public void OnItemCheck_PicksWithThePlayersNeed()
        {
            _need.Need.Returns(0.75f);
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>(), 0.75f).Returns(bomb);

            var model = new BalloonModel();
            FireItemCheck(new IBalloonModel[] { model }, wave: 1);

            Assert.AreEqual(ItemType.Bomb, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_EmptyNewBalloons_NoAssignment()
        {
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(bomb);

            var model = new BalloonModel();
            FireItemCheck(Array.Empty<IBalloonModel>(), wave: 1);

            Assert.AreEqual(ItemType.None, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_WaveNotOnCadence_NoAssignment()
        {
            _current.ItemCadence.Returns(3);
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(bomb);

            var model = new BalloonModel();
            FireItemCheck(new IBalloonModel[] { model }, wave: 2);

            Assert.AreEqual(ItemType.None, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_NoCandidatesThisLevel_NoAssignment()
        {
            // _current.Items defaults to empty (SetUp) — every type gated out of this level.
            var model = new BalloonModel();
            FireItemCheck(new IBalloonModel[] { model }, wave: 1);

            Assert.AreEqual(ItemType.None, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_PickItemEntryReturnsNull_NoAssignment()
        {
            // Mirrors "every eligible entry is at its cap" — the resolver's PickItemEntry returns null.
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns((ItemSettings)null);

            var model = new BalloonModel();
            FireItemCheck(new IBalloonModel[] { model }, wave: 1);

            Assert.AreEqual(ItemType.None, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_NoEligibleBalloons_NonItemSlotActor_NoAssignment()
        {
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(bomb);

            var model = new ToughBalloonModel(new BalloonModelConfig());
            FireItemCheck(new IBalloonModel[] { model }, wave: 1);

            // ToughBalloonModel does not implement IHasItemSlot — ItemAssigner skips it
            Assert.IsFalse(model is IHasItemSlot);
        }

        [Test]
        public void OnItemCheck_EligibleBalloon_GetsItemAssigned()
        {
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(bomb);

            var model = new BalloonModel();
            FireItemCheck(new IBalloonModel[] { model }, wave: 1);

            Assert.AreEqual(ItemType.Bomb, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_BuildsActiveCountsFromExistingGridState()
        {
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });

            // The assigner reuses one counts buffer and increments it in place after each pick. NSubstitute
            // captures arguments by reference, so a deferred Received() predicate would see the post-increment
            // value — snapshot the count at call time instead.
            var bombCountAtPick = -1;
            _current.PickItemEntry(Arg.Do<IReadOnlyDictionary<string, int>>(
                counts => bombCountAtPick = counts[ItemType.Bomb.ToString()])).Returns(bomb);

            var existing = new BalloonModel();
            existing.Item.Value = ItemType.Bomb;
            _grid.Place(existing, null, new Vector2Int(0, 0));

            var model = new BalloonModel();
            FireItemCheck(new IBalloonModel[] { model }, wave: 1);

            Assert.AreEqual(1, bombCountAtPick);
        }

        [Test]
        public void OnItemCheck_ZeroWeightBalloon_NeverEligible()
        {
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(bomb);

            var model = new BalloonModel(new BalloonModelConfig(itemActivationWeight: 0f));
            FireItemCheck(new IBalloonModel[] { model }, wave: 1);

            Assert.AreEqual(ItemType.None, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_MultipleItemsPerCadence_AssignsCountToDistinctBalloons()
        {
            _current.ItemCountWeights.Returns(WeightsForCount(2));
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(bomb);

            var models = new[] { new BalloonModel(), new BalloonModel(), new BalloonModel() };
            FireItemCheck(models, wave: 1);

            var assigned = 0;
            foreach (var m in models)
            {
                if (m.Item.Value == ItemType.Bomb)
                {
                    assigned++;
                }
            }

            Assert.AreEqual(2, assigned);
        }

        [Test]
        public void OnItemCheck_ItemsPerCadenceExceedsEligible_AssignsAllEligible()
        {
            _current.ItemCountWeights.Returns(WeightsForCount(5));
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(bomb);

            var model = new BalloonModel();
            FireItemCheck(new IBalloonModel[] { model }, wave: 1);

            Assert.AreEqual(ItemType.Bomb, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_InitialSpawn_SeedsInitialItemsIgnoringCadence()
        {
            _current.ItemCadence.Returns(3); // wave 0 is a cadence wave anyway; prove it's unused
            _current.InitialItemCountWeights.Returns(WeightsForCount(2));
            _current.ItemCountWeights.Returns(WeightsForCount(0));
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(bomb);

            var models = new[] { new BalloonModel(), new BalloonModel(), new BalloonModel() };
            FireItemCheck(models, wave: 0, isInitial: true);

            var assigned = 0;
            foreach (var m in models)
            {
                if (m.Item.Value == ItemType.Bomb)
                {
                    assigned++;
                }
            }

            Assert.AreEqual(2, assigned);
        }

        [Test]
        public void OnItemCheck_InitialSpawn_ZeroInitialItems_NoAssignment()
        {
            _current.InitialItemCountWeights.Returns(WeightsForCount(0));
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(bomb);

            var model = new BalloonModel();
            FireItemCheck(new IBalloonModel[] { model }, wave: 0, isInitial: true);

            Assert.AreEqual(ItemType.None, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_LuckyFind_PlacesTheLevelsExtraItemsOnTopOfTheDraw()
        {
            _weapon.ExtraItemChance.Returns(0.3f);
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(bomb);
            GiveExtras(bomb, bomb);

            var models = new[] { new BalloonModel(), new BalloonModel(), new BalloonModel(), new BalloonModel() };
            FireItemCheck(models, wave: 1);

            Assert.AreEqual(3, CountBombs(models), "one from the draw, two extras");
            _current.Received(1).FillExtraItems(
                Arg.Any<List<ItemSettings>>(), Arg.Any<Dictionary<string, int>>(), 0.3f);
        }

        [Test]
        public void OnItemCheck_LevelsOwnExtraItemChance_AddsToLuckyFind()
        {
            _weapon.ExtraItemChance.Returns(0.3f);
            _current.ExtraItemChance.Returns(0.2f);
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(bomb);

            FireItemCheck(new[] { new BalloonModel(), new BalloonModel() }, wave: 1);

            _current.Received(1).FillExtraItems(
                Arg.Any<List<ItemSettings>>(), Arg.Any<Dictionary<string, int>>(), 0.5f);
        }

        [Test]
        public void OnItemCheck_LuckyFind_StillPlacesWhenTheDrawIsZero()
        {
            _current.ItemCountWeights.Returns(WeightsForCount(0));
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            GiveExtras(bomb);

            var models = new[] { new BalloonModel(), new BalloonModel() };
            FireItemCheck(models, wave: 1);

            Assert.AreEqual(1, CountBombs(models));
        }

        [Test]
        public void OnItemCheck_LuckyFind_WaveNotOnCadence_RollsNothing()
        {
            _weapon.ExtraItemChance.Returns(5f);
            _current.ItemCadence.Returns(3);
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            GiveExtras(bomb, bomb);

            var models = new[] { new BalloonModel(), new BalloonModel() };
            FireItemCheck(models, wave: 2);

            Assert.AreEqual(0, CountBombs(models), "cards add items to a cadence wave, they do not add waves");
            _current.DidNotReceive().FillExtraItems(
                Arg.Any<List<ItemSettings>>(), Arg.Any<Dictionary<string, int>>(), Arg.Any<float>());
        }

        [Test]
        public void OnItemCheck_LuckyFind_StopsWhenTheWaveRunsOutOfHosts()
        {
            _current.ItemCountWeights.Returns(WeightsForCount(0));
            var bomb = CreateItemSettings(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            GiveExtras(bomb, bomb, bomb);

            var models = new[] { new BalloonModel(), new BalloonModel() };
            FireItemCheck(models, wave: 1);

            Assert.AreEqual(2, CountBombs(models));
        }

        [Test]
        public void OnItemCheck_BigItem_LandsOnItsWavesBalloonOnTheOffCycle()
        {
            GiveDraw(CreateBigItem(ItemType.Bomb));
            var model = PlaceBalloon(0);

            FireItemCheck(new IBalloonModel[] { model }, wave: 1);
            _pacer.Tick();
            Assert.AreEqual(ItemType.None, model.Item.Value, "it waits for the off-cycle");

            _beat.OffCycles(Arg.Any<float>()).Returns(1);
            _pacer.Tick();
            Assert.AreEqual(ItemType.Bomb, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_SmallItem_LandsWithItsWave()
        {
            GiveDraw(CreateItemSettings(ItemType.Shield));
            var model = PlaceBalloon(0);

            FireItemCheck(new IBalloonModel[] { model }, wave: 1);

            Assert.AreEqual(ItemType.Shield, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_BigItem_PacingOff_LandsWithItsWave()
        {
            _pacing.PerCycle.Returns(0);
            GiveDraw(CreateBigItem(ItemType.Bomb));
            var model = PlaceBalloon(0);

            FireItemCheck(new IBalloonModel[] { model }, wave: 1);

            Assert.AreEqual(ItemType.Bomb, model.Item.Value);
        }

        [Test]
        public void OnItemCheck_InitialSpawn_BigItemsLandAtOnce_AndTheLastBoardsWaitingOnesAreDropped()
        {
            GiveDraw(CreateBigItem(ItemType.Bomb));
            _current.InitialItemCountWeights.Returns(WeightsForCount(1));
            FireItemCheck(new IBalloonModel[] { PlaceBalloon(0) }, wave: 1);
            Assert.AreEqual(1, _pacer.CountWaiting(ItemType.Bomb));

            var model = PlaceBalloon(1);
            FireItemCheck(new IBalloonModel[] { model }, wave: 0, isInitial: true);

            Assert.AreEqual(ItemType.Bomb, model.Item.Value);
            Assert.AreEqual(0, _pacer.CountWaiting(ItemType.Bomb));
        }

        [Test]
        public void OnItemCheck_LuckyFind_ABurstOfBigItemsWaits_AndTheSurplusIsLost()
        {
            _current.ItemCountWeights.Returns(WeightsForCount(0));
            var bomb = CreateBigItem(ItemType.Bomb);
            _current.Items.Returns(new List<ItemSettings> { bomb });
            GiveExtras(bomb, bomb, bomb, bomb, bomb);
            var models = new BalloonModel[6];
            for (var i = 0; i < models.Length; i++)
            {
                models[i] = PlaceBalloon(i);
            }

            FireItemCheck(models, wave: 1);

            Assert.AreEqual(0, CountBombs(models));
            Assert.AreEqual(3, _pacer.CountWaiting(ItemType.Bomb));
        }

        [Test]
        public void OnItemCheck_WaitingItems_CountTowardTheCap()
        {
            var bomb = CreateBigItem(ItemType.Bomb);
            var counted = new List<int>();
            _current.Items.Returns(new List<ItemSettings> { bomb });
            _current.PickItemEntry(Arg.Do<IReadOnlyDictionary<string, int>>(
                counts => counted.Add(counts[ItemType.Bomb.ToString()]))).Returns(bomb);

            FireItemCheck(new IBalloonModel[] { PlaceBalloon(0) }, wave: 1);
            FireItemCheck(new IBalloonModel[] { PlaceBalloon(1) }, wave: 2);

            CollectionAssert.AreEqual(new[] { 0, 1 }, counted);
        }

        [Test]
        public void SampleCount_EmptyCurve_ReturnsZero()
        {
            Assert.AreEqual(0, ItemAssigner.SampleCount(new AnimationCurve(), 0.5f));
            Assert.AreEqual(0, ItemAssigner.SampleCount(null, 0.5f));
        }

        [Test]
        public void SampleCount_SpikeAtTwo_AlwaysTwo()
        {
            var curve = WeightsForCount(2);

            Assert.AreEqual(2, ItemAssigner.SampleCount(curve, 0f));
            Assert.AreEqual(2, ItemAssigner.SampleCount(curve, 0.999f));
        }

        [Test]
        public void SampleCount_EvenSplit_PicksByRoll()
        {
            // Equal weight on 0 and 1 → low roll picks 0, high roll picks 1.
            var curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 1f));

            Assert.AreEqual(0, ItemAssigner.SampleCount(curve, 0.25f));
            Assert.AreEqual(1, ItemAssigner.SampleCount(curve, 0.75f));
        }

        [Test]
        public void PickWeightedIndex_AllZeroWeight_ReturnsNegativeOne()
        {
            var candidates = new List<IHasWriteableItemSlot>
            {
                new BalloonModel(new BalloonModelConfig(itemActivationWeight: 0f)),
                new BalloonModel(new BalloonModelConfig(itemActivationWeight: 0f)),
            };

            Assert.AreEqual(-1, ItemAssigner.PickWeightedIndex(candidates, 0.5f));
        }

        [Test]
        public void PickWeightedIndex_EvenSplit_PicksByRoll()
        {
            var candidates = new List<IHasWriteableItemSlot>
            {
                new BalloonModel(new BalloonModelConfig(itemActivationWeight: 1f)),
                new BalloonModel(new BalloonModelConfig(itemActivationWeight: 1f)),
            };

            Assert.AreEqual(0, ItemAssigner.PickWeightedIndex(candidates, 0.25f));
            Assert.AreEqual(1, ItemAssigner.PickWeightedIndex(candidates, 0.75f));
        }

        [Test]
        public void PickWeightedIndex_ZeroThenNonzero_AlwaysPicksNonzero()
        {
            var candidates = new List<IHasWriteableItemSlot>
            {
                new BalloonModel(new BalloonModelConfig(itemActivationWeight: 0f)),
                new BalloonModel(new BalloonModelConfig(itemActivationWeight: 1f)),
            };

            Assert.AreEqual(1, ItemAssigner.PickWeightedIndex(candidates, 0f));
            Assert.AreEqual(1, ItemAssigner.PickWeightedIndex(candidates, 0.999f));
        }

        private void GiveDraw(ItemSettings item)
        {
            _current.Items.Returns(new List<ItemSettings> { item });
            _current.PickItemEntry(Arg.Any<IReadOnlyDictionary<string, int>>()).Returns(item);
        }

        private BalloonModel PlaceBalloon(int column)
        {
            var model = new BalloonModel();
            _grid.Place(model, null, new Vector2Int(column, 0));
            return model;
        }

        private void GiveExtras(params ItemSettings[] extras)
        {
            _current
                .When(c => c.FillExtraItems(
                    Arg.Any<List<ItemSettings>>(), Arg.Any<Dictionary<string, int>>(), Arg.Any<float>()))
                .Do(call => ((List<ItemSettings>)call[0]).AddRange(extras));
        }

        private static int CountBombs(IReadOnlyList<BalloonModel> models)
        {
            var bombs = 0;
            foreach (var m in models)
            {
                if (m.Item.Value == ItemType.Bomb)
                {
                    bombs++;
                }
            }

            return bombs;
        }

        private void FireItemCheck(IReadOnlyList<IBalloonModel> balloons, int wave, bool isInitial = false)
        {
            _handler.Handle(new ItemCheckMessage(balloons, wave, isInitial));
        }

        // Even odds of no item or one: a draw under 0.5 gives none.
        private static AnimationCurve EvenOdds()
        {
            return new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 1f));
        }

        // A curve whose only non-zero weight is at X = count, so SampleCount deterministically returns
        // that count regardless of the roll.
        private static AnimationCurve WeightsForCount(int count)
        {
            var keys = new Keyframe[count + 1];
            for (var i = 0; i <= count; i++)
            {
                keys[i] = new Keyframe(i, i == count ? 1f : 0f);
            }

            return new AnimationCurve(keys);
        }

        private static ItemSettings CreateItemSettings(ItemType type)
        {
            var settings = new ItemSettings();
            SetField(settings, "_type", type);
            return settings;
        }

        private static ItemSettings CreateBigItem(ItemType type)
        {
            var settings = CreateItemSettings(type);
            SetField(settings, "_bigEffect", true);
            return settings;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance)!
                .SetValue(target, value);
        }
    }
}
