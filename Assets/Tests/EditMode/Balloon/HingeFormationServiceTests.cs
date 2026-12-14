using System.Collections.Generic;
using System.Linq;
using BalloonParty.Balloon.Formation;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Level;
using BalloonParty.Game.Level;
using BalloonParty.Projectile;
using BalloonParty.Shared;
using BalloonParty.Slots.Grid;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using static BalloonParty.Tests.Balloon.FormationTestCatalog;

namespace BalloonParty.Tests.Balloon
{
    // A hinge is the only template in the catalog (a "Gate" of the given length and swing), standing where its
    // unbreakables already stand: a flat line through (3, 3) from the west. The planner picks the pivot and the arc's
    // start, so every position is read off the formation's TurnCentre and its members' distances from it.
    [TestFixture]
    public class HingeFormationServiceTests
    {
        private SlotGrid _grid;
        private IUnbreakableFormationSettings _settings;
        private UnbreakableFormationService _service;
        private FakeUnbreakableCaller _caller;
        private List<UnbreakableBalloonModel> _unbreakables;
        private Dictionary<IWriteableFormationMember, int> _reach;
        private Vector2Int _pivot;
        private int _start;
        private int _relocations;

        [SetUp]
        public void SetUp()
        {
            var gridConfig = Substitute.For<ISlotGridConfig>();
            gridConfig.SlotsSize.Returns(new Vector2Int(7, 8));
            gridConfig.SlotSeparation.Returns(new Vector2(0.5f, 0.85f));
            _grid = new SlotGrid(gridConfig, new BalancePathHolder());

            _settings = Substitute.For<IUnbreakableFormationSettings>();
            _settings.Enabled.Returns(true);
            _settings.ReshapeEveryCycles.Returns(6);
            _settings.BottomClearance.Returns(2);
            _settings.SpotChoices.Returns(1);
            _settings.TurnReverseEveryCycles.Returns(4);

            var balloonsConfig = Substitute.For<IBalloonsConfiguration>();
            balloonsConfig.UnbreakableFormation.Returns(_settings);

            var levelParameters = Substitute.For<ILevelParameters>();
            levelParameters.ScheduledScenario.Returns(ScenarioKind.Sky);
            var level = Substitute.For<IActiveLevelParameters>();
            level.Current.Returns(levelParameters);
            level.Level.Returns(1);

            _caller = new FakeUnbreakableCaller(_grid);
            _caller.ArriveOnCall();

            _service = new UnbreakableFormationService(_grid, balloonsConfig, new ProjectileRegistry(), level, _caller)
            {
                Random01 = () => 0f,
            };
            _service.Start();

            _unbreakables = new List<UnbreakableBalloonModel>();
            _relocations = 0;
        }

        [TearDown]
        public void TearDown()
        {
            _service.Dispose();
        }

        [Test]
        public void UnbreakablesOnALine_FormAHingeAboutOneEnd_ClockwiseFirstWhateverTheDice()
        {
            _service.Random01 = () => 0.9f;

            var hinge = FormHinge(3, 2);

            Assert.IsTrue(_service.HasTurningFormation);
            Assert.AreEqual(FormationShape.Hinge, hinge.Shape);
            Assert.AreEqual(3, hinge.MemberList.Count);
            Assert.IsTrue(hinge.Clockwise, "a hinge swings clockwise first; only one that turns round takes the dice");
            Assert.AreEqual(2, hinge.Swing);
            Assert.AreEqual(0, hinge.SwingAt);
            Assert.IsTrue(_unbreakables.All(u => u.IsAnchored && u.InFormation.Value));
            Assert.AreSame(_grid.At(_pivot), hinge.MemberList.Single(m => m.SlotIndex.Value == _pivot));
            Assert.AreEqual(0, _caller.Calls.Count);
        }

        [Test]
        public void AHingeSwingsClockwiseItsSwing_ThenBack_AndSoOn()
        {
            FormHinge(3, 2);
            AssertAt(0);

            // Beat by beat the steps from the start go 1, 2, 1, 0, 1, 2, 1, 0: it reverses at each end of the arc.
            foreach (var swingAt in new[] { 1, 2, 1, 0, 1, 2, 1, 0 })
            {
                Beat();

                AssertAt(swingAt);
            }
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(5)]
        public void AHingeOfAnySwing_ReversesAtTheEndsOfItsArc(int swing)
        {
            var hinge = FormHinge(2, swing, line: Line(2));
            var expected = 0;
            var step = 1;

            for (var beat = 0; beat < (swing * 3) + 2; beat++)
            {
                if (expected + step < 0 || expected + step > swing)
                {
                    step = -step;
                }

                expected += step;
                Beat();

                AssertAt(expected);
                Assert.AreEqual(expected, hinge.SwingAt);
            }
        }

