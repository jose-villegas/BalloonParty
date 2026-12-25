using System;
using System.Collections.Generic;
using System.Linq;
using BalloonParty.Balloon.Controller;
using BalloonParty.Balloon.Formation;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Type;
using BalloonParty.Balloon.View;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Items;
using BalloonParty.Configuration.Level;
using BalloonParty.Game.Level;
using BalloonParty.Projectile;
using BalloonParty.Projectile.Model;
using BalloonParty.Shared;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Grid;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using static BalloonParty.Tests.Balloon.FormationTestCatalog;

namespace BalloonParty.Tests.Balloon
{
    // Every board here is set up through a catalog of one or two templates and a level that deals them: the service
    // takes every unbreakable on the board into the template it picks, and calls the ones it lacks.
    [TestFixture]
    public class UnbreakableFormationServiceTests
    {
        private SlotGrid _grid;
        private IUnbreakableFormationSettings _settings;
        private UnbreakableFormationService _service;
        private ProjectileRegistry _projectiles;
        private ILevelParameters _levelParameters;
        private IActiveLevelParameters _level;
        private ILevelProgress _progress;
        private FakeUnbreakableCaller _caller;
        private List<UnbreakableBalloonModel> _unbreakables;
        private int _relocations;
        private int _batches;

        [SetUp]
        public void SetUp()
        {
            var gridConfig = Substitute.For<ISlotGridConfig>();
            gridConfig.SlotsSize.Returns(new Vector2Int(7, 8));
            gridConfig.SlotSeparation.Returns(new Vector2(0.5f, 0.85f));
            _grid = new SlotGrid(gridConfig, new BalancePathHolder());

            _settings = Substitute.For<IUnbreakableFormationSettings>();
            _settings.Enabled.Returns(true);
            _settings.ReshapeEveryCycles.Returns(3);
            _settings.BottomClearance.Returns(2);
            _settings.SpotChoices.Returns(1);
            _settings.Catalog();

            var balloonsConfig = Substitute.For<IBalloonsConfiguration>();
            balloonsConfig.UnbreakableFormation.Returns(_settings);

            _levelParameters = Substitute.For<ILevelParameters>();
            _levelParameters.ScheduledScenario.Returns(ScenarioKind.Sky);
            _level = Substitute.For<IActiveLevelParameters>();
            _level.Current.Returns(_levelParameters);
            _level.Level.Returns(1);

            _caller = new FakeUnbreakableCaller(_grid);

            _projectiles = new ProjectileRegistry();
            _progress = Substitute.For<ILevelProgress>();
            _service = new UnbreakableFormationService(_grid, balloonsConfig, _projectiles, _level, _caller, _progress)
            {
                Random01 = () => 0f,
            };
            _service.Start();

            _unbreakables = new List<UnbreakableBalloonModel>();
            _relocations = 0;
            _batches = 0;
        }

        [TearDown]
        public void TearDown()
        {
            _service.Dispose();
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            BalloonParty.Cheats.CheatState.KeepFormations = false;
            BalloonParty.Cheats.CheatState.FormationShapes = FormationShapes.None;
#endif
        }

        [Test]
        public void AReshape_TakesEveryUnbreakableOnTheBoardIntoTheTemplate_AndAnchorsThem()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.AreEqual(1, _service.Formations.Count);
            Assert.AreEqual(FormationShape.Horizontal, _service.CurrentShape);
            Assert.AreEqual(3, _service.Members.Count);
            Assert.IsTrue(_unbreakables.All(u => u.IsAnchored && u.InFormation.Value));
            Assert.IsTrue(_unbreakables.All(u => _grid.At(u.SlotIndex.Value) == u), "every member is on its slot");
            Assert.AreEqual(0, _caller.Calls.Count, "the template needs no more than the board holds");
        }

