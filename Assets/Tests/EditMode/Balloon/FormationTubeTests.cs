using System.Collections.Generic;
using System.Linq;
using BalloonParty.Balloon.Formation;
using BalloonParty.Balloon.Model;
using BalloonParty.Shared;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Grid;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Balloon
{
    // A spinning tube's geometry: where its walls stand about the slot it turns, and that they carry the free line
    // round with them as a straight open line through that slot.
    [TestFixture]
    public class FormationTubeTests
    {
        private static readonly Vector2Int Centre = new(3, 3);

        private SlotGrid _grid;

        [SetUp]
        public void SetUp()
        {
            BuildGrid(7, 8);
        }

        [Test]
        public void AnchorAbout_PutsTheCentreOnTheMiddleLine_AtItsMiddleSlot_OrTheOneFurtherAlong(
            [Values(0, 1, 2, 3, 4, 5)] int direction, [Values(2, 3, 4)] int length)
        {
            var anchor = FormationTube.AnchorAbout(Centre, direction, length);
            var middle = new List<Vector2Int>();

            FormationTube.AddMiddle(anchor, direction, length, middle);

            Assert.AreEqual(length + 1, middle.Count);
            Assert.AreEqual(Centre, middle[(length + 1) / 2]);
        }

        [Test]
        public void AnchorAbout_TheWallsStandWithinTheSpinReachOfTheCentre_ButNeverOnTheFreeLine(
            [Values(0, 1, 2)] int direction, [Values(2, 3, 4)] int length)
        {
            var slots = WallsAbout(Centre, direction, length);
            var middle = new List<Vector2Int>();
            FormationTube.AddMiddle(FormationTube.AnchorAbout(Centre, direction, length), direction, length, middle);

            Assert.AreEqual(2 * length, slots.Distinct().Count());
            Assert.IsTrue(slots.All(s => HexCoordinates.Distance(Centre, s) <= FormationTube.SpinReach));
            CollectionAssert.IsEmpty(slots.Intersect(middle), "the free line is open");
        }

        [Test]
        public void TurnsAbout_ACentreWithRoomForEveryTurn_IsTrue([Values(2, 3, 4)] int length)
        {
            Assert.IsTrue(FormationTube.TurnsAbout(_grid, Centre, length, 7, 7, new List<Vector2Int>()));
        }

        [Test]
        public void TurnsAbout_ACentreWhoseWallsTurnOffTheBoard_IsFalse()
        {
            var scratch = new List<Vector2Int>();
            var nearTheEdge = new Vector2Int(1, 4);

            Assert.IsTrue(FormationTube.TurnsAbout(_grid, nearTheEdge, 2, 7, 7, scratch), "its six neighbours are on the board");
            Assert.IsFalse(FormationTube.TurnsAbout(_grid, nearTheEdge, 3, 7, 7, scratch), "one wall turns to two steps west");
            Assert.IsFalse(FormationTube.TurnsAbout(_grid, new Vector2Int(0, 4), 2, 7, 7, scratch));
        }

        [Test]
        public void TurnsAbout_AWallThatTurnsBelowTheLastRow_IsFalse()
        {
            var scratch = new List<Vector2Int>();

            Assert.IsTrue(FormationTube.TurnsAbout(_grid, Centre, 2, 4, 4, scratch), "the six neighbours reach row 4");
            Assert.IsFalse(FormationTube.TurnsAbout(_grid, Centre, 2, 3, 3, scratch));
        }

        // Of length 3 about (3, 3) the walls lie on rows 2 and 4 when level, and reach rows 1 and 5 when slanted.
        [Test]
        public void TurnsAbout_TheLastFlatRowBoundsOnlyTheLevelTurns_TheLastRowAllOfThem()
        {
            var scratch = new List<Vector2Int>();

            Assert.IsTrue(FormationTube.TurnsAbout(_grid, Centre, 3, 5, 4, scratch));
            Assert.IsFalse(FormationTube.TurnsAbout(_grid, Centre, 3, 4, 4, scratch), "slanted, a wall reaches row 5");
            Assert.IsFalse(FormationTube.TurnsAbout(_grid, Centre, 3, 5, 3, scratch), "level, a wall lies on row 4");
        }

        [Test]
        public void TryTurn_ATubesWallsTurnSixtyDegreesAboutTheCentre_ThroughAllSixTurns_WithTheFreeLineStillStraightAndOpen(
            [Values(0, 1, 2)] int direction, [Values(2, 3, 4)] int length, [Values(true, false)] bool clockwise)
        {
            var members = new List<IWriteableFormationMember>();
            var start = WallsAbout(Centre, direction, length);
            foreach (var slot in start)
            {
                var member = new UnbreakableBalloonModel(new BalloonModelConfig());
                _grid.Place(member, null, slot);
                members.Add(member);
            }

            var middle = new List<Vector2Int>();
            FormationTube.AddMiddle(FormationTube.AnchorAbout(Centre, direction, length), direction, length, middle);
            var moves = new List<SlotMove>();
            var turn = clockwise ? 1 : -1;

            for (var turns = 1; turns <= 6; turns++)
            {
                Assert.IsTrue(
                    FormationSpinner.TryTurn(
                        _grid, Centre, members, clockwise, null, moves, FormationTube.SpinReach), "turn " + turns);
                Assert.AreEqual(2 * length, moves.Count, "no member stands on the centre");
                Apply(moves);

                CollectionAssert.AreEquivalent(
                    start.Select(s => HexCoordinates.Rotate(s, Centre, turns * turn)),
                    members.Select(m => m.SlotIndex.Value), "after " + turns);
                var line = middle.Select(s => HexCoordinates.Rotate(s, Centre, turns * turn)).ToList();
                Assert.IsTrue(line.All(s => _grid.IsEmpty(s.x, s.y)), "the free line is open after " + turns);
                Assert.IsTrue(line.All(s => OnOneLineThrough(s, direction + (turns * turn))), "and straight");
            }
        }

        // The slots of a tube of length about the centre running along direction (its walls only).
        private static List<Vector2Int> WallsAbout(Vector2Int centre, int direction, int length)
        {
            var slots = new List<Vector2Int>();
            FormationTube.AddSlots(FormationTube.AnchorAbout(centre, direction, length), direction, length, slots);
            return slots;
        }

        private static bool OnOneLineThrough(Vector2Int slot, int direction)
        {
            return slot == Centre
                   || Enumerable.Range(1, 3).Any(d =>
                       FormationSpinnerOut(direction, d) == slot || FormationSpinnerOut(direction + 3, d) == slot);
        }

        private static Vector2Int FormationSpinnerOut(int direction, int distance)
        {
            return FormationSpinner.Out(Centre, direction, distance);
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
