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
    // A slider is the only template in the catalog (a "Shutter"), standing where its unbreakables already stand: a
    // row of two at (0, 3) and (1, 3), which only slides east on a board that ends at its west edge, or for the
    // diagonal ones a column of two at (2, 2). The planner picks the direction, so every position is read off the
    // formation's Heading.
    [TestFixture]
    public class SliderFormationServiceTests
    {
        private SlotGrid _grid;
        private IUnbreakableFormationSettings _settings;
        private UnbreakableFormationService _service;
        private List<UnbreakableBalloonModel> _unbreakables;
        private List<Vector2Int> _start;
        private int _heading;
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

            var caller = new FakeUnbreakableCaller(_grid);
            caller.ArriveOnCall();

            _service = new UnbreakableFormationService(_grid, balloonsConfig, new ProjectileRegistry(), level, caller)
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
        public void UnbreakablesOnARow_FormASliderAlongIt_SlidingForwardFirst_AndTheBalancerKnowsItMoves()
        {
            var slider = FormRow(2);

            Assert.AreEqual(FormationShape.Slider, slider.Shape);
            Assert.AreEqual(2, slider.MemberList.Count);
            Assert.AreEqual(0, slider.Heading, "east: west would leave the board");
            Assert.IsTrue(slider.Clockwise, "forward first");
            Assert.AreEqual(2, slider.Swing);
            Assert.AreEqual(0, slider.SwingAt);
            Assert.IsTrue(_unbreakables.All(u => u.IsAnchored && u.InFormation.Value));
            Assert.IsTrue(_service.HasTurningFormation, "a slider alone on the board still wants its beat");
        }

        [Test]
        public void ASliderSlidesItsTravelForward_ThenBack_AndSoOn()
        {
            FormRow(2);
            AssertAt(0);

            foreach (var offset in new[] { 1, 2, 1, 0, 1, 2, 1, 0 })
            {
                Beat();

                AssertAt(offset);
            }
        }

        [Test]
        public void ASliderAlongADiagonal_SlidesAlongThatDiagonalAndBack()
        {
            var slider = FormColumn();
            Assert.AreNotEqual(0, _heading % FormationSpinner.Axes, "a diagonal, not along the rows");

            foreach (var offset in new[] { 1, 0, 1, 0 })
            {
                Beat();

                AssertAt(offset);
            }

            Assert.AreEqual(1, slider.Swing);
        }

        [Test]
        public void EveryMemberHeadsTheWayItSlides()
        {
            FormRow(2);
            Assert.IsTrue(_unbreakables.All(u => !u.Walking), "control: nothing walks before the first beat");

            Beat();

            Assert.IsTrue(_unbreakables.All(u => u.Walking));
        }

        [Test]
        public void ABlockedSlider_MidTravel_SlidesBackEarly()
        {
            var slider = FormRow(3);
            Beat();
            Outsider(Along(_start[1], 2));

            Beat();

            AssertAt(0);
            Assert.IsFalse(slider.Clockwise, "it goes on the way that worked");
            Assert.AreEqual(0, slider.SwingAt);
        }

        [Test]
        public void ABlockedSlider_AtTheStartOfItsTravel_MissesTheBeat_ThenSlidesWhenItClears()
        {
            var slider = FormRow(3);
            var relocations = _relocations;
            Outsider(Along(_start[1], 1));

            Beat();

            Assert.AreEqual(relocations, _relocations);
            AssertAt(0);
            Assert.IsTrue(slider.Clockwise);
            Assert.AreEqual(0, slider.SwingAt);

            _grid.Remove(Along(_start[1], 1));
            Beat();

            AssertAt(1);
        }

        [Test]
        public void ABlockedSlider_BothWays_MissesTheBeat()
        {
            var slider = FormRow(3);
            Beat();
            var relocations = _relocations;
            Outsider(Along(_start[1], 2));
            Outsider(_start[0]);

            Beat();

            Assert.AreEqual(relocations, _relocations);
            AssertAt(1);
            Assert.IsTrue(slider.Clockwise);
            Assert.AreEqual(1, slider.SwingAt);
        }

        [Test]
        public void ABalloonInASlidersWay_TradesPlacesWithTheSlide()
        {
            FormRow(2);
            var balloon = new BalloonModel();
            _grid.Place(balloon, null, Along(_start[1], 1));

            Beat();

            AssertAt(1);
            Assert.AreSame(balloon, _grid.At(balloon.SlotIndex.Value));
            Assert.AreEqual(_start[0], balloon.SlotIndex.Value, "the slot the row's tail left");
        }

        [Test]
        public void TheBoardsTurnBackBeat_DoesNotReverseASlider()
        {
            var slider = FormRow(2);
            Arrange();
            Arrange();
            Arrange();

            Assert.IsTrue(slider.Clockwise, "cycle 4 turns rings and spinners round, not a slider");
            Beat();
            AssertAt(1);
        }

        private static Vector2Int Slot(int col, int row)
        {
            return new Vector2Int(col, row);
        }

        private Vector2Int Along(Vector2Int slot, int distance)
        {
            return FormationSpinner.Out(slot, _heading, distance);
        }

        private static FormationTemplate Shutter(int travel, int width, int height, bool diagonally)
        {
            return Template("Shutter", new FormationPart(FormationShape.Slider, width, false, travel, height, diagonally));
        }

        // Every member the number of slots on from where it stood, along the heading.
        private void AssertAt(int offset)
        {
            for (var i = 0; i < _unbreakables.Count; i++)
            {
                Assert.AreEqual(
                    FormationSpinner.Out(_start[i], _heading, offset), _unbreakables[i].SlotIndex.Value,
                    "after " + offset + " slots");
                Assert.AreSame(_unbreakables[i], _grid.At(_unbreakables[i].SlotIndex.Value));
            }
        }

        // Two unbreakables on (0, 3) and (1, 3), where the plan costs nothing, so a row of two forms there.
        private StandingFormation FormRow(int travel)
        {
            _settings.Catalog(Shutter(travel, 2, 1, false));
            AddUnbreakables(Slot(0, 3), Slot(1, 3));
            return Form();
        }

        // Two unbreakables on (2, 2) and (2, 3): a column of two leaning south-east, sliding along a diagonal.
        private StandingFormation FormColumn()
        {
            _settings.Catalog(Shutter(1, 1, 2, true));
            AddUnbreakables(Slot(2, 2), Slot(2, 3));
            return Form();
        }

        private StandingFormation Form()
        {
            Arrange();

            var slider = _service.Formations.Single();
            Assert.AreEqual(FormationShape.Slider, slider.Shape);
            _heading = slider.Heading;
            _start = _unbreakables.Select(u => u.SlotIndex.Value).ToList();
            return slider;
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

        // An unbreakable placed after the slider formed, so it stays out of it.
        private void Outsider(Vector2Int slot)
        {
            _grid.Place(new UnbreakableBalloonModel(new BalloonModelConfig()), null, slot);
        }
    }
}