        [Test]
        public void AReshape_HandsTheBalancerAllItsMovesAsOneBatch()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.AreEqual(1, _batches);
            Assert.Greater(_relocations, 0, "the three had to gather");
        }

        [Test]
        public void ATemplateBiggerThanTheBoard_TakesEveryUnbreakable_AndCallsTheRest()
        {
            var pair = Template("Pair", Part(FormationShape.Horizontal, 2));
            var trio = Template("Trio", Part(FormationShape.Horizontal, 3));
            var five = Template("Five", Part(FormationShape.Horizontal, 5));
            _settings.Catalog(pair, trio, five);
            AddUnbreakables(new Vector2Int(1, 3), new Vector2Int(2, 3), new Vector2Int(3, 3), new Vector2Int(4, 3));

            Arrange();

            Assert.AreEqual(1, _service.Formations.Count, "only the five holds the four: a smaller one would remove some");
            Assert.AreEqual(4, _service.Members.Count);
            Assert.IsTrue(_unbreakables.All(u => u.InFormation.Value && _grid.At(u.SlotIndex.Value) == u));
            Assert.AreEqual(1, _caller.Calls.Count, "the fifth is called");
            Assert.AreEqual(3, _caller.Calls[0].y, "into the row the four stand in");
        }

        [Test]
        public void ATemplateSmallerThanTheBoard_IsNeverPicked_AndNoUnbreakableIsRemoved()
        {
            _settings.Catalog(Template("Pair", Part(FormationShape.Horizontal, 2)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.AreEqual(0, _service.Formations.Count);
            Assert.AreEqual(0, _caller.Calls.Count);
            Assert.IsTrue(_unbreakables.All(u => !u.InFormation.Value && _grid.At(u.SlotIndex.Value) == u));
        }

        [Test]
        public void AnEmptyCatalog_FormsNothing_AndCallsNobody()
        {
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.AreEqual(0, _service.Members.Count);
            Assert.IsNull(_service.CurrentShape);
            Assert.AreEqual(0, _caller.Calls.Count);
            Assert.IsFalse(_unbreakables.Any(u => u.IsAnchored));
        }

        [Test]
        public void AnEmptyBoard_CallsTheTemplatesMembers_AndTheyJoinItsPart()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            _caller.ArriveOnCall();

            Arrange();

            Assert.AreEqual(3, _caller.Calls.Count, "the first reshape fills the first template");
            Assert.AreEqual(1, _service.Formations.Count);
            var formation = _service.Formations[0];
            Assert.AreEqual(3, formation.Members.Count);
            CollectionAssert.AreEquivalent(_caller.Calls, formation.Members.Select(m => m.SlotIndex.Value));
        }

        [Test]
        public void ACalledSlot_AsksTheCaller_AndTheUnbreakableItPlacesThereJoinsThePart()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 3), new Vector2Int(1, 3));
            _caller.ArriveOnCall();

            Arrange();

            Assert.AreEqual(1, _caller.Calls.Count);
            Assert.AreEqual(1, _caller.Arrivals.Count);
            var arrival = _caller.Arrivals[0];
            var formation = _service.Formations[0];
            Assert.AreEqual(_caller.Calls[0], arrival.SlotIndex.Value, "it was placed on the slot called");
            Assert.AreEqual(3, formation.Members.Count);
            Assert.IsTrue(formation.Members.Contains(arrival));
            Assert.IsTrue(arrival.InFormation.Value && arrival.IsAnchored);
            Assert.AreEqual(formation.Id, arrival.FormationId, "it carries the part's id");
            Assert.AreEqual(_unbreakables[0].FormationHeading, arrival.FormationHeading, "and the part's heading");
            Assert.IsFalse(arrival.Walking);
            CollectionAssert.Contains(_service.Members, arrival);
        }

        [Test]
        public void ACalledSlot_NoOneArrivesOn_LeavesThePartStandingWithoutIt()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 3), new Vector2Int(1, 3));

            Arrange();

            Assert.AreEqual(1, _caller.Calls.Count);
            Assert.AreEqual(2, _service.Formations[0].Members.Count);
            Assert.IsTrue(_unbreakables.All(u => u.IsAnchored));
        }

        [Test]
        public void APartWhoseCallsAllGoUnanswered_LeavesNoFormation()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));

            Arrange();

            Assert.AreEqual(3, _caller.Calls.Count);
            Assert.IsEmpty(_service.Formations, "an empty part would stand as a formation of nothing");
        }

        [Test]
        public void ACalledSlotTakenByATough_IsNotTakenIntoThePart()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 3), new Vector2Int(1, 3));
            ToughBalloonModel tough = null;
            _caller.Answer = slot =>
            {
                tough = new ToughBalloonModel(new BalloonModelConfig(BalloonType.Tough, hitsToPop: 1));
                _grid.Place(tough, null, slot);
                return null;
            };

            Arrange();

            Assert.IsNotNull(tough);
            Assert.AreEqual(2, _service.Formations.Single(f => !f.Armoured).Members.Count);
            Assert.IsFalse(_service.Formations.Any(f => f.Members.Contains(tough) && !f.Armoured));
        }

        [Test]
        public void ABalloonOnACalledSlot_IsMovedOffItInTheSameBatch_AndTheSlotIsCalled()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            var spots = new[] { new Vector2Int(0, 0), new Vector2Int(6, 4) };
            FillBoardWithBalloons();
            foreach (var spot in spots)
            {
                _grid.Remove(spot);
            }

            // Two slots no template can use, empty, so the balloons sent off the row have somewhere to go.
            _grid.Remove(new Vector2Int(6, 6));
            _grid.Remove(new Vector2Int(6, 7));
            AddUnbreakables(spots);
            var balloons = AllBalloons();

            Arrange();

            Assert.AreEqual(1, _batches, "the members' moves and the balloons' go together");
            Assert.AreEqual(1, _caller.Calls.Count, "the slot was cleared, so it is called");
            Assert.IsTrue(_grid.IsEmpty(_caller.Calls[0].x, _caller.Calls[0].y));
            Assert.IsTrue(balloons.All(b => _grid.At(b.SlotIndex.Value) == b), "every balloon has a slot of its own");
            Assert.IsTrue(_unbreakables.All(u => _grid.At(u.SlotIndex.Value) == u));
        }

        [Test]
        public void ABalloonOnACalledSlot_WithNowhereToGo_Stays_AndTheSlotCallsNoOne()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            var spots = new[] { new Vector2Int(0, 0), new Vector2Int(6, 4) };
            FillBoardWithBalloons();
            foreach (var spot in spots)
            {
                _grid.Remove(spot);
            }

            AddUnbreakables(spots);
            var balloons = AllBalloons();

            Arrange();

            Assert.AreEqual(0, _caller.Calls.Count, "no slot is free for the balloon, so nothing is called over it");
            Assert.AreEqual(2, _service.Members.Count);
            Assert.IsTrue(balloons.All(b => _grid.At(b.SlotIndex.Value) == b), "none lost, none shared");
        }

        [Test]
        public void OnAnExtraColourLevel_TheTemplateTakesExactlyWhatTheBoardHolds_AndCallsNone()
        {
            _levelParameters.IsExtraColorLevel.Returns(true);
            _settings.Catalog(Template("Row 3", Part(FormationShape.Horizontal, 3)), Template("Row 5", Part(FormationShape.Horizontal, 5)));
            _caller.ArriveOnCall();
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.AreEqual(3, _service.Members.Count);
            Assert.AreEqual(3, _service.Formations[0].Members.Count, "the three, in the row of three");
            Assert.AreEqual(0, _caller.Calls.Count);
        }

        [Test]
        public void OnAnExtraColourLevel_NoTemplateOfExactlyTheBoardsCount_LeavesTheBoardBe()
        {
            _levelParameters.IsExtraColorLevel.Returns(true);
            _settings.Catalog(Template("Row 3", Part(FormationShape.Horizontal, 3)));
            _caller.ArriveOnCall();
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4));

            Arrange();

            Assert.AreEqual(0, _service.Formations.Count);
            Assert.AreEqual(0, _caller.Calls.Count, "a template that would call one is out");
            Assert.IsFalse(_unbreakables.Any(u => u.InFormation.Value));
        }

        [Test]
        public void TheCalls_AreCappedAtTheGridsColumns()
        {
            _settings.Catalog(Template("Two rows of five", Part(FormationShape.Horizontal, 5), Part(FormationShape.Horizontal, 5)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4));

            Arrange();

            Assert.AreEqual(0, _service.Formations.Count, "eight calls, and a line is seven wide");
            Assert.AreEqual(0, _caller.Calls.Count);
        }

        [TestCase(1, nameof(FormationShape.Horizontal))]
        [TestCase(5, nameof(FormationShape.DiagonalDownRight))]
        public void TheLevelNumber_DecidesWhichTemplatesAreDealt(int level, string expectedShape)
        {
            _level.Level.Returns(level);
            var late = new FormationTemplate(
                "Late diagonal", FormationScenarios.Sky, 5, 1f, Part(FormationShape.DiagonalDownRight, 3));
            _settings.Catalog(late, Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.AreEqual(Enum.Parse<FormationShape>(expectedShape), _service.CurrentShape);
        }

        [TestCase(nameof(ScenarioKind.Ground), nameof(FormationShape.DiagonalDownLeft))]
        [TestCase(nameof(ScenarioKind.Sky), nameof(FormationShape.Horizontal))]
        [TestCase(nameof(ScenarioKind.Water), nameof(FormationShape.DiagonalDownRight))]
        public void ALevelOfAScenario_IsDealtOnlyTemplatesOfThatScenario_OnEveryReshape(
            string scenarioName, string expectedShape)
        {
            _settings.ReshapeEveryCycles.Returns(1);
            _levelParameters.ScheduledScenario.Returns(Enum.Parse<ScenarioKind>(scenarioName));
            _settings.Catalog(
                Template("Sky row", FormationScenarios.Sky, 1, Part(FormationShape.Horizontal, 3)),
                Template("Water diagonal", FormationScenarios.Water, 1, Part(FormationShape.DiagonalDownRight, 3)),
                Template("Meadow diagonal", FormationScenarios.Meadow, 1, Part(FormationShape.DiagonalDownLeft, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            var draws = new[] { 0f, 0.3f, 0.6f, 0.99f };
            var draw = 0;
            _service.Random01 = () => draws[draw++ % draws.Length];

            for (var cycle = 0; cycle < 6; cycle++)
            {
                Arrange();

                Assert.AreEqual(Enum.Parse<FormationShape>(expectedShape), _service.CurrentShape, $"cycle {cycle + 1}");
            }
        }

        [Test]
        public void TheLevelsScheduledScenario_DecidesWhichTemplatesAreDealt()
        {
            var meadow = new FormationTemplate(
                "Meadow diagonal", FormationScenarios.Meadow, 1, 1f, Part(FormationShape.DiagonalDownRight, 3));
            _settings.Catalog(Template("Sky row", Part(FormationShape.Horizontal, 3)), meadow);
            _levelParameters.ScheduledScenario.Returns(ScenarioKind.Ground);
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.AreEqual(FormationShape.DiagonalDownRight, _service.CurrentShape);
        }

        [Test]
        public void ATemplate_HoldsUntilTheBoardsNextReshape_ThenAnotherStands()
        {
            _settings.ReshapeEveryCycles.Returns(2);
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)), Template("Diagonal", Part(FormationShape.DiagonalDownRight, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();
            Assert.AreEqual(FormationShape.Horizontal, _service.CurrentShape, "formed on cycle 1");
            var held = _unbreakables.Select(u => u.SlotIndex.Value).ToList();
            var batches = _batches;

            Arrange();
            Assert.AreEqual(FormationShape.Horizontal, _service.CurrentShape, "held through cycle 2");
            Assert.AreEqual(batches, _batches, "nothing moves while the formation holds");
            CollectionAssert.AreEqual(held, _unbreakables.Select(u => u.SlotIndex.Value).ToList());

            Arrange();
            Assert.AreEqual(FormationShape.DiagonalDownRight, _service.CurrentShape, "cycle 3 reshapes, to the other");
            Assert.IsTrue(_unbreakables.All(u => u.IsAnchored));

            Arrange();
            Assert.AreEqual(FormationShape.DiagonalDownRight, _service.CurrentShape, "held through cycle 4");

            Arrange();
            Assert.AreEqual(FormationShape.Horizontal, _service.CurrentShape, "cycle 5 reshapes back");
        }

        [Test]
        public void ATemplateThatMatchesAlone_IsPlannedAgainOnTheNextReshape()
        {
            _settings.ReshapeEveryCycles.Returns(1);
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            Arrange();
            var formation = _service.Formations[0];

            Arrange();

            Assert.AreEqual(1, _service.Formations.Count);
            Assert.AreSame(formation, _service.Formations[0], "the same formation takes the same template up again");
            Assert.AreEqual(3, formation.Members.Count);
            Assert.IsTrue(_unbreakables.All(u => u.IsAnchored));
        }

        // Three on the board; the roll of 0.3 lands on a template of three while the weights are even, and the
        // standing one is left out, so the board would swap between the row and the diagonal for good. Each
        // reshape that leaves it at three pulls harder toward the row of five, which the second reshape takes.
        [TestCase(0f, 3)]
        [TestCase(1f, 5)]
        public void EachReshapeThatLeavesTheBoardNoBigger_PullsTheNextTowardATemplateThatGrowsIt(float bias, int expected)
        {
            _settings.ReshapeEveryCycles.Returns(1);
            _settings.GrowthBias.Returns(bias);
            _settings.Catalog(
                Template("Row 3", Part(FormationShape.Horizontal, 3)),
                Template("Diagonal 3", Part(FormationShape.DiagonalDownRight, 3)),
                Template("Row 5", Part(FormationShape.Horizontal, 5)));
            _service.Random01 = () => 0.3f;
            _caller.ArriveOnCall();
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();
            Assert.AreEqual(3, _service.Members.Count, "control: the first reshape has no pull yet");
            Arrange();

            Assert.AreEqual(expected, _service.Members.Count);
        }

        // Three on the board and a roll of 0.3 again, now on the run's first reshape: with the level's goals not begun
        // it takes the row of three, and with them nearly met the row of five.
        [TestCase(0, 3)]
        [TestCase(9, 5)]
        public void TheLevelsCompletion_PullsAReshapeTowardATemplateThatGrowsTheBoard(int points, int expected)
        {
            _settings.CompletionBias.Returns(1f);
            _settings.Catalog(
                Template("Row 3", Part(FormationShape.Horizontal, 3)),
                Template("Row 5", Part(FormationShape.Horizontal, 5)));
            _service.Random01 = () => 0.3f;
            _caller.ArriveOnCall();
            _levelParameters.AllowedColors.Returns(new[] { "Red" });
            _progress.GetRequiredPoints().Returns(10);
            _progress.GetProgress("Red").Returns(points);
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.AreEqual(expected, _service.Members.Count);
        }

        // At 90% of the level, with a roll that lands on the first template drawn: the first reshape takes a wheel,
        // as none that moves has stood on the level; the second, with one picked, the row rather than the other
        // wheel; and the first on the next level a wheel again rather than the diagonal.
        [Test]
        public void PastTheGuarantee_EachLevelTakesATemplateThatMoves_Once()
        {
            _settings.ReshapeEveryCycles.Returns(1);
            _settings.MovingGuaranteedFrom.Returns(0.8f);
            _settings.Catalog(
                Template("Row 3", Part(FormationShape.Horizontal, 3)),
                Template("Diagonal 3", Part(FormationShape.DiagonalDownRight, 3)),
                Template("Wheel", Part(FormationShape.Spinner, 3)),
                Template("Other wheel", Part(FormationShape.Spinner, 3)));
            _service.Random01 = () => 0f;
            _caller.ArriveOnCall();
            _levelParameters.AllowedColors.Returns(new[] { "Red" });
            _progress.GetRequiredPoints().Returns(10);
            _progress.GetProgress("Red").Returns(9);
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();
            Assert.AreEqual(FormationShape.Spinner, _service.CurrentShape);
            Arrange();
            Assert.AreEqual(FormationShape.Horizontal, _service.CurrentShape);
            _level.Level.Returns(2);
            Arrange();

            Assert.AreEqual(FormationShape.Spinner, _service.CurrentShape);
        }

        // The first reshape takes the diagonal of three; the second, pulled once, the row of five; the third, with
        // its pull spent on that growth, the diagonal of five at even odds (a roll of 0.3 of two), where a pull
        // left over would weigh the row of six three to one and take it.
        [Test]
        public void AReshapeThatGrowsTheBoard_SpendsThePull()
        {
            _settings.ReshapeEveryCycles.Returns(1);
            _settings.GrowthBias.Returns(1f);
            _settings.Catalog(
                Template("Row 3", Part(FormationShape.Horizontal, 3)),
                Template("Diagonal 3", Part(FormationShape.DiagonalDownRight, 3)),
                Template("Row 5", Part(FormationShape.Horizontal, 5)),
                Template("Diagonal 5", Part(FormationShape.DiagonalDownRight, 5)),
                Template("Row 6", Part(FormationShape.Horizontal, 6)));
            _service.Random01 = () => 0.3f;
            _caller.ArriveOnCall();
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            Arrange();
            Arrange();
            Assert.AreEqual(5, _service.Members.Count, "control: the pull took the row of five");

            Arrange();

            Assert.AreEqual(5, _service.Members.Count);
            Assert.AreEqual(FormationShape.DiagonalDownRight, _service.CurrentShape);
        }

        // Two reshapes on an extra-colour level take templates of the board's count, as they must. The next ordinary
        // reshape starts with no pull: an even roll between the row of three and the row of five takes the row.
        [Test]
        public void ReshapesThatCouldNotGrowTheBoard_StoreUpNoPull()
        {
            _settings.ReshapeEveryCycles.Returns(1);
            _settings.GrowthBias.Returns(1f);
            _settings.Catalog(
                Template("Row 3", Part(FormationShape.Horizontal, 3)),
                Template("Diagonal 3", Part(FormationShape.DiagonalDownRight, 3)),
                Template("Row 5", Part(FormationShape.Horizontal, 5)));
            _service.Random01 = () => 0.3f;
            _caller.ArriveOnCall();
            _levelParameters.IsExtraColorLevel.Returns(true);
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            Arrange();
            Arrange();
            Assert.AreEqual(FormationShape.DiagonalDownRight, _service.CurrentShape, "control: the diagonal stands");

            _levelParameters.IsExtraColorLevel.Returns(false);
            Arrange();

            Assert.AreEqual(3, _service.Members.Count);
            Assert.AreEqual(0, _caller.Calls.Count);
        }

        [Test]
        public void ARunReset_ForgetsTheReshapesWithoutGrowth()
        {
            _settings.ReshapeEveryCycles.Returns(1);
            _settings.GrowthBias.Returns(1f);
            _settings.Catalog(
                Template("Row 3", Part(FormationShape.Horizontal, 3)),
                Template("Diagonal 3", Part(FormationShape.DiagonalDownRight, 3)),
                Template("Row 5", Part(FormationShape.Horizontal, 5)));
            _service.Random01 = () => 0.3f;
            _caller.ArriveOnCall();
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            Arrange();

            _service.ResetRun(1);
            Arrange();

            Assert.AreEqual(3, _service.Members.Count, "the run's first reshape again: no pull");
        }

        [Test]
        public void FreeUnbreakables_WaitForTheBoardsReshape_ThenTheNextTemplateTakesThemAll()
        {
            _settings.Catalog(Template("Row 3", Part(FormationShape.Horizontal, 3)), Template("Row 5", Part(FormationShape.Horizontal, 5)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            Arrange();
            Assert.AreEqual(3, _service.Members.Count, "control: the row of three, the one that holds the three");

            var arrivals = new[] { AddUnbreakable(new Vector2Int(1, 4)), AddUnbreakable(new Vector2Int(5, 0)) };
            Arrange();
            Arrange();

            Assert.IsFalse(arrivals.Any(u => u.InFormation.Value), "no forming between reshapes");
            Assert.AreEqual(3, _service.Members.Count);

            Arrange();

            Assert.AreEqual(5, _service.Members.Count, "cycle 4 reshapes: the three-row no longer holds them");
            Assert.IsTrue(_unbreakables.All(u => u.IsAnchored && u.InFormation.Value));
            Assert.IsTrue(arrivals.All(u => _grid.At(u.SlotIndex.Value) == u));
        }

        [Test]
        public void TwoParts_TakeTheStandingFormationsInOrder_KeepingTheirIds_AndALaterTemplateReleasesTheSpare()
        {
            var twoPairs = Template("Two pairs", Part(FormationShape.Horizontal, 2), Part(FormationShape.Horizontal, 2));
            _settings.Catalog(twoPairs, Template("Row", Part(FormationShape.Horizontal, 4)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 0), new Vector2Int(0, 5), new Vector2Int(6, 5));
            Arrange();
            Assert.AreEqual(2, _service.Formations.Count, "control: a pair each");
            var first = _service.Formations[0];
            var firstId = first.Id;
            Assert.AreNotEqual(firstId, _service.Formations[1].Id);

            Arrange();
            Arrange();
            Arrange();

            Assert.AreEqual(1, _service.Formations.Count, "the row took the pairs' place");
            Assert.AreSame(first, _service.Formations[0]);
            Assert.AreEqual(firstId, first.Id, "the first part keeps its formation's id");
            Assert.AreEqual(4, first.Members.Count);
            Assert.IsTrue(_unbreakables.All(u => u.FormationId == firstId && u.IsAnchored));
        }

        [Test]
        public void MembersOfOneFormation_ShareItsId_AndTwoFormationsDiffer()
        {
            _settings.Catalog(Template("Two pairs", Part(FormationShape.Horizontal, 2), Part(FormationShape.Horizontal, 2)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 0), new Vector2Int(0, 5), new Vector2Int(6, 5));

            Arrange();

            var first = _service.Formations[0];
            var second = _service.Formations[1];
            Assert.AreNotEqual(0, first.Id);
            Assert.AreNotEqual(first.Id, second.Id);
            Assert.IsTrue(first.Members.All(m => m.FormationId == first.Id));
            Assert.IsTrue(second.Members.All(m => m.FormationId == second.Id));
            Assert.IsEmpty(first.Members.Intersect(second.Members), "no member in two formations");
        }

        [TestCase(0)]
        [TestCase(5)]
        public void EachWallOfAJoinedTunnel_IsOneOutline_WhileItsTubesStayAFormationEach(int called)
        {
            _settings.Catalog(Template("Bent tube", Part(FormationShape.Tube, 2),
                new FormationPart(FormationShape.SlantedTube, 1, joined: true)));
            _caller.ArriveOnCall();
            AddUnbreakables(Enumerable.Range(0, 8 - called).Select(i => new Vector2Int(i % 7, i / 7)).ToArray());

            Arrange();

            Assert.AreEqual(called, _caller.Calls.Count, "control: where the members came from");
            Assert.AreEqual(2, _service.Formations.Count);
            var members = _service.Formations.SelectMany(f => f.Members).ToList();
            Assert.AreEqual(8, members.Count);
            Assert.AreEqual(2, members.Select(m => m.FormationId).Distinct().Count());
            Assert.AreEqual(2, members.Select(m => m.OutlineId).Distinct().Count(), "a wall each");
            foreach (var wall in members.GroupBy(m => m.OutlineId))
            {
                Assert.AreEqual(2, wall.Select(m => m.FormationId).Distinct().Count(), "it runs through both tubes");
            }

            foreach (var member in members)
            {
                foreach (var next in members.Where(m =>
                             HexCoordinates.Distance(m.SlotIndex.Value, member.SlotIndex.Value) == 1))
                {
                    Assert.AreEqual(member.OutlineId, next.OutlineId, "neighbours along a wall glow as one");
                }
            }
        }

        [Test]
        public void TwoTubesThatAreNotJoined_ShareNoOutline()
        {
            _settings.Catalog(Template("Twin tubes", Part(FormationShape.Tube, 2), Part(FormationShape.Tube, 2)));
            AddUnbreakables(Enumerable.Range(0, 8).Select(i => new Vector2Int(i % 7, i / 7)).ToArray());

            Arrange();

            Assert.AreEqual(2, _service.Formations.Count);
            var outlines = _service.Formations.Select(f => f.Members.Select(m => m.OutlineId).Distinct().ToList()).ToList();
            Assert.IsTrue(outlines.All(o => o.Count == 2), "two walls each");
            Assert.IsEmpty(outlines[0].Intersect(outlines[1]));
        }

        [Test]
        public void MembersThatLeaveATunnelForARow_GlowInTheRowsOutline()
        {
            _settings.Catalog(Template("Tube", Part(FormationShape.Tube, 2)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 0), new Vector2Int(0, 5), new Vector2Int(6, 5));
            Arrange();
            Assert.AreEqual(2, _unbreakables.Select(u => u.OutlineId).Distinct().Count(), "control: two walls");

            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 4)));
            Arrange();
            Arrange();
            Arrange();

            Assert.AreEqual(FormationShape.Horizontal, _service.CurrentShape, "control: the row stands");
            Assert.IsTrue(_unbreakables.All(u => u.OutlineId == _service.Formations[0].Id));
        }

        [Test]
        public void ABalloonOnAFormationSlot_GoesToASlotAMemberLeft()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            FillBoardWithBalloons();
            var spots = new[] { new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5) };
            foreach (var spot in spots)
            {
                _grid.Remove(spot);
            }

            AddUnbreakables(spots);
            var balloons = AllBalloons();

            Arrange();

            Assert.AreEqual(FormationShape.Horizontal, _service.CurrentShape, "a full board doesn't keep them apart");
            Assert.IsTrue(_unbreakables.All(u => _grid.At(u.SlotIndex.Value) == u));
            Assert.IsTrue(balloons.All(b => _grid.At(b.SlotIndex.Value) == b), "every balloon has a slot of its own");
            Assert.AreEqual(_grid.Columns * _grid.Rows, balloons.Count + _unbreakables.Count, "none lost");
        }

        [Test]
        public void EveryMember_SharesTheFormationsHeading()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            var expected = (Vector2)(_grid.IndexToWorldPosition(new Vector2Int(1, 0))
                - _grid.IndexToWorldPosition(Vector2Int.zero));
            Assert.IsTrue(_unbreakables.All(u => Vector2.Angle(u.FormationHeading, expected) < 0.01f),
                "a horizontal formation runs along its row");
        }

        [TestCase(nameof(FormationShape.DiagonalDownRight))]
        [TestCase(nameof(FormationShape.DiagonalDownLeft))]
        public void ADiagonalFormation_HeadsDownTheDiagonal(string shapeName)
        {
            var shape = Enum.Parse<FormationShape>(shapeName);
            _settings.Catalog(Template("Diagonal", Part(shape, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.AreEqual(shape, _service.CurrentShape);
            var heading = _unbreakables[0].FormationHeading;
            Assert.AreEqual(shape == FormationShape.DiagonalDownRight, heading.x > 0f, "the heading leans the diagonal's way");
            var down = _grid.IndexToWorldPosition(new Vector2Int(0, 1)).y
                < _grid.IndexToWorldPosition(Vector2Int.zero).y;
            Assert.AreEqual(down, heading.y < 0f, "the heading follows the rows downward");
            Assert.IsTrue(_unbreakables.All(u => u.FormationHeading == heading));
        }

        [Test]
        public void AnItemCover_HeadsUpAtTheItem()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 6)));
            PlaceHost(new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(1, 5), new Vector2Int(2, 5), new Vector2Int(4, 5),
                new Vector2Int(5, 5), new Vector2Int(6, 5));

            Arrange();

            Assert.IsTrue(_unbreakables.All(u => u.FormationHeading == Vector2.up));
        }

        [Test]
        public void LosingAMember_KeepsTheRestStanding_UntilTheNextReshape_AndTheSmallerTemplateKeepsTheFormation()
        {
            _settings.Catalog(Template("Row 4", Part(FormationShape.Horizontal, 4)), Template("Row 3", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(
                new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5), new Vector2Int(5, 0));
            Arrange();
            var formation = _service.Formations[0];
            var id = formation.Id;
            var popped = _unbreakables[0];

            _grid.Remove(popped.SlotIndex.Value);

            Assert.AreEqual(3, _service.Members.Count, "no break-up: the three stand on");
            Assert.IsFalse(popped.IsAnchored);
            Assert.IsTrue(_unbreakables.Skip(1).All(u => u.IsAnchored && u.InFormation.Value));

            Arrange();
            Arrange();
            Assert.AreSame(formation, _service.Formations.Single(), "held until the next reshape");
            Assert.AreEqual(3, formation.Members.Count);

            Arrange();

            Assert.AreEqual(1, _service.Formations.Count);
            Assert.AreEqual(id, _service.Formations[0].Id, "the reshape takes them into the template with the same formation");
            Assert.AreEqual(3, _service.Formations[0].Members.Count);
            Assert.IsTrue(_unbreakables.Skip(1).All(u => u.IsAnchored));
        }

        [Test]
        public void ALosingFormationLeftWithNoMember_IsReleased_AndTheOtherStands()
        {
            _settings.Catalog(Template("Two pairs", Part(FormationShape.Horizontal, 2), Part(FormationShape.Horizontal, 2)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 0), new Vector2Int(0, 5), new Vector2Int(6, 5));
            Arrange();
            var broken = _service.Formations[0];
            var standing = _service.Formations[1];
            var lost = broken.Members.Cast<UnbreakableBalloonModel>().ToList();

            _grid.Remove(lost[0].SlotIndex.Value);

            Assert.AreEqual(2, _service.Formations.Count, "one member left: the formation stands");

            _grid.Remove(lost[1].SlotIndex.Value);

            Assert.AreEqual(1, _service.Formations.Count);
            Assert.AreSame(standing, _service.Formations[0]);
            Assert.IsTrue(standing.Members.Cast<UnbreakableBalloonModel>().All(m => m.IsAnchored));
            Assert.AreEqual(2, _service.Members.Count);
        }

        [Test]
        public void ANewcomerDuringAHold_StaysFreeUntilTheNextChange()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            Arrange();
            var newcomer = AddUnbreakable(new Vector2Int(6, 0));

            Arrange();

            Assert.IsFalse(newcomer.IsAnchored);
            Assert.AreEqual(3, _service.Members.Count);
        }

        [Test]
        public void ItemCover_WithAnItemOnTheBoard_CoversIt()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 6)));
            PlaceHost(new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(1, 5), new Vector2Int(2, 5), new Vector2Int(4, 5),
                new Vector2Int(5, 5), new Vector2Int(6, 5));

            Arrange();

            Assert.AreEqual(FormationShape.ItemCover, _service.CurrentShape);
            Assert.IsTrue(_unbreakables.All(u => HexCoordinates.Distance(u.SlotIndex.Value, new Vector2Int(3, 2)) == 1),
                "all six around the item");
        }

        [Test]
        public void ItemCover_WithThreeUnbreakables_CoversTheItemFromBelow()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var item = new Vector2Int(3, 2);
            PlaceHost(item, ItemType.Snipe);
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));

            Arrange();

            Assert.AreEqual(FormationShape.ItemCover, _service.CurrentShape);
            Assert.IsTrue(_unbreakables.All(u => u.IsAnchored));
            Assert.IsTrue(_unbreakables.All(u => HexCoordinates.Distance(u.SlotIndex.Value, item) == 1));
            var slots = _unbreakables.Select(u => u.SlotIndex.Value).ToList();
            CollectionAssert.Contains(slots, HexCoordinates.Step(item, 1));
            CollectionAssert.Contains(slots, HexCoordinates.Step(item, 2));
        }

        [Test]
        public void ItemCover_WithAnItemItDoesNotShield_FormsNothing()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            PlaceHost(new Vector2Int(3, 2), ItemType.Laser);
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));

            Arrange();

            Assert.IsNull(_service.CurrentShape, "no host, so the cover finds no spot and no template fits");
            Assert.IsFalse(_unbreakables.Any(u => u.IsAnchored));
        }

        [Test]
        public void ACoverTemplate_WithAnItemItDoesNotShield_LeavesTheNextTemplateToStand()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)), Template("Row", Part(FormationShape.Horizontal, 3)));
            PlaceHost(new Vector2Int(3, 2), ItemType.Laser);
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.AreEqual(FormationShape.Horizontal, _service.CurrentShape, "the cover was set aside: it didn't fit");
        }

        [Test]
        public void AnItemCover_RecordsTheBalloonItStandsRound_WithItsFormationAndItsSlotsCentre()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var slot = new Vector2Int(3, 2);
            var host = PlaceHost(slot);
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));

            Arrange();

            Assert.AreEqual(1, _service.CoveredHosts.Count);
            var covered = _service.CoveredHosts[0];
            Assert.AreSame(host, covered.Actor);
            Assert.AreEqual(_service.Formations[0].Id, covered.FormationId);
            Assert.AreEqual(_unbreakables[0].FormationId, covered.FormationId, "the id its members carry");
            Assert.AreEqual((Vector2)_grid.IndexToWorldPosition(slot), covered.Centre);
        }

        [Test]
        public void ItemCover_WithAGiftBalloonOnTheBoard_CoversIt_AndItIsTheHost()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var slot = new Vector2Int(3, 2);
            var gift = new GoldenBalloonModel(new BalloonModelConfig(BalloonType.Golden, scoreValue: 0));
            _grid.Place(gift, null, slot);
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));

            Arrange();

            Assert.AreEqual(FormationShape.ItemCover, _service.CurrentShape);
            Assert.IsTrue(_unbreakables.All(u => HexCoordinates.Distance(u.SlotIndex.Value, slot) == 1));
            Assert.AreEqual(1, _service.CoveredHosts.Count);
            Assert.AreSame(gift, _service.CoveredHosts[0].Actor);
        }

        [Test]
        public void AFormationOfAnotherShape_CoversNoBalloon()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            PlaceHost(new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.IsNotNull(_service.CurrentShape);
            Assert.AreEqual(0, _service.CoveredHosts.Count);
        }

        [Test]
        public void ACover_HoldsItsBalloonThroughItsHold_AndFreesItWhenItChangesShape()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)), Template("Row", Part(FormationShape.Horizontal, 3)));
            var host = PlaceHost(new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();
            Assert.AreEqual(FormationShape.ItemCover, _service.CurrentShape);
            Assert.IsTrue(host.IsAnchored, "held from the cycle the cover is planned");

            Arrange();
            Arrange();
            Assert.AreEqual(1, _service.CoveredHosts.Count, "still covered while the cover holds");
            Assert.IsTrue(host.IsAnchored);

            Arrange();

            Assert.AreEqual(FormationShape.Horizontal, _service.CurrentShape);
            Assert.AreEqual(0, _service.CoveredHosts.Count);
            Assert.IsFalse(host.IsAnchored, "a line holds no balloon");
        }

        // The balance runs right after the arrangement, while the members are still on their way: a balloon held
        // only once they had landed would have floated up out of an open cover by then.
        [Test]
        public void TheCoveredBalloon_IsHeldBeforeAnyMemberSetsOff()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var host = PlaceHost(new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            var heldWhenTheMembersMoved = false;

            _service.ArrangeOnCycle(moves =>
            {
                heldWhenTheMembersMoved = host.IsAnchored;
                Relocate(moves);
            });

            Assert.AreEqual(3, _relocations, "the three had to travel");
            Assert.IsTrue(heldWhenTheMembersMoved);
        }

        // The picture the owner asked for: the members stand in the slots right beside the balloon and it stays
        // between them. Three leave both slots above it open, which is where the balance would send it.
        [Test]
        public void AThreeMemberCover_KeepsItsBalloonBetweenItsMembers_ThroughABalancePass()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var slot = new Vector2Int(3, 2);
            var host = PlaceHost(slot);
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();
            var query = new GridBalanceQuery(_grid);
            Assert.IsTrue(query.IsUnbalanced(slot.x, slot.y), "it has room above to rise into");
            var moves = new List<BalanceMove>();

            new BalancePlanner(_grid, query).Plan(new Dictionary<IWriteableDynamicSlotActor, int>(), moves);

            Assert.AreEqual(0, moves.Count);
            Assert.AreSame(host, _grid.At(slot));
            Assert.IsTrue(_unbreakables.All(u => HexCoordinates.Distance(u.SlotIndex.Value, slot) == 1),
                "all three touch it");
            Assert.AreEqual(1, _service.CoveredHosts.Count);
        }

        // With no other template to change to, the cover is planned again where it stands: the same balloon, the
        // same formation, so the ring a view keeps over it carries on, and it is held again at once.
        [Test]
        public void ACoverPlannedAgainRoundTheSameBalloon_KeepsIt_AndKeepsHoldingIt()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var host = PlaceHost(new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();
            var formation = _service.CoveredHosts[0].FormationId;

            Arrange();
            Arrange();
            Arrange();

            Assert.AreEqual(FormationShape.ItemCover, _service.CurrentShape);
            Assert.AreEqual(1, _service.CoveredHosts.Count);
            Assert.AreSame(host, _service.CoveredHosts[0].Actor);
            Assert.AreEqual(formation, _service.CoveredHosts[0].FormationId);
            Assert.IsTrue(host.IsAnchored);
        }

        // The hold runs out and no template fits (the level moved to a scenario the cover isn't dealt in): the
        // balloon is let go before the plan is tried, and held again once it failed. The list the glow reads must
        // list it, or its ring is gone from a balloon the cover still stands round.
        [Test]
        public void ACoverWhoseHoldRunsOutWithNoTemplateThatFits_StaysHeld_AndKeepsItsRing()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var host = PlaceHost(new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();
            var sources = new FormationGlowSources();
            var rings = new FormationGlowHosts();
            rings.Sync(_service.CoveredHosts, sources);
            Assert.AreEqual(1, sources.All.Count, "the covered balloon has its ring source");
            var formation = _service.Formations[0];
            _levelParameters.ScheduledScenario.Returns(ScenarioKind.Ground);

            Arrange();
            Arrange();
            Arrange();
            rings.Sync(_service.CoveredHosts, sources);

            Assert.AreSame(formation, _service.Formations.Single(), "every formation holds");
            Assert.AreEqual(1, _service.CoveredHosts.Count);
            Assert.AreSame(host, _service.CoveredHosts[0].Actor);
            Assert.AreEqual(1, sources.All.Count, "its ring source is still there");
            Assert.IsTrue(host.IsAnchored);
        }

        // The balloon outlives its cover here: it is still on the board, and must be free to move again.
        [Test]
        public void ACoverLeftWithNoMember_FreesItsBalloon()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var slot = new Vector2Int(3, 2);
            var host = PlaceHost(slot);
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();

            foreach (var member in _unbreakables.ToList())
            {
                _grid.Remove(member.SlotIndex.Value);
            }

            Assert.IsNull(_service.CurrentShape, "the cover is let go with its last member");
            Assert.AreEqual(0, _service.CoveredHosts.Count);
            Assert.AreSame(host, _grid.At(slot));
            Assert.IsFalse(host.IsAnchored);
        }

        [Test]
        public void ACoverLosingAMember_ButStillStanding_KeepsHoldingItsBalloon()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 6)));
            var host = PlaceHost(new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(1, 5), new Vector2Int(2, 5), new Vector2Int(4, 5),
                new Vector2Int(5, 5), new Vector2Int(6, 5));
            Arrange();

            _grid.Remove(_unbreakables[0].SlotIndex.Value);

            Assert.AreEqual(FormationShape.ItemCover, _service.CurrentShape);
            Assert.AreEqual(1, _service.CoveredHosts.Count);
            Assert.AreSame(host, _service.CoveredHosts[0].Actor);
            Assert.IsTrue(host.IsAnchored);
        }

        [Test]
        public void ACoverLosingMembersDownToOne_StillHoldsItsBalloon()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var host = PlaceHost(new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();

            _grid.Remove(_unbreakables[0].SlotIndex.Value);
            _grid.Remove(_unbreakables[1].SlotIndex.Value);

            Assert.AreEqual(1, _service.Members.Count, "no break-up below a minimum: the last one stands");
            Assert.AreEqual(1, _service.CoveredHosts.Count);
            Assert.IsTrue(host.IsAnchored);
        }

        [Test]
        public void TheCoveredBalloonPopped_IsLetGo_AndTheCoverStandsOn()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var slot = new Vector2Int(3, 2);
            var host = PlaceHost(slot);
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();

            _grid.Remove(slot);

            Assert.AreEqual(0, _service.CoveredHosts.Count);
            Assert.IsFalse(host.HeldByCover);
            Assert.AreEqual(FormationShape.ItemCover, _service.CurrentShape, "the cover stays until its next change");
            Assert.IsTrue(_unbreakables.All(u => u.IsAnchored));
        }

        // Nothing that balances the board moves a held balloon, but something may still take it off its slot on
        // purpose. It is then out of its cover and free, and whatever lands on the slot is not what was covered.
        [Test]
        public void TheCoveredBalloonTakenOffItsSlot_IsLetGoAndFree_AndTheBalloonTakingItsPlaceIsNotCovered()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var slot = new Vector2Int(3, 2);
            var host = PlaceHost(slot);
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();
            var above = HexCoordinates.Step(slot, 5);
            Assert.IsTrue(_grid.IsEmpty(above.x, above.y), "three leave the slots above open");

            _grid.Remove(slot);
            _grid.Place(host, null, above);
            Assert.AreEqual(0, _service.CoveredHosts.Count);
            Assert.IsFalse(host.IsAnchored);

            var newcomer = new BalloonModel();
            _grid.Place(newcomer, null, slot);
            Assert.AreEqual(0, _service.CoveredHosts.Count);
            Assert.IsFalse(newcomer.IsAnchored);
            Assert.AreEqual(FormationShape.ItemCover, _service.CurrentShape);
        }

        // The level's ascent, a nuke's blast and a run's clearing take every balloon off the board, held or not,
        // in whatever order they come to them.
        [TestCase(true)]
        [TestCase(false)]
        public void TheBoardCleared_LeavesNoBalloonHeld_WhicheverGoesFirst(bool theCoveredBalloonFirst)
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var slot = new Vector2Int(3, 2);
            var host = PlaceHost(slot);
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();
            var members = _unbreakables.Select(u => u.SlotIndex.Value).ToList();

            if (theCoveredBalloonFirst)
            {
                _grid.Remove(slot);
            }

            foreach (var member in members)
            {
                _grid.Remove(member);
            }

            if (!theCoveredBalloonFirst)
            {
                _grid.Remove(slot);
            }

            Assert.IsFalse(host.HeldByCover);
            Assert.AreEqual(0, _service.CoveredHosts.Count);
            Assert.AreEqual(0, _service.Formations.Count);
        }

        // The snake would trade places with any other balloon ahead of it. The covered one is held, so the snake
        // turns aside, as it does at a formation's member.
        [Test]
        public void ASnake_TurnsAsideFromTheCoveredBalloon_RatherThanWalkThroughIt()
        {
            // One template, the snake planned first from the row it already stands in (heading east, Random01 0),
            // the three left over covering the bomb ahead of its head.
            _settings.Catalog(Template("Snake and cover", Part(FormationShape.Snake, 3), Part(FormationShape.ItemCover, 3)));
            AddUnbreakables(new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2));
            var head = new Vector2Int(2, 2);
            var slot = HexCoordinates.Step(head, 0);
            var host = PlaceHost(slot);
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();
            var snake = _service.Formations.Single(f => f.Shape == FormationShape.Snake);
            Assert.AreEqual(head, snake.Members[0].SlotIndex.Value, "control: heading east from row 2");
            Assert.AreEqual(1, _service.CoveredHosts.Count, "the free three cover the bomb ahead of the snake");

            _service.StepSnakes(Relocate);

            Assert.AreSame(host, _grid.At(slot), "the covered balloon stays where it is");
            Assert.AreEqual(1, _service.CoveredHosts.Count);
            Assert.AreNotEqual(slot, snake.Members[0].SlotIndex.Value);
            Assert.AreEqual(1, HexCoordinates.Distance(head, snake.Members[0].SlotIndex.Value), "it stepped, aside");
        }

        // Every move the service makes through another balloon asks this one question: a snake's step, a gap
        // closing, the toughs falling in, a formation's slot.
        [Test]
        public void ABalloonACoverHolds_IsNoBalloonToTradePlacesWith_UntilItIsLetGo()
        {
            var balloon = new BalloonModel();
            Assert.IsTrue(SnakeWalk.CanPassThrough(balloon), "control: a free balloon trades places");

            balloon.SetHeldByCover(true);
            Assert.IsFalse(SnakeWalk.CanPassThrough(balloon));

            balloon.SetHeldByCover(false);
            Assert.IsTrue(SnakeWalk.CanPassThrough(balloon));
        }

        [Test]
        public void ResetRun_FreesTheCoveredBalloon()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var host = PlaceHost(new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();

            _service.ResetRun(1);

            Assert.AreEqual(0, _service.CoveredHosts.Count);
            Assert.IsFalse(host.IsAnchored);
        }

        [Test]
        public void FormationsSwitchedOff_FreeTheCoveredBalloon()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var host = PlaceHost(new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));
            Arrange();
            _settings.Enabled.Returns(false);

            Arrange();

            Assert.AreEqual(0, _service.CoveredHosts.Count);
            Assert.IsFalse(host.IsAnchored);
        }

        // Covered as a gift is, a nuke is held before anyone has armed it.
        [Test]
        public void ACoveredNuke_IsHeldUnarmed_AndFreeAgainWhenItsCoverEnds()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            var nuke = new NukeBalloonModel(new BalloonModelConfig(BalloonType.Nuke, scoreValue: 0, hitsToPop: 3));
            _grid.Place(nuke, null, new Vector2Int(3, 2));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(6, 5));

            Arrange();
            Assert.IsFalse(nuke.Armed.Value);
            Assert.IsTrue(nuke.IsAnchored);

            _service.ResetRun(1);
            Assert.IsFalse(nuke.IsAnchored);
        }

        [Test]
        public void NoTemplateFits_NobodyIsAnchored()
        {
            _settings.Catalog(Template("Cover", Part(FormationShape.ItemCover, 3)));
            AddUnbreakables(new Vector2Int(0, 5), new Vector2Int(6, 5), new Vector2Int(5, 0));

            Arrange();

            Assert.IsNull(_service.CurrentShape);
            Assert.IsFalse(_unbreakables.Any(u => u.IsAnchored));
            Assert.AreEqual(0, _batches, "nothing to carry out");
        }

        [Test]
        public void WhenNoTemplateFitsAtALaterReshape_EveryFormationHolds()
        {
            _settings.ReshapeEveryCycles.Returns(1);
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            Arrange();
            var formation = _service.Formations[0];
            var slots = _unbreakables.Select(u => u.SlotIndex.Value).ToList();
            var batches = _batches;
            _levelParameters.ScheduledScenario.Returns(ScenarioKind.Water);
            _settings.Catalog(new FormationTemplate("Meadow only", FormationScenarios.Meadow, 1, 1f, Part(FormationShape.Horizontal, 3)));

            Arrange();
            Arrange();

            Assert.AreSame(formation, _service.Formations.Single());
            Assert.AreEqual(batches, _batches, "nothing moved");
            CollectionAssert.AreEqual(slots, _unbreakables.Select(u => u.SlotIndex.Value).ToList());
            Assert.IsTrue(_unbreakables.All(u => u.IsAnchored && u.InFormation.Value));
        }

        [Test]
        public void AFormationWithAMemberAwaitingADischarge_SkipsTheReshape_UntilItIsDischarged()
        {
            _settings.ReshapeEveryCycles.Returns(1);
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)), Template("Diagonal", Part(FormationShape.DiagonalDownRight, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            Arrange();
            var formation = _service.Formations[0];
            var shape = formation.Shape;
            var slots = _unbreakables.Select(u => u.SlotIndex.Value).ToList();
            var batches = _batches;
            var shot = Plow(_unbreakables[0]);

            Arrange();

            Assert.AreEqual(shape, formation.Shape);
            Assert.AreEqual(batches, _batches);
            CollectionAssert.AreEqual(slots, _unbreakables.Select(u => u.SlotIndex.Value).ToList(), "nothing moved");

            shot.Flight.PendingPierceHits.Clear();
            Arrange();

            Assert.AreNotEqual(shape, _service.CurrentShape, "it changes on the cycle after the discharge");
        }

        [Test]
        public void Disabled_NeverForms()
        {
            _settings.Enabled.Returns(false);
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));

            Arrange();

            Assert.AreEqual(0, _service.Members.Count);
            Assert.AreEqual(0, _caller.Calls.Count);
        }

        [Test]
        public void ResetRun_ReleasesTheFormation_AndTheNextRunsFirstCycleReshapes()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            Arrange();

            _service.ResetRun(1);

            Assert.AreEqual(0, _service.Members.Count);
            Assert.IsFalse(_unbreakables.Any(u => u.IsAnchored));

            Arrange();

            Assert.AreEqual(3, _service.Members.Count, "cycle 1 of the new run, not cycle 2 of the old");
        }

