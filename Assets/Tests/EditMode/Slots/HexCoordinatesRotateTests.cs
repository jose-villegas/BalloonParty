using BalloonParty.Slots.Grid;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Slots
{
    [TestFixture]
    public class HexCoordinatesRotateTests
    {
        // Centres of both row parities, and in the corners, where a turned slot lands off the board.
        private static readonly Vector2Int[] Centres = { new(3, 3), new(3, 4), new(0, 0), new(6, 7) };

        [Test]
        public void Rotate_SixSingleTurns_ComeBackToTheSlot_AfterEachOneMatchesTurningThatManyAtOnce()
        {
            foreach (var centre in Centres)
            {
                for (var col = 0; col < 7; col++)
                {
                    for (var row = 0; row < 8; row++)
                    {
                        var slot = new Vector2Int(col, row);
                        var turned = slot;
                        for (var turns = 1; turns <= 6; turns++)
                        {
                            turned = HexCoordinates.Rotate(turned, centre, 1);
                            Assert.AreEqual(
                                HexCoordinates.Rotate(slot, centre, turns), turned, $"{slot} about {centre}, {turns} turns");
                        }

                        Assert.AreEqual(slot, turned, $"{slot} about {centre}");
                    }
                }
            }
        }

        [Test]
        public void Rotate_AWholeTurnEitherWay_AndNoTurn_LeaveTheSlotWhereItIs([Values(-12, -6, 0, 6, 12)] int turns)
        {
            foreach (var centre in Centres)
            {
                var slot = new Vector2Int(5, 2);

                Assert.AreEqual(slot, HexCoordinates.Rotate(slot, centre, turns));
            }
        }

        [Test]
        public void Rotate_TheCentreItself_StaysPut([Values(1, 2, -1, 5)] int turns)
        {
            foreach (var centre in Centres)
            {
                Assert.AreEqual(centre, HexCoordinates.Rotate(centre, centre, turns));
            }
        }

        [Test]
        public void Rotate_KeepsTheDistanceFromTheCentre([Values(-5, -1, 1, 2, 3, 4)] int turns)
        {
            foreach (var centre in Centres)
            {
                for (var col = 0; col < 7; col++)
                {
                    for (var row = 0; row < 8; row++)
                    {
                        var slot = new Vector2Int(col, row);

                        Assert.AreEqual(
                            HexCoordinates.Distance(centre, slot),
                            HexCoordinates.Distance(centre, HexCoordinates.Rotate(slot, centre, turns)),
                            $"{slot} about {centre}, {turns} turns");
                    }
                }
            }
        }

        // A slot on a line out from the centre turns to the same distance along the line turned by as much: an east
        // neighbour of the centre turns one sixth clockwise to its south-east neighbour.
        [Test]
        public void Rotate_ASlotOnALineThroughTheCentre_GoesToTheSameDistanceAlongTheLineTurned(
            [Values(0, 1, 2, 3, 4, 5)] int direction, [Values(1, 2, 3)] int distance,
            [Values(-7, -1, 1, 2, 5, 7)] int turns, [Values(3, 4)] int centreRow)
        {
            var centre = new Vector2Int(3, centreRow);

            var turned = HexCoordinates.Rotate(Out(centre, direction, distance), centre, turns);

            Assert.AreEqual(Out(centre, direction + turns, distance), turned);
        }

        // A slot off every line through the centre (here, east then south-east of it) turns as a rigid body: the
        // path of steps to it from the centre turns with it.
        [Test]
        public void Rotate_ASlotOnNoLineThroughTheCentre_TurnsWithThePathOfStepsThatReachesIt(
            [Values(1, 2, -1, 4)] int turns, [Values(3, 4)] int centreRow)
        {
            var centre = new Vector2Int(3, centreRow);
            for (var first = 0; first < HexCoordinates.Directions; first++)
            {
                for (var second = 0; second < HexCoordinates.Directions; second++)
                {
                    var slot = HexCoordinates.Step(HexCoordinates.Step(centre, first), second);

                    var turned = HexCoordinates.Rotate(slot, centre, turns);

                    var expected = HexCoordinates.Step(HexCoordinates.Step(centre, first + turns), second + turns);
                    Assert.AreEqual(expected, turned, $"path {first}, {second}");
                }
            }
        }

        [Test]
        public void Rotate_ClockwiseAndCounterClockwise_UndoEachOther([Values(1, 2, 3)] int turns)
        {
            foreach (var centre in Centres)
            {
                var slot = new Vector2Int(1, 6);

                var there = HexCoordinates.Rotate(slot, centre, turns);

                Assert.AreEqual(slot, HexCoordinates.Rotate(there, centre, -turns));
            }
        }

        private static Vector2Int Out(Vector2Int centre, int direction, int distance)
        {
            var slot = centre;
            for (var i = 0; i < distance; i++)
            {
                slot = HexCoordinates.Step(slot, direction);
            }

            return slot;
        }
    }
}