        [Test]
        public void ThePivotNeverMoves_AndIsNotWalking_WhileTheRestAre()
        {
            FormHinge(4, 2);
            var pivot = (UnbreakableBalloonModel)_grid.At(_pivot);
            Assert.IsFalse(pivot.Walking, "control: nothing walks before the first beat");

            Beat();
            Beat();

            Assert.AreEqual(_pivot, pivot.SlotIndex.Value);
            Assert.IsFalse(pivot.Walking);
            Assert.IsTrue(_unbreakables.Where(u => u != pivot).All(u => u.Walking));
        }

        [Test]
        public void ABlockedHinge_MidArc_SwingsBackEarly()
        {
            var hinge = FormHinge(3, 3);
            Beat();
            Outsider(Out(_start + 2, 2));

            Beat();

            AssertAt(0);
            Assert.IsFalse(hinge.Clockwise, "it goes on the way that worked");
            Assert.AreEqual(0, hinge.SwingAt);
        }

        [Test]
        public void ABlockedHinge_AtTheStartOfItsArc_MissesTheBeat_RatherThanLeaveTheArc()
        {
            var hinge = FormHinge(3, 3);
            var relocations = _relocations;
            Outsider(Out(_start + 1, 2));

            Beat();

            Assert.AreEqual(relocations, _relocations);
            AssertAt(0);
            Assert.IsTrue(hinge.Clockwise);
            Assert.AreEqual(0, hinge.SwingAt);
        }

        [Test]
        public void ABlockedHinge_AtTheEndOfItsArc_MissesTheBeat_RatherThanLeaveTheArc()
        {
            var hinge = FormHinge(3, 1);
            Beat();
            AssertAt(1);
            var relocations = _relocations;
            Outsider(Out(_start, 2));

            Beat();

            Assert.AreEqual(relocations, _relocations);
            AssertAt(1);
            Assert.AreEqual(1, hinge.SwingAt);

            _grid.Remove(Out(_start, 2));
            Beat();

            AssertAt(0);
        }

        [Test]
        public void ABlockedHinge_BothWays_MissesTheBeat()
        {
            var hinge = FormHinge(3, 3);
            Beat();
            var relocations = _relocations;
            Outsider(Out(_start + 2, 2));
            Outsider(Out(_start, 2));

            Beat();

            Assert.AreEqual(relocations, _relocations);
            AssertAt(1);
            Assert.IsTrue(hinge.Clockwise);
            Assert.AreEqual(1, hinge.SwingAt);
        }

        [Test]
        public void ABalloonInAHingesWay_TradesPlacesWithTheSwing()
        {
            FormHinge(3, 2);
            var balloon = new BalloonModel();
            _grid.Place(balloon, null, Out(_start + 1, 2));

            Beat();

            AssertAt(1);
            Assert.AreSame(balloon, _grid.At(balloon.SlotIndex.Value));
        }

        [Test]
        public void TheBoardsTurnBackBeat_DoesNotReverseAHingeSwingingInAnArc()
        {
            var hinge = FormHinge(3, 2);
            Arrange();
            Arrange();
            Arrange();

            Assert.IsTrue(hinge.Clockwise, "cycle 4 turns rings and spinners round, not a hinge");
            Beat();
            AssertAt(1);
        }

        [Test]
        public void TheBoardsTurnBackBeat_ReversesAHingeThatTurnsRound()
        {
            var hinge = FormHinge(3, 6);
            Arrange();
            Arrange();
            Arrange();

            Assert.IsFalse(hinge.Clockwise);
            Beat();
            AssertAt(-1);
        }

        [Test]
        public void AHingeOfSwingSix_GoesOnRoundOneWay_PastWhereAnArcWouldTurnBack()
        {
            var hinge = FormHinge(3, 6, clockwise: true);

            for (var beat = 1; beat <= 14; beat++)
            {
                Beat();

                AssertAt(beat);
            }

            Assert.IsTrue(hinge.Clockwise);
        }