#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
        [Test]
        public void TheFormationShapesCheat_KeepsTheCatalogToTemplatesOfThoseShapes_OnAnyLevel()
        {
            var late = new FormationTemplate(
                "Late diagonal", FormationScenarios.Sky, 50, 1f, Part(FormationShape.DiagonalDownRight, 3));
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)), late);
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            BalloonParty.Cheats.CheatState.FormationShapes = FormationShapes.DiagonalDownRight;

            Arrange();

            Assert.AreEqual(FormationShape.DiagonalDownRight, _service.CurrentShape, "level 1, but the cheat asks for it");
        }

        [Test]
        public void TheKeepFormationsCheat_ReshapesOnAnyCycleWhileAnUnbreakableIsFree_AndCallsNone()
        {
            _settings.Catalog(Template("Row 3", Part(FormationShape.Horizontal, 3)), Template("Row 4", Part(FormationShape.Horizontal, 4)));
            BalloonParty.Cheats.CheatState.KeepFormations = true;
            AddUnbreakables(new Vector2Int(0, 0), new Vector2Int(6, 4), new Vector2Int(3, 5));
            Arrange();
            Assert.AreEqual(3, _service.Members.Count, "control: cycle 1, a row of three");
            AddUnbreakable(new Vector2Int(6, 0));

            Arrange();

            Assert.AreEqual(4, _service.Members.Count, "cycle 2 isn't on the reshape cycle, but one is free");
            Assert.AreEqual(0, _caller.Calls.Count);
            var batches = _batches;

            Arrange();

            Assert.AreEqual(batches, _batches, "none free: the formation stands");
        }
