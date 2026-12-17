using System.Collections.Generic;
using System.Linq;
using BalloonParty.Balloon.Formation;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Type;
using BalloonParty.Shared;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Grid;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Balloon
{
    [TestFixture]
    public class FormationSliderTests
    {
        private SlotGrid _grid;
        private List<IWriteableFormationMember> _members;
        private List<SlotMove> _moves;

        [SetUp]
        public void SetUp()
        {
            BuildGrid(7, 8);
            _members = new List<IWriteableFormationMember>();
            _moves = new List<SlotMove>();
        }

        [TestCase(0, 1, false, true)]
        [TestCase(3, 1, false, true)]
        [TestCase(6, 1, false, false)]
        [TestCase(6, 2, false, true)]
        [TestCase(9, 3, false, true)]
        [TestCase(1, 1, false, false)]
        [TestCase(1, 1, true, true)]
        [TestCase(5, 1, true, true)]
        [TestCase(2, 2, true, true)]
        [TestCase(8, 2, true, true)]
        [TestCase(7, 1, true, false)]
        [TestCase(8, 1, true, false)]
        [TestCase(0, 2, true, false)]
        [TestCase(3, 3, true, false)]
        public void Takes_AlongRowsOrADiagonal_AndASingleRowLeansOneWayOnly(
            int variant, int height, bool diagonally, bool expected)
        {
            Assert.AreEqual(expected, FormationSlider.Takes(variant, height, diagonally));
        }

        [TestCase(0, 1, 0)]
        [TestCase(5, 1, 5)]
        [TestCase(6, 2, 0)]
        [TestCase(11, 2, 5)]
        public void LeanAndDirection_ReadTheVariantsTwoHalves(int variant, int lean, int direction)
        {
            Assert.AreEqual(lean, FormationSlider.Lean(variant));
            Assert.AreEqual(direction, FormationSlider.Direction(variant));
        }

        [Test]
        public void AddSlots_LaysRowsFromTheWestEnd_EachOneStepDownTheLean()
        {
            var south = new List<Vector2Int>();
            var southWest = new List<Vector2Int>();

            FormationSlider.AddSlots(new Vector2Int(2, 2), 2, 3, 1, south);
            FormationSlider.AddSlots(new Vector2Int(2, 2), 2, 2, 2, southWest);

            CollectionAssert.AreEqual(
                new[]
                {
                    new Vector2Int(2, 2), new Vector2Int(3, 2), new Vector2Int(2, 3), new Vector2Int(3, 3),
                    new Vector2Int(3, 4), new Vector2Int(4, 4),
                },
                south, "south-east: an odd row sits half a slot right");
            CollectionAssert.AreEqual(
                new[] { new Vector2Int(2, 2), new Vector2Int(3, 2), new Vector2Int(1, 3), new Vector2Int(2, 3) },
                southWest);
        }

        [Test]
        public void Sweep_IsEverySlotTheBlockHoldsOverItsTravel_EachOnce()
        {
            var block = new[] { new Vector2Int(2, 2), new Vector2Int(3, 2) };
            var sweep = new List<Vector2Int> { new Vector2Int(9, 9) };

            FormationSlider.Sweep(block, 0, 2, sweep);

            CollectionAssert.AreEqual(Enumerable.Range(2, 4).Select(x => new Vector2Int(x, 2)), sweep.OrderBy(s => s.x));
            Assert.AreEqual(4, sweep.Count, "the slots the block passes over twice count once, and the list was cleared");
        }

        [Test]
        public void Sweep_AlongADiagonal_FollowsEachMembersColumnOfThatDiagonal()
        {
            var block = new[] { new Vector2Int(2, 2), new Vector2Int(3, 2) };
            var sweep = new List<Vector2Int>();

            FormationSlider.Sweep(block, 1, 1, sweep);

            CollectionAssert.AreEquivalent(
                new[]
                {
                    new Vector2Int(2, 2), new Vector2Int(2, 3), new Vector2Int(3, 2), new Vector2Int(3, 3),
                },
                sweep);
        }

        [TestCase(0)]
        [TestCase(3)]
        public void TrySlide_EveryMemberMovesOneSlotAlongTheDirection_AndNobodyElse(int direction)
        {
            var block = AddBlock(new Vector2Int(3, 3), 2, 1);

            Assert.IsTrue(FormationSlider.TrySlide(_grid, _members, direction, null, _moves));

            Assert.AreEqual(2, _moves.Count);
            foreach (var member in block)
            {
                Assert.AreEqual(
                    HexCoordinates.Step(member.SlotIndex.Value, direction),
                    _moves.Single(m => ReferenceEquals(m.Actor, member)).Target);
            }
        }

        [Test]
        public void TrySlide_ASlideRepeated_WalksTheBlockAlongAndBackToWhereItStood()
        {
            var block = AddBlock(new Vector2Int(2, 2), 2, 2);
            var start = block.Select(m => m.SlotIndex.Value).ToList();

            foreach (var direction in new[] { 1, 1, 4, 4 })
            {
                Assert.IsTrue(FormationSlider.TrySlide(_grid, _members, direction, null, _moves), "direction " + direction);
                Apply(_moves);
                Assert.IsTrue(_members.All(m => _grid.At(m.SlotIndex.Value) == m));
            }

            CollectionAssert.AreEqual(start, block.Select(m => m.SlotIndex.Value));
        }

        [Test]
        public void TrySlide_ABalloonInTheSlotARowSlidesInto_GoesToTheSlotThatRowsTailLeaves()
        {
            AddBlock(new Vector2Int(2, 3), 2, 2);
            var first = PlaceBalloon(new Vector2Int(1, 3));
            var second = PlaceBalloon(new Vector2Int(2, 4));

            Assert.IsTrue(FormationSlider.TrySlide(_grid, _members, 3, null, _moves));

            Assert.AreEqual(6, _moves.Count);
            Assert.AreEqual(new Vector2Int(3, 3), _moves.Single(m => ReferenceEquals(m.Actor, first)).Target);
            Assert.AreEqual(new Vector2Int(4, 4), _moves.Single(m => ReferenceEquals(m.Actor, second)).Target);
            Apply(_moves);
            Assert.AreSame(first, _grid.At(new Vector2Int(3, 3)));
            Assert.AreSame(second, _grid.At(new Vector2Int(4, 4)));
            Assert.IsTrue(_members.All(m => _grid.At(m.SlotIndex.Value) == m), "every member on its slot");
        }

        [Test]
        public void TrySlide_AlongADiagonal_ABalloonInTheWayGoesToTheTopOfThatDiagonalColumn()
        {
            AddBlock(new Vector2Int(2, 2), 2, 2);
            var balloon = PlaceBalloon(new Vector2Int(3, 4));

            Assert.IsTrue(FormationSlider.TrySlide(_grid, _members, 1, null, _moves));

            Assert.AreEqual(5, _moves.Count);
            Assert.AreEqual(new Vector2Int(2, 2), _moves.Single(m => ReferenceEquals(m.Actor, balloon)).Target);
            Apply(_moves);
            Assert.AreSame(balloon, _grid.At(new Vector2Int(2, 2)));
        }

        [Test]
        public void TrySlide_BlockedBySomethingItCannotTradeWith_ReturnsFalseWithNoMoves(
            [Values("unbreakable", "tough", "anchored")] string blocker)
        {
            AddBlock(new Vector2Int(2, 3), 2, 1);
            _grid.Place(Blocker(blocker), null, new Vector2Int(4, 3));
            _moves.Add(new SlotMove(_members[0], new Vector2Int(0, 0)));

            Assert.IsFalse(FormationSlider.TrySlide(_grid, _members, 0, null, _moves));

            Assert.AreEqual(0, _moves.Count);
            Assert.IsTrue(FormationSlider.TrySlide(_grid, _members, 3, null, _moves), "the other way is free");
        }

        [Test]
        public void TrySlide_OneRowBlocked_BlocksTheWholeBlock()
        {
            AddBlock(new Vector2Int(2, 2), 2, 2);
            _grid.Place(new UnbreakableBalloonModel(new BalloonModelConfig()), null, new Vector2Int(1, 3));

            Assert.IsFalse(FormationSlider.TrySlide(_grid, _members, 3, null, _moves));
            Assert.AreEqual(0, _moves.Count);
        }

        [Test]
        public void TrySlide_OffTheBoard_ReturnsFalseWithNoMoves()
        {
            AddBlock(new Vector2Int(5, 3), 2, 1);
            _moves.Add(new SlotMove(_members[0], new Vector2Int(0, 0)));

            Assert.IsFalse(FormationSlider.TrySlide(_grid, _members, 0, null, _moves));

            Assert.AreEqual(0, _moves.Count);
            Assert.IsTrue(FormationSlider.TrySlide(_grid, _members, 3, null, _moves));
        }

        [Test]
        public void TrySlide_ASlideThatWouldCloseAShotWall_ReturnsFalse_AndLeavesTheWallAsItWas()
        {
            // Three columns; walls at both sides of row 3. The member on row 4 slides north-east into row 3's middle.
            BuildGrid(3, 8);
            _members.Clear();
            AddMembers(new Vector2Int(1, 4));
            PlaceUnbreakable(new Vector2Int(0, 3));
            PlaceUnbreakable(new Vector2Int(2, 3));
            var wall = new ShotWall();
            wall.Load(_grid);
            Assert.IsFalse(wall.Spans(), "control: the board is open before the slide");

            Assert.IsFalse(FormationSlider.TrySlide(_grid, _members, 5, wall, _moves));
            Assert.AreEqual(0, _moves.Count);
            Assert.IsFalse(wall.Spans(), "the check leaves the wall as it found it");
            Assert.IsTrue(FormationSlider.TrySlide(_grid, _members, 3, wall, _moves), "west stays open");
            Assert.IsTrue(FormationSlider.TrySlide(_grid, _members, 5, null, _moves), "a null wall checks nothing");
        }

        private static IWriteableDynamicSlotActor Blocker(string kind)
        {
            switch (kind)
            {
                case "tough":
                    return new ToughBalloonModel(new BalloonModelConfig(BalloonType.Tough, hitsToPop: 3));

                case "anchored":
                    var balloon = new BalloonModel();
                    balloon.SetHeldByCover(true);
                    return balloon;

                default:
                    return new UnbreakableBalloonModel(new BalloonModelConfig());
            }
        }

        // A block of width by height from its north-west slot, each row one step down south-east.
        private List<IWriteableFormationMember> AddBlock(Vector2Int anchor, int width, int height)
        {
            var slots = new List<Vector2Int>();
            FormationSlider.AddSlots(anchor, width, height, 1, slots);
            return AddMembers(slots.ToArray());
        }

        private List<IWriteableFormationMember> AddMembers(params Vector2Int[] slots)
        {
            var added = new List<IWriteableFormationMember>();
            foreach (var slot in slots)
            {
                var member = new UnbreakableBalloonModel(new BalloonModelConfig());
                _grid.Place(member, null, slot);
                _members.Add(member);
                added.Add(member);
            }

            return added;
        }

        private void PlaceUnbreakable(Vector2Int slot)
        {
            _grid.Place(new UnbreakableBalloonModel(new BalloonModelConfig()), null, slot);
        }

        private BalloonModel PlaceBalloon(Vector2Int slot)
        {
            var balloon = new BalloonModel();
            _grid.Place(balloon, null, slot);
            return balloon;
        }

        // As the balancer does it: every actor leaves its slot before any lands.
        private void Apply(IReadOnlyList<SlotMove> moves)
        {
            foreach (var move in moves)
            {
                _grid.Remove(move.Actor.SlotIndex.Value);
            }

            foreach (var move in moves)
            {
                _grid.Place(move.Actor, null, move.Target);
            }
        }

        private void BuildGrid(int columns, int rows)
        {
            var gridConfig = Substitute.For<ISlotGridConfig>();
            gridConfig.SlotsSize.Returns(new Vector2Int(columns, rows));
            _grid = new SlotGrid(gridConfig, new BalancePathHolder());
        }
    }
}