        [Test]
        public void AHingeWithFewerUnbreakablesThanItsLength_CallsTheRest_AlongTheLine()
        {
            _settings.Catalog(Gate(3, 2));
            AddUnbreakables(Slot(3, 3), Slot(4, 3));

            Arrange();

            var hinge = _service.Formations.Single();
            Assert.AreEqual(1, _caller.Arrivals.Count);
            Assert.AreEqual(3, hinge.MemberList.Count);
            _pivot = hinge.TurnCentre;
            Assert.AreEqual(1, hinge.MemberList.Count(m => m.SlotIndex.Value == _pivot), "a member stands on the pivot");
            Assert.GreaterOrEqual(Enumerable.Range(0, HexCoordinates.Directions).Count(d => LineAlong(hinge, d)), 1,
                "the three stand on a straight line out from the pivot");
        }

        private static Vector2Int Slot(int col, int row)
        {
            return new Vector2Int(col, row);
        }

        // West to east along row 3 from column 3: count slots.
        private static Vector2Int[] Line(int count)
        {
            return Enumerable.Range(0, count).Select(i => Slot(3 + i, 3)).ToArray();
        }

        private static FormationTemplate Gate(int count, int swing)
        {
            return Template("Gate", new FormationPart(FormationShape.Hinge, count, false, swing));
        }

        private Vector2Int Out(int direction, int distance)
        {
            return FormationSpinner.Out(_pivot, direction, distance);
        }

        // Whether every member stands on the straight line out from the pivot along the direction.
        private bool LineAlong(StandingFormation hinge, int direction)
        {
            var slots = hinge.MemberList.Select(m => m.SlotIndex.Value).ToList();
            return Enumerable.Range(0, hinge.MemberList.Count).All(i => slots.Contains(Out(direction, i)));
        }

        // Every member that stands off the pivot is the number of steps from the arc's start (negative: back from it)
        // clockwise, on the slot at its distance along that direction.
        private void AssertAt(int steps)
        {
            foreach (var unbreakable in _unbreakables)
            {
                var distance = _reach[unbreakable];
                Assert.AreEqual(Out(_start + steps, distance), unbreakable.SlotIndex.Value, "after " + steps + " steps");
                Assert.AreSame(unbreakable, _grid.At(unbreakable.SlotIndex.Value));
            }
        }

        // Unbreakables on the flat line from (3, 3), where the plan costs nothing, so the hinge forms there; the
        // pivot and the start are whatever the planner picked.
        private StandingFormation FormHinge(int count, int swing, bool clockwise = true, Vector2Int[] line = null)
        {
            _settings.Catalog(Gate(count, swing));
            _service.Random01 = () => clockwise ? 0f : 0.9f;
            AddUnbreakables(line ?? Line(count));

            Arrange();

            var hinge = _service.Formations.Single();
            Assert.AreEqual(FormationShape.Hinge, hinge.Shape);
            _pivot = hinge.TurnCentre;
            _start = Enumerable.Range(0, HexCoordinates.Directions).First(d => LineAlong(hinge, d));
            _reach = _unbreakables.ToDictionary(
                u => (IWriteableFormationMember)u, u => HexCoordinates.Distance(_pivot, u.SlotIndex.Value));
            return hinge;
        }

        private void Beat()
        {
            _service.TurnOnTheBeat(Relocate);
        }

        private void Arrange()
        {
            _service.ArrangeOnCycle(Relocate);
        }

        // As the balancer does it: every actor leaves its slot before any lands.
        private void Relocate(IReadOnlyList<SlotMove> moves)
        {
            _relocations += moves.Count;
            foreach (var move in moves)
            {
                _grid.Remove(move.Actor.SlotIndex.Value);
            }

            foreach (var move in moves)
            {
                _grid.Place(move.Actor, null, move.Target);
            }
        }

        private void AddUnbreakables(params Vector2Int[] slots)
        {
            foreach (var slot in slots)
            {
                var unbreakable = new UnbreakableBalloonModel(new BalloonModelConfig());
                _grid.Place(unbreakable, null, slot);
                _unbreakables.Add(unbreakable);
            }
        }

        // An unbreakable placed after the hinge formed, so it stays out of it.
        private void Outsider(Vector2Int slot)
        {
            _grid.Place(new UnbreakableBalloonModel(new BalloonModelConfig()), null, slot);
        }
    }
}
