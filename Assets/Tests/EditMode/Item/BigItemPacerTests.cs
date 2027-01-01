using BalloonParty.Balloon.Controller;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration;
using BalloonParty.Configuration.Items;
using BalloonParty.Item;
using BalloonParty.Shared;
using BalloonParty.Slots.Grid;
using NSubstitute;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.Item
{
    [TestFixture]
    public class BigItemPacerTests
    {
        private SlotGrid _grid;
        private IBoardBeat _beat;
        private IBigItemPacingSettings _settings;
        private BigItemPacer _pacer;

        [SetUp]
        public void SetUp()
        {
            var gridConfig = Substitute.For<ISlotGridConfig>();
            gridConfig.SlotsSize.Returns(new Vector2Int(6, 10));
            gridConfig.SlotSeparation.Returns(new Vector2(1f, 0.85f));
            gridConfig.SlotsOffset.Returns(new Vector2(2.5f, 4f));
            _grid = new SlotGrid(gridConfig, new BalancePathHolder());

            _settings = Substitute.For<IBigItemPacingSettings>();
            _settings.CycleShare.Returns(0.5f);
            _settings.PerCycle.Returns(1);
            _settings.MaxWaiting.Returns(3);
            var itemConfig = Substitute.For<IItemConfiguration>();
            itemConfig.BigItemPacing.Returns(_settings);

            _beat = Substitute.For<IBoardBeat>();
            _pacer = new BigItemPacer(_grid, _beat, itemConfig);
        }

        [Test]
        public void Tick_LandsOneEachOffCycle_TheFirstRolledFirst()
        {
            var first = Place(0);
            var second = Place(1);
            _pacer.TryHold(ItemType.Laser, first);
            _pacer.TryHold(ItemType.Paint, second);

            OffCycle(1);
            _pacer.Tick();
            Assert.AreEqual(ItemType.Laser, first.Item.Value);
            Assert.AreEqual(ItemType.None, second.Item.Value, "the same off-cycle lands no second one");

            OffCycle(2);
            Assert.AreEqual(ItemType.Paint, second.Item.Value);
        }

        [Test]
        public void Tick_LandsAsManyAsACycleTakes()
        {
            _settings.PerCycle.Returns(2);
            var models = new[] { Place(0), Place(1), Place(2) };
            foreach (var model in models)
            {
                _pacer.TryHold(ItemType.Bomb, model);
            }

            OffCycle(1);

            Assert.AreEqual(1, _pacer.CountWaiting(ItemType.Bomb));
            Assert.AreEqual(ItemType.None, models[2].Item.Value);
        }

        [Test]
        public void Tick_ItsBalloonPopped_LandsOnAnotherThatNoneWaitsFor()
        {
            var popped = Place(0);
            var spokenFor = Place(1);
            var free = Place(2);
            _pacer.TryHold(ItemType.Bomb, popped);
            _pacer.TryHold(ItemType.Snipe, spokenFor);
            _grid.Remove(new Vector2Int(0, 0));

            OffCycle(1);

            Assert.AreEqual(ItemType.None, popped.Item.Value);
            Assert.AreEqual(ItemType.None, spokenFor.Item.Value);
            Assert.AreEqual(ItemType.Bomb, free.Item.Value);
        }

        [Test]
        public void Tick_NoBalloonCanTakeIt_ItWaitsForTheNextOffCycle()
        {
            var popped = Place(0);
            _pacer.TryHold(ItemType.Bomb, popped);
            _grid.Remove(new Vector2Int(0, 0));

            OffCycle(1);
            Assert.AreEqual(1, _pacer.CountWaiting(ItemType.Bomb));

            var late = Place(3);
            OffCycle(2);
            Assert.AreEqual(ItemType.Bomb, late.Item.Value);
        }

        [Test]
        public void TryHold_EnoughWaiting_TurnsItAway()
        {
            for (var i = 0; i < 3; i++)
            {
                Assert.IsTrue(_pacer.TryHold(ItemType.Bomb, Place(i)));
            }

            Assert.IsFalse(_pacer.TryHold(ItemType.Laser, Place(3)));
            Assert.AreEqual(0, _pacer.CountWaiting(ItemType.Laser));
        }

        [Test]
        public void ResetRun_DropsWhatWaits_AndTheNewRunsFirstOffCycleCounts()
        {
            OffCycle(7);
            _pacer.TryHold(ItemType.Bomb, Place(0));

            _pacer.ResetRun(1);
            Assert.AreEqual(0, _pacer.CountWaiting(ItemType.Bomb));

            var model = Place(1);
            _pacer.TryHold(ItemType.Bomb, model);
            OffCycle(0);
            Assert.AreEqual(ItemType.None, model.Item.Value, "the count starting over is no off-cycle");

            OffCycle(1);
            Assert.AreEqual(ItemType.Bomb, model.Item.Value);
        }

        [Test]
        public void ShippedItems_AllButTheShieldArePaced_HalfACycleIn()
        {
            var shipped = AssetDatabase.LoadAssetAtPath<ItemConfiguration>("Assets/Configuration/ItemConfiguration.asset");

            foreach (var item in shipped.Items)
            {
                Assert.AreEqual(item.Type != ItemType.Shield, item.BigEffect, item.Type.ToString());
            }

            Assert.AreEqual(0.5f, shipped.BigItemPacing.CycleShare);
            Assert.Greater(shipped.BigItemPacing.PerCycle, 0);
        }

        private void OffCycle(int count)
        {
            _beat.OffCycles(0.5f).Returns(count);
            _pacer.Tick();
        }

        private BalloonModel Place(int column)
        {
            var model = new BalloonModel();
            _grid.Place(model, null, new Vector2Int(column, 0));
            return model;
        }
    }
}