#endif

        [Test]
        public void ASnake_FormsAsALine_LedFromOneEnd()
        {
            // No snake walks yet: the westmost unbreakable leads (Random01 0 sends it east) and the others line up
            // behind it, west of it.
            _settings.Catalog(Template("Snake", Part(FormationShape.Snake, 3)));
            AddUnbreakables(new Vector2Int(2, 0), new Vector2Int(4, 0), new Vector2Int(5, 0));

            Arrange();

            Assert.AreEqual(FormationShape.Snake, _service.CurrentShape);
            var snake = _service.Formations[0];
            Assert.AreEqual(0, snake.Heading, "Random01 0 sends it east");
            Assert.AreEqual(new Vector2Int(2, 0), snake.Members[0].SlotIndex.Value, "the westmost leads, where it stood");
            var columns = snake.Members.Select(m => m.SlotIndex.Value.x).ToList();
            CollectionAssert.AreEqual(columns.OrderByDescending(x => x).ToList(), columns, "led by its eastmost");
        }

        [Test]
        public void ASnakeStep_MovesTheHeadOn_AndEachMemberIntoTheSlotAhead()
        {
            var snake = FormSnake();
            var before = snake.Members.Select(m => m.SlotIndex.Value).ToList();

            _service.StepSnakes(Relocate);

            var after = snake.Members.Select(m => m.SlotIndex.Value).ToList();
            Assert.AreEqual(HexCoordinates.Step(before[0], 0), after[0], "the head steps east");
            for (var i = 1; i < after.Count; i++)
            {
                Assert.AreEqual(before[i - 1], after[i], "each member takes the slot the one ahead left");
            }

            Assert.IsTrue(snake.Members.All(m => m.Walking && m.InFormation.Value && m is IBalanceAnchor { IsAnchored: true }));
        }

        [Test]
        public void ASnake_AtTheEdge_TurnsTheGentlestWayOpen()
        {
            var snake = FormSnake();
            for (var i = 0; i < 6 && snake.Members[0].SlotIndex.Value.x < _grid.Columns - 1; i++)
            {
                _service.StepSnakes(Relocate);
            }

            var head = snake.Members[0].SlotIndex.Value;
            _service.StepSnakes(Relocate);

            Assert.AreEqual(1, snake.Heading, "east is off the board: it turns right, south-east");
            Assert.AreEqual(HexCoordinates.Step(head, 1), snake.Members[0].SlotIndex.Value);
        }

        [Test]
        public void ASnake_WalksThroughABalloonInItsWay_WhichGoesRoundToTheTail()
        {
            // Every tick is a step: a balloon ahead trades places with the head rather than stop the snake.
            var snake = FormSnake();
            var ahead = HexCoordinates.Step(snake.Members[0].SlotIndex.Value, 0);
            var tailWas = snake.Members[snake.Members.Count - 1].SlotIndex.Value;
            var balloon = new BalloonModel();
            _grid.Place(balloon, null, ahead);

            _service.StepSnakes(Relocate);

            Assert.AreEqual(ahead, snake.Members[0].SlotIndex.Value, "the head steps on east, through the balloon");
            Assert.AreEqual(tailWas, balloon.SlotIndex.Value, "which takes the slot the tail left");
            Assert.AreSame(balloon, _grid.At(tailWas));
        }

        [Test]
        public void ASnakePlowedInTheMiddle_SplitsThere_TheMembersAheadWalkOn()
        {
            var snake = FormSnake();
            var members = snake.Members.ToList();
            var before = members.Select(m => m.SlotIndex.Value).ToList();
            Plow(members[1]);

            _service.StepSnakes(Relocate);

            Assert.AreEqual(HexCoordinates.Step(before[0], 0), members[0].SlotIndex.Value, "the head walks on");
            Assert.AreEqual(before[1], members[1].SlotIndex.Value, "the plowed one stays where it was struck");
            Assert.AreEqual(before[2], members[2].SlotIndex.Value, "and the one behind it waits for the discharge");
        }

        [Test]
        public void ASnakeWithItsHeadPlowed_WalksOnTailFirst()
        {
            var snake = FormSnake();
            var members = snake.Members.ToList();
            var before = members.Select(m => m.SlotIndex.Value).ToList();
            Plow(members[0]);

            _service.StepSnakes(Relocate);

            Assert.AreSame(members[2], snake.Members[0], "the tail leads");
            Assert.AreEqual(1, HexCoordinates.Distance(before[2], members[2].SlotIndex.Value), "and took a step");
            Assert.AreEqual(before[2], members[1].SlotIndex.Value, "the middle one follows it");
            Assert.AreEqual(before[0], members[0].SlotIndex.Value, "the plowed head stays");
        }

        [Test]
        public void ASnakeDischarged_WalksWhole_Again()
        {
            var snake = FormSnake();
            var members = snake.Members.ToList();
            var shot = Plow(members[1]);
            _service.StepSnakes(Relocate);
            shot.Flight.PendingPierceHits.Clear();
            var before = members.Select(m => m.SlotIndex.Value).ToList();

            _service.StepSnakes(Relocate);

            Assert.AreEqual(before[0], members[1].SlotIndex.Value, "the one that held takes the slot ahead");
            Assert.AreEqual(before[1], members[2].SlotIndex.Value);
        }

        [Test]
        public void ASnake_BoxedIn_TurnsRoundAndItsTailLeads()
        {
            // Toughs, which a snake never trades places with, box the head in.
            var snake = FormSnake();
            var head = snake.Members[0];
            var tail = snake.Members[snake.Members.Count - 1];
            for (var direction = 0; direction < HexCoordinates.Directions; direction++)
            {
                var slot = HexCoordinates.Step(head.SlotIndex.Value, direction);
                if (_grid.InBounds(slot) && _grid.IsEmpty(slot.x, slot.y))
                {
                    _grid.Place(new ToughBalloonModel(new BalloonModelConfig(BalloonType.Tough, hitsToPop: 1)), null,
                        slot);
                }
            }

            var tailWas = tail.SlotIndex.Value;
            _service.StepSnakes(Relocate);

            Assert.AreSame(tail, snake.Members[0], "the tail leads now");
            Assert.AreEqual(1, HexCoordinates.Distance(tailWas, tail.SlotIndex.Value), "and took a step");
        }

        [Test]
        public void ASnake_NeverStepsWhereItWouldWallTheBoard()
        {
            // The snake holds row 2's west end. East of it stand three roamers, and one more sits above its tail:
            // stepping east, the head would link them all from wall to wall, so it turns south-east instead.
            var snake = FormSnake();
            Outsider(new Vector2Int(0, 1));
            Outsider(new Vector2Int(4, 2));
            Outsider(new Vector2Int(5, 2));
            Outsider(new Vector2Int(6, 2));
            var head = snake.Members[0].SlotIndex.Value;

            _service.StepSnakes(Relocate);

            Assert.AreEqual(1, snake.Heading);
            Assert.AreEqual(HexCoordinates.Step(head, 1), snake.Members[0].SlotIndex.Value);
        }

        [Test]
        public void ASnakeMemberPopped_TheOneBehindClosesTheGap()
        {
            var snake = FormSnake(4);
            var middle = snake.Members[1];
            var gap = middle.SlotIndex.Value;
            _grid.Remove(gap);
            var headWas = snake.Members[0].SlotIndex.Value;

            _service.StepSnakes(Relocate);

            Assert.AreEqual(3, snake.Members.Count);
            Assert.AreEqual(headWas, snake.Members[1].SlotIndex.Value, "the member behind the gap follows the head");
        }

        [Test]
        public void AnUnbreakableSnake_WalksOnTheBeat()
        {
            _settings.BeatSeconds.Returns(1.7f);
            Assert.IsFalse(_service.HasUnbreakableSnake, "no snake, no clock");

            FormSnake();

            Assert.IsTrue(_service.HasUnbreakableSnake);
            Assert.IsFalse(_service.HasToughSnake);
            Assert.AreEqual(1.7f, _service.BeatSeconds);
        }

        [Test]
        public void ASnakeMember_LeavingItsFormation_StopsWalking()
        {
            var snake = FormSnake();
            _service.StepSnakes(Relocate);
            var member = (UnbreakableBalloonModel)snake.Members[0];

            _service.ResetRun(1);

            Assert.IsFalse(member.Walking);
        }

        [Test]
        public void ASnakeJustArranged_WaitsForTheNextBeat_InTheBalanceThatFormedIt()
        {
            var snake = FormSnake();
            var formed = snake.Members.Select(m => m.SlotIndex.Value).ToList();

            _service.StepSnakes(Relocate, afterArranging: true);

            CollectionAssert.AreEqual(formed, snake.Members.Select(m => m.SlotIndex.Value).ToList());

            _service.StepSnakes(Relocate);

            CollectionAssert.AreNotEqual(formed, snake.Members.Select(m => m.SlotIndex.Value).ToList());
        }

        [Test]
        public void ASnake_ChangingToAnotherShape_StopsWalking()
        {
            var snake = FormSnake(3, Template("Row", Part(FormationShape.Horizontal, 3)));
            _service.StepSnakes(Relocate);
            for (var wave = 0; wave < 3; wave++)
            {
                Arrange();
            }

            Assert.AreEqual(FormationShape.Horizontal, _service.CurrentShape);
            Assert.IsTrue(_unbreakables.All(u => u.InFormation.Value && !u.Walking));
        }

        [Test]
        public void ASnakeWithACalledMemberStillRising_TakesNoStep_UntilItLands()
        {
            _settings.Catalog(Template("Snake", Part(FormationShape.Snake, 3)));
            AddUnbreakables(new Vector2Int(2, 2), new Vector2Int(3, 2));
            _caller.ArriveOnCall(stable: false);
            Arrange();
            var snake = _service.Formations[0];
            Assert.AreEqual(3, snake.Members.Count, "control: the called member is the snake's");
            var rising = _caller.Arrivals[0];
            var relocations = _relocations;

            _service.StepSnakes(Relocate);

            Assert.AreEqual(relocations, _relocations, "the snake waits for its last member");

            rising.IsStable.Value = true;
            _service.StepSnakes(Relocate);

            Assert.Greater(_relocations, relocations, "landed: the snake walks");
        }

        [Test]
        public void ACalledSnakeMember_IsOrderedHeadToTail_WithTheRest()
        {
            _settings.Catalog(Template("Snake", Part(FormationShape.Snake, 3)));
            AddUnbreakables(new Vector2Int(2, 2), new Vector2Int(3, 2));
            _caller.ArriveOnCall();

            Arrange();

            var columns = _service.Formations[0].Members.Select(m => m.SlotIndex.Value.x).ToList();
            CollectionAssert.AreEqual(columns.OrderByDescending(x => x).ToList(), columns, "led by its eastmost");
        }

        [Test]
        public void ACalledSnakeMemberPoppedWhileRising_LeavesTheSnake_AndItWalksOnWithoutIt()
        {
            _settings.Catalog(Template("Snake", Part(FormationShape.Snake, 3)));
            AddUnbreakables(new Vector2Int(2, 2), new Vector2Int(3, 2));
            _caller.ArriveOnCall(stable: false);
            Arrange();
            var snake = _service.Formations[0];
            var rising = _caller.Arrivals[0];
            var relocations = _relocations;
            _service.StepSnakes(Relocate);
            Assert.AreEqual(relocations, _relocations, "control: held back while it rises");

            _grid.Remove(rising.SlotIndex.Value);

            Assert.AreEqual(2, snake.Members.Count);
            Assert.IsFalse(rising.InFormation.Value);
            CollectionAssert.DoesNotContain(_service.Members, rising);

            _service.StepSnakes(Relocate);

            Assert.Greater(_relocations, relocations, "nothing left to wait for: the snake walks");
        }

        [Test]
        public void ACalledMemberPoppedWhileRising_LeavesThePartStandingWithTheRest()
        {
            _settings.Catalog(Template("Row", Part(FormationShape.Horizontal, 3)));
            AddUnbreakables(new Vector2Int(0, 3), new Vector2Int(1, 3));
            _caller.ArriveOnCall(stable: false);
            Arrange();
            var rising = _caller.Arrivals[0];

            _grid.Remove(rising.SlotIndex.Value);

            Assert.AreEqual(1, _service.Formations.Count);
            Assert.AreEqual(2, _service.Formations[0].Members.Count);
            Assert.AreEqual(2, _service.Members.Count);
            Assert.IsTrue(_unbreakables.All(u => u.IsAnchored && u.InFormation.Value));
        }

        // Every move's target is empty or left in the same batch. The balloons on the first pair's target and on
        // the second pair's slot go to the two empty slots no template uses. The first pair forms at (1, 5) and (2, 5), so the unbreakable on (3, 5) steps west, and the second
        // pair, with no one left to take it, calls (3, 5) and (4, 5): the slot the member leaves is a called one,
        // which no balloon can be sent to.
        [Test]
        public void AMemberStandingOnACalledSlot_AssignedElsewhere_LeavesNoTwoActorsOnASlot_OnAnOtherwiseFullBoard()
        {
            _settings.Catalog(Template("Two pairs", Part(FormationShape.Horizontal, 2), Part(FormationShape.Horizontal, 2)));
            FillBoardWithBalloons();
            var standing = new[] { new Vector2Int(1, 5), new Vector2Int(3, 5) };
            foreach (var slot in standing)
            {
                _grid.Remove(slot);
            }

            _grid.Remove(new Vector2Int(6, 6));
            _grid.Remove(new Vector2Int(6, 7));
            AddUnbreakables(standing);
            _caller.ArriveOnCall();
            var balloons = AllBalloons();
            var mover = _unbreakables[1];

            Arrange();

            Assert.AreEqual(2, _service.Formations.Count, "control: two pairs");
            Assert.AreEqual(new Vector2Int(2, 5), mover.SlotIndex.Value, "control: the one on (3, 5) is assigned west");
            CollectionAssert.AreEquivalent(
                new[] { new Vector2Int(3, 5), new Vector2Int(4, 5) }, _caller.Calls, "control: and (3, 5) is called");
            Assert.AreEqual(1, _batches);
            Assert.IsTrue(balloons.All(b => _grid.At(b.SlotIndex.Value) == b), "no balloon shares a slot");
            Assert.IsTrue(_unbreakables.All(u => _grid.At(u.SlotIndex.Value) == u));
            Assert.IsTrue(_caller.Arrivals.All(a => _grid.At(a.SlotIndex.Value) == a));
            Assert.AreEqual(
                _grid.Columns * _grid.Rows, balloons.Count + _unbreakables.Count + _caller.Arrivals.Count,
                "none lost: the board is full");
        }

        // On the meadow a snakes-only template is dealt out of the snakes walking (plan_formation_catalog, section 7):
        // each part goes on as a snake, so a reshape moves as few members as it can.
        [Test]
        public void AWalkingSnake_ReshapedOnTheMeadow_KeepsItsIdAndMembers_AndStepsInTheSameBalance()
        {
            var snake = FormMeadowSnakes(
                MeadowTemplate(Part(FormationShape.Snake, 3)),
                new Vector2Int(2, 2), new Vector2Int(3, 2),
                new Vector2Int(4, 2)).Single();
            _service.StepSnakes(Relocate);
            var id = snake.Id;
            var members = snake.Members.ToList();
            var slots = members.Select(m => m.SlotIndex.Value).ToList();
            var relocations = _relocations;
            Assert.IsTrue(_unbreakables.All(u => u.Walking), "control: walking before the reshape");

            Arrange();

            Assert.AreSame(snake, _service.Formations.Single());
            Assert.AreEqual(id, snake.Id, "it keeps its id");
            CollectionAssert.AreEqual(members, snake.Members, "and its members, head to tail");
            CollectionAssert.AreEqual(slots, snake.Members.Select(m => m.SlotIndex.Value).ToList(), "where they stand");
            Assert.AreEqual(relocations, _relocations, "no one moved");
            Assert.AreEqual(0, _caller.Calls.Count);
            Assert.IsTrue(_unbreakables.All(u => u.Walking && u.InFormation.Value), "still walking");
            Assert.IsTrue(members.All(m => m.FormationId == id));

            _service.StepSnakes(Relocate, afterArranging: true);

            Assert.AreEqual(HexCoordinates.Step(slots[0], 0), snake.Members[0].SlotIndex.Value,
                "it steps in the balance that reshaped it, as it was heading");
        }

        [Test]
        public void ASnakeDealtALongerPart_CallsTheMembersItLacks_BehindItsTail_InTheOrderCalled()
        {
            var snake = FormMeadowSnakes(
                MeadowTemplate(Part(FormationShape.Snake, 3)),
                new Vector2Int(2, 2), new Vector2Int(3, 2),
                new Vector2Int(4, 2)).Single();
            var members = snake.Members.ToList();
            _settings.Catalog(MeadowTemplate(Part(FormationShape.Snake, 5)));
            _caller.ArriveOnCall(stable: false);

            Arrange();

            Assert.AreSame(snake, _service.Formations.Single());
            Assert.AreEqual(2, _caller.Calls.Count);
            Assert.AreEqual(5, snake.Members.Count);
            CollectionAssert.AreEqual(members, snake.Members.Take(3), "the members it had keep their places");
            CollectionAssert.AreEqual(_caller.Arrivals, snake.Members.Skip(3), "the called come on behind, in call order");
            CollectionAssert.AreEqual(_caller.Calls, snake.Members.Skip(3).Select(m => m.SlotIndex.Value));
            Assert.IsTrue(_caller.Arrivals.All(a => !a.Walking && a.InFormation.Value));
            var relocations = _relocations;

            _service.StepSnakes(Relocate);

            Assert.AreEqual(relocations, _relocations, "the snake waits for the last to rise");
        }

        [Test]
        public void AMemberDealtToAnotherSnake_Glides_AndItsSnakeWaitsForItToLand_ThenWalks()
        {
            var two = FormMeadowSnakes(
                MeadowTemplate(Part(FormationShape.Snake, 2), Part(FormationShape.Snake, 2)),
                new Vector2Int(2, 1), new Vector2Int(4, 1),
                new Vector2Int(2, 4), new Vector2Int(4, 4));
            _service.StepSnakes(Relocate);
            var keeper = two.OrderBy(f => f.Id).First();
            var other = two.OrderBy(f => f.Id).Last();
            var keepers = keeper.Members.ToList();
            var gliders = other.Members.ToList();
            _settings.Catalog(MeadowTemplate(Part(FormationShape.Snake, 4)));

            Arrange();

            Assert.AreSame(keeper, _service.Formations.Single(), "the lower id of the two goes on");
            CollectionAssert.AreEqual(keepers.Concat(gliders), keeper.Members, "the other's, head first, behind its tail");
            Assert.IsTrue(keepers.All(m => ((UnbreakableBalloonModel)m).Walking), "the ones that stayed walk on");
            Assert.IsTrue(gliders.All(m => !((UnbreakableBalloonModel)m).Walking), "the ones that moved glide");
            Assert.IsTrue(gliders.All(m => m.FormationId == keeper.Id));
            foreach (var glider in gliders)
            {
                ((UnbreakableBalloonModel)glider).IsStable.Value = false;
            }

            var relocations = _relocations;
            _service.StepSnakes(Relocate);

            Assert.AreEqual(relocations, _relocations, "the snake takes no step till they land");

            foreach (var glider in gliders)
            {
                ((UnbreakableBalloonModel)glider).IsStable.Value = true;
            }

            _service.StepSnakes(Relocate);

            Assert.Greater(_relocations, relocations, "landed: it walks");
            Assert.IsTrue(keeper.Members.All(m => ((UnbreakableBalloonModel)m).Walking));
        }

        [Test]
        public void ACutTail_BecomesASnakeOfItsOwn_HeadingTheOtherWay_WhereItStands()
        {
            var snake = FormMeadowSnakes(MeadowTemplate(Part(FormationShape.Snake, 4)), new Vector2Int(3, 2), new Vector2Int(4, 2),
                new Vector2Int(5, 2), new Vector2Int(6, 2)).Single();
            _service.StepSnakes(Relocate);
            var members = snake.Members.ToList();
            var slots = members.Select(m => m.SlotIndex.Value).ToList();
            _settings.Catalog(MeadowTemplate(Part(FormationShape.Snake, 2), Part(FormationShape.Snake, 2)));
            var relocations = _relocations;

            Arrange();

            Assert.AreEqual(2, _service.Formations.Count);
            Assert.AreSame(snake, _service.Formations[0], "the first part goes on as the snake");
            CollectionAssert.AreEqual(members.Take(2), snake.Members);
            Assert.AreEqual(0, snake.Heading);
            var cut = _service.Formations[1];
            Assert.AreNotEqual(snake.Id, cut.Id);
            Assert.AreEqual(3, cut.Heading, "it heads west, its old tail leading");
            CollectionAssert.AreEqual(members.Skip(2).Reverse(), cut.Members);
            Assert.IsTrue(cut.Members.All(m => m.FormationId == cut.Id));
            Assert.AreEqual(relocations, _relocations, "no one moved");
            Assert.IsTrue(_unbreakables.All(u => u.Walking), "all still walking");
            var tail = members[3];

            _service.StepSnakes(Relocate, afterArranging: true);

            Assert.AreEqual(HexCoordinates.Step(slots[0], 0), members[0].SlotIndex.Value, "the snake steps on");
            Assert.AreEqual(slots[3], tail.SlotIndex.Value, "the cut tail waits for the next beat");

            _service.StepSnakes(Relocate);

            Assert.AreEqual(HexCoordinates.Step(slots[3], 3), tail.SlotIndex.Value, "then it walks west, tail first");
        }

        [Test]
        public void APartNoSnakeIsLeftFor_IsLaidAsARow_AndCalledWhole()
        {
            var snake = FormMeadowSnakes(
                MeadowTemplate(Part(FormationShape.Snake, 3)),
                new Vector2Int(2, 2), new Vector2Int(3, 2),
                new Vector2Int(4, 2)).Single();
            _settings.Catalog(MeadowTemplate(Part(FormationShape.Snake, 3), Part(FormationShape.Snake, 2)));
            _caller.ArriveOnCall();

            Arrange();

            Assert.AreEqual(2, _service.Formations.Count);
            Assert.AreSame(snake, _service.Formations[0]);
            Assert.AreEqual(3, snake.Members.Count, "the snake holds what it had");
            var row = _service.Formations[1];
            Assert.AreEqual(2, _caller.Calls.Count, "both of the row are called");
            CollectionAssert.AreEquivalent(_caller.Arrivals, row.Members);
            Assert.IsTrue(row.Members.All(m => m.FormationId == row.Id));
            Assert.AreEqual(1, HexCoordinates.Distance(row.Members[0].SlotIndex.Value, row.Members[1].SlotIndex.Value),
                "in a line");
            var columns = row.Members.Select(m => m.SlotIndex.Value.x).ToList();
            CollectionAssert.AreEqual(columns.OrderByDescending(x => x).ToList(), columns, "led by its eastmost, as a row is");
        }

        [Test]
        public void ASnakeOfTheMeadow_WithAMemberPoppedBetweenReshapes_IsDealtWhatIsLeft()
        {
            var snake = FormMeadowSnakes(
                MeadowTemplate(Part(FormationShape.Snake, 4)),
                new Vector2Int(3, 2), new Vector2Int(4, 2),
                new Vector2Int(5, 2), new Vector2Int(6, 2)).Single();
            var id = snake.Id;
            var middle = snake.Members[1];
            _grid.Remove(middle.SlotIndex.Value);
            _settings.Catalog(MeadowTemplate(Part(FormationShape.Snake, 3)));
            _caller.ArriveOnCall();

            Arrange();

            Assert.AreSame(snake, _service.Formations.Single());
            Assert.AreEqual(id, snake.Id);
            Assert.AreEqual(3, snake.Members.Count);
            Assert.AreEqual(0, _caller.Calls.Count, "the three it has are the three it needs");
            CollectionAssert.DoesNotContain(snake.Members, middle);
        }

        // A snakes-only meadow template of the given parts, the one on the level's catalog.
        private static FormationTemplate MeadowTemplate(params FormationPart[] parts)
        {
            return new FormationTemplate("Meadow snakes", FormationScenarios.Meadow, 1, 1f, parts);
        }

        // The meadow's first reshape: unbreakables on the slots, the template dealt from them, every cycle a reshape.
        private IReadOnlyList<StandingFormation> FormMeadowSnakes(FormationTemplate template, params Vector2Int[] slots)
        {
            _settings.ReshapeEveryCycles.Returns(1);
            _levelParameters.ScheduledScenario.Returns(ScenarioKind.Ground);
            _settings.Catalog(template);
            AddUnbreakables(slots);
            Arrange();
            Assert.IsTrue(_service.Formations.All(f => f.Shape == FormationShape.Snake));
            return _service.Formations.ToList();
        }

        // A snake of count along row 2 from the west edge, heading east (Random01 is 0). An even row, so at the
        // east edge the south-east slot is still on the board. Other templates may stand beside it in the catalog.
        // The westmost of the unbreakables leads, so they stand with it at the head's column and the rest east of
        // it: the snake lines up behind it, and they glide to their slots.
        private StandingFormation FormSnake(int count = 3, params FormationTemplate[] others)
        {
            _settings.Catalog(new[] { Template("Snake", Part(FormationShape.Snake, count)) }.Concat(others).ToArray());
            for (var i = 0; i < count; i++)
            {
                AddUnbreakable(new Vector2Int(count - 1 + i, 2));
            }

            Arrange();
            Assert.AreEqual(FormationShape.Snake, _service.CurrentShape);
            return _service.Formations[0];
        }

        // A shot in flight that plowed through member and holds it for its discharge.
        private ProjectileModel Plow(object member)
        {
            var shot = new ProjectileModel { IsFree = true };
            _projectiles.Load(shot, null);
            _projectiles.Launch(shot);
            shot.Flight.PendingPierceHits.Add(new PendingPierceHit((IBalloonModel)member, Vector3.zero));
            return shot;
        }

        private void FillBoardWithBalloons()
        {
            for (var col = 0; col < _grid.Columns; col++)
            {
                for (var row = 0; row < _grid.Rows; row++)
                {
                    _grid.Place(new BalloonModel(), null, new Vector2Int(col, row));
                }
            }
        }

        private List<BalloonModel> AllBalloons()
        {
            var balloons = new List<BalloonModel>();
            for (var col = 0; col < _grid.Columns; col++)
            {
                for (var row = 0; row < _grid.Rows; row++)
                {
                    if (!_grid.IsEmpty(col, row) && _grid.At(new Vector2Int(col, row)) is BalloonModel balloon)
                    {
                        balloons.Add(balloon);
                    }
                }
            }

            return balloons;
        }

        private void Arrange()
        {
            _service.ArrangeOnCycle(Relocate);
        }

        // As the balancer does it: every actor leaves its slot before any lands.
        private void Relocate(IReadOnlyList<SlotMove> moves)
        {
            _batches++;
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

        // A balloon carrying an item a cover shields.
        private BalloonModel PlaceHost(Vector2Int slot, ItemType item = ItemType.Bomb)
        {
            var host = new BalloonModel();
            host.Item.Value = item;
            _grid.Place(host, null, slot);
            return host;
        }

        private void AddUnbreakables(params Vector2Int[] slots)
        {
            foreach (var slot in slots)
            {
                AddUnbreakable(slot);
            }
        }

        // An unbreakable placed after the formations arranged, so it stays out of them.
        private UnbreakableBalloonModel Outsider(Vector2Int slot)
        {
            var unbreakable = new UnbreakableBalloonModel(new BalloonModelConfig());
            _grid.Place(unbreakable, null, slot);
            return unbreakable;
        }

        private UnbreakableBalloonModel AddUnbreakable(Vector2Int slot)
        {
            var unbreakable = new UnbreakableBalloonModel(new BalloonModelConfig());
            _grid.Place(unbreakable, null, slot);
            _unbreakables.Add(unbreakable);
            return unbreakable;
        }
    }
}
