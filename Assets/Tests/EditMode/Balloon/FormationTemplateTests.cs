using System.Collections.Generic;
using System.Linq;
using BalloonParty.Balloon.Formation;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Items;
using BalloonParty.Configuration.Level;
using BalloonParty.Shared;
using BalloonParty.Slots.Grid;
using NSubstitute;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static BalloonParty.Tests.Balloon.FormationTestCatalog;

namespace BalloonParty.Tests.Balloon
{
    [TestFixture]
    public class FormationTemplateTests
    {
        private const string ConfigPath = "Assets/Configuration/BalloonsConfiguration.asset";
        private const string GridConfigPath = "Assets/Configuration/SlotGridConfig.asset";

        // The most unbreakables the catalog's largest template stands.
        private const int MostOnTheBoard = 14;

        // Unbreakables come only from the catalog, and the owner shows all of it from the first level they stand on.
        private const int FirstLevelWithUnbreakables = 5;

        // Water opens on a formation worth seeing: none of its templates is a small one.
        private const int FewestOnWater = 5;

        // On the 11-row board of SetUp, with two rows kept clear (four for a line across the board).
        private const int LastRowOfTheBoard = 8;
        private const int LastFlatRowOfTheBoard = 6;

        private SlotGrid _grid;
        private IUnbreakableFormationSettings _settings;
        private FormationPlanner _planner;
        private TemplateLayout _layout;
        private List<IWriteableFormationMember> _members;
        private List<FormationAssignment> _assignments;
        private List<Vector2Int> _called;

        [SetUp]
        public void SetUp()
        {
            _settings = Substitute.For<IUnbreakableFormationSettings>();
            _settings.BottomClearance.Returns(2);
            _settings.HorizontalBottomClearance.Returns(4);
            _settings.SpotChoices.Returns(1);
            _planner = new FormationPlanner();
            _layout = new TemplateLayout();
            _members = new List<IWriteableFormationMember>();
            _assignments = new List<FormationAssignment>();
            _called = new List<Vector2Int>();
            BuildGrid(7, 11);
        }

        [Test]
        public void Tube_LaysTwoRowsOfItsLength_WithOneFreeRowBetween()
        {
            AddMembers(new Vector2Int(0, 6), new Vector2Int(1, 6), new Vector2Int(2, 6), new Vector2Int(4, 6),
                new Vector2Int(5, 6), new Vector2Int(6, 6));

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Tube, 3)));

            var rows = Slots().GroupBy(s => s.y).OrderBy(g => g.Key).ToList();
            Assert.AreEqual(2, rows.Count, "two rows");
            Assert.AreEqual(rows[0].Key + 2, rows[1].Key, "one free row between");
            Assert.IsTrue(rows.All(r => r.Count() == 3), "each as long as the tube");
            CollectionAssert.AreEquivalent(rows[0].Select(s => s.x), rows[1].Select(s => s.x), "one over the other");
            Assert.AreEqual(3, rows[0].Max(s => s.x) - rows[0].Min(s => s.x) + 1, "each row unbroken");
        }

        [TestCase(0)]
        [TestCase(1)]
        public void SlantedTube_LaysTwoParallelDiagonals_OneLineApart(int pick)
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0),
                new Vector2Int(4, 0), new Vector2Int(5, 0));
            _settings.SpotChoices.Returns(8);

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.SlantedTube, 3), _ => pick));

            var slots = Slots();
            var lines = SplitIntoLines(slots);
            Assert.AreEqual(2, lines.Count, "two lines");
            foreach (var line in lines)
            {
                var ordered = line.OrderBy(s => s.y).ToList();
                var right = HexCoordinates.DiagonalDown(ordered[0], true) == ordered[1];
                for (var i = 1; i < ordered.Count; i++)
                {
                    Assert.AreEqual(HexCoordinates.DiagonalDown(ordered[i - 1], right), ordered[i], "a diagonal");
                }
            }

            foreach (var slot in lines[0])
            {
                Assert.AreEqual(2, lines[1].Min(other => HexCoordinates.Distance(slot, other)),
                    "the other line is two steps across");
            }
        }

        [Test]
        public void Tube_NeedsItsMiddleLineOpen()
        {
            // Outsiders (unbreakables not in the plan) fill row 1: a tube on rows 0 and 2 would have them in its
            // middle, and one on rows 1 and 3 would stand on them. Rows 2 and 4 are left, the lowest a level tube
            // may take on this board.
            BuildGrid(3, 9);
            FillRowWithOutsiders(1);
            AddMembers(new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 6),
                new Vector2Int(1, 6), new Vector2Int(2, 6));

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Tube, 3)));

            CollectionAssert.AreEquivalent(new[] { 2, 4 }, Slots().Select(s => s.y).Distinct());
        }

        [Test]
        public void Part_CallsTheSlotsItsUnbreakablesCannotFill()
        {
            AddMembers(new Vector2Int(2, 3), new Vector2Int(4, 3));

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Ring, 4)));

            Assert.AreEqual(2, _assignments.Count, "both unbreakables take a slot");
            Assert.AreEqual(2, _called.Count, "the rest are called");
            Assert.AreEqual(4, Slots().Distinct().Count());
            var centre = _planner.TurnCentre.Value;
            Assert.IsTrue(Slots().All(s => HexCoordinates.Distance(s, centre) == 1), "all round the centre");
        }

        [Test]
        public void Part_TakesNoSlotAnEarlierPartHolds()
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0));
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Horizontal, 3)));
            var first = Slots();

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Horizontal, 3), free: new List<IWriteableFormationMember>()));

            CollectionAssert.IsEmpty(first.Intersect(Slots()));
            Assert.AreEqual(3, _called.Count, "nothing left free: all three called");
        }

        [TestCase(1, 1)]
        [TestCase(3, 3)]
        [TestCase(6, 6)]
        [TestCase(9, 6)]
        [TestCase(0, 1)]
        [TestCase(-2, 1)]
        public void HingePart_KeepsItsSwingToOneThroughSix(int swing, int expected)
        {
            Assert.AreEqual(expected, new FormationPart(FormationShape.Hinge, 3, false, swing).Swing);
        }

        [Test]
        public void HingePart_NeverTakesTheSlotsItsSwingSweeps_FromTheNextPart()
        {
            var none = new List<IWriteableFormationMember>();
            var hinge = new FormationPart(FormationShape.Hinge, 3, false, 3);
            Assert.IsTrue(PlanPart(hinge, free: none));
            var slots = _planner.LastSlots.ToList();
            var start = HexCoordinates.DirectionBetween(slots[0], slots[1]);
            var swept = new List<Vector2Int>();
            FormationHinge.Sweep(slots[0], start, hinge.Swing, 3, swept);
            CollectionAssert.IsSubsetOf(swept, _layout.Kept, "the layout keeps the whole arc clear");

            foreach (var next in new[]
                     {
                         new FormationPart(FormationShape.Horizontal, 5),
                         new FormationPart(FormationShape.DiagonalDownRight, 4),
                         new FormationPart(FormationShape.Hinge, 3, false, 3),
                     })
            {
                Assert.IsTrue(PlanPart(next, free: none), next.Shape.ToString());

                var theirs = _planner.LastSlots.ToList();
                CollectionAssert.IsEmpty(theirs.Intersect(slots.Concat(swept)), next.Shape + " keeps out of the arc");
                if (next.Shape == FormationShape.Hinge)
                {
                    var other = new List<Vector2Int>();
                    FormationHinge.Sweep(theirs[0], HexCoordinates.DirectionBetween(theirs[0], theirs[1]), 3, 3, other);
                    CollectionAssert.IsEmpty(other.Intersect(slots.Concat(swept)), "and its own arc keeps out of the first's");
                }

                _layout = new TemplateLayout();
                Assert.IsTrue(PlanPart(hinge, free: none));
            }
        }

        [Test]
        public void TwoSpinners_NeverSweepTheSameSlots()
        {
            AddMembers(new Vector2Int(3, 2), new Vector2Int(2, 2), new Vector2Int(4, 2));
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Spinner, 3)));
            var firstCentre = _planner.TurnCentre.Value;

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Spinner, 3), free: new List<IWriteableFormationMember>()));

            Assert.GreaterOrEqual(HexCoordinates.Distance(firstCentre, _planner.TurnCentre.Value), 3,
                "each turns through every slot beside its centre");
        }

        [Test]
        public void RowAfterARing_KeepsOutOfTheRingsSweep()
        {
            AddMembers(new Vector2Int(3, 3), new Vector2Int(2, 2), new Vector2Int(4, 2), new Vector2Int(3, 4));
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Ring, 4)));
            var centre = _planner.TurnCentre.Value;

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Horizontal, 3), free: new List<IWriteableFormationMember>()));

            Assert.IsTrue(Slots().All(s => HexCoordinates.Distance(s, centre) > 1));
        }

        [Test]
        public void JoinedTube_OfTheOtherShape_BendsWithItsOuterCornerClosed()
        {
            var none = new List<IWriteableFormationMember>();
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Tube, 2), free: none));
            var first = _planner.LastSlots.ToList();

            var bent = new FormationPart(FormationShape.SlantedTube, 2, joined: true);
            Assert.IsTrue(PlanPart(bent, free: none));
            var second = _planner.LastSlots.ToList();

            Assert.AreEqual(bent.Members + FormationPart.BendMembers, second.Count, "its two lines and the corner");
            CollectionAssert.IsEmpty(first.Intersect(second));
            AssertOneSealedTunnel(first, second, 2);
        }

        [Test]
        public void JoinedTube_WithNoTubeBeforeIt_DoesNotFit()
        {
            Assert.IsFalse(PlanPart(new FormationPart(FormationShape.Tube, 2, joined: true),
                free: new List<IWriteableFormationMember>()));
        }

        [TestCase((int)FormationShape.Spinner, 4)]
        [TestCase((int)FormationShape.Ring, 6)]
        [TestCase((int)FormationShape.ItemCover, 2)]
        public void Part_OfACountItsShapeCannotTake_DoesNotFit(int shape, int count)
        {
            AddMembers(new Vector2Int(1, 1), new Vector2Int(2, 1));
            PlaceItem(new Vector2Int(3, 3));

            Assert.IsFalse(PlanPart(new FormationPart((FormationShape)shape, count)));
        }

        [Test]
        public void CoverPart_TakesExactlyItsCount_RoundTheItem()
        {
            PlaceItem(new Vector2Int(3, 3));
            AddMembers(new Vector2Int(0, 0), new Vector2Int(6, 0));

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.ItemCover, 3)));

            Assert.AreEqual(3, Slots().Count);
            Assert.IsTrue(Slots().All(s => HexCoordinates.Distance(s, new Vector2Int(3, 3)) == 1));
            Assert.AreEqual(new Vector2Int(3, 3), _planner.CoveredHost);
        }

        [Test]
        public void Selector_NeverPicksATemplateSmallerThanTheBoard()
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(2, 0), new Vector2Int(4, 0));
            var pair = Template("Pair", Part(FormationShape.Horizontal, 2));
            var row = Template("Row", Part(FormationShape.Horizontal, 3));

            var plan = Pick(new[] { pair, row }, random: 0f);

            Assert.AreSame(row, plan.Template);
            Assert.AreEqual(0, plan.CalledCount);
        }

        [TestCase(0f, "Pair")]
        [TestCase(0.9f, "Row")]
        public void Selector_PicksByWeight_AmongTemplatesOfTheCountOrMore(float random, string expected)
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(2, 0));
            var pair = Template("Pair", Part(FormationShape.Horizontal, 2));
            var row = Template("Row", Part(FormationShape.Horizontal, 3));

            var plan = Pick(new[] { pair, row }, random);

            Assert.AreEqual(expected, plan.Template.Name);
            Assert.AreEqual(plan.Template.Total - 2, plan.CalledCount, "the rest called");
        }

        // Pair 2, row 3, tube 4 on a board of two. With no pull they weigh 1, 1, 1 and a roll of 0.6 lands on the
        // row; after two reshapes without growth at a bias of 0.5 they weigh 1, 2, 3 and it lands on the tube.
        [TestCase(0, "Row")]
        [TestCase(2, "Tube")]
        public void Selector_TheLongerTheBoardHasNotGrown_TheMoreItFavoursTheBiggerJump(int withoutGrowth, string expected)
        {
            _settings.GrowthBias.Returns(0.5f);
            AddMembers(new Vector2Int(0, 0), new Vector2Int(2, 0));
            var pair = Template("Pair", Part(FormationShape.Horizontal, 2));
            var row = Template("Row", Part(FormationShape.Horizontal, 3));
            var tube = Template("Tube", Part(FormationShape.Tube, 2));
            var plan = new TemplatePlan();

            Assert.IsTrue(new TemplateSelector().TryPick(_grid, new[] { pair, row, tube },
                new TemplateQuery(ScenarioKind.Sky, 5, MostOnTheBoard, null, withoutGrowth), _members, _settings,
                _ => 0, () => 0.6f, plan));

            Assert.AreEqual(expected, plan.Template.Name);
        }

        // The same board and roll: at the level's start the three weigh 1, 1, 1 and it lands on the row; at its end,
        // at a bias of 1, they weigh 1, 2, 3 and it lands on the tube.
        [TestCase(0f, "Row")]
        [TestCase(1f, "Tube")]
        public void Selector_TheMoreOfTheLevelIsDone_TheMoreItFavoursTheBiggerJump(float completion, string expected)
        {
            _settings.CompletionBias.Returns(1f);
            AddMembers(new Vector2Int(0, 0), new Vector2Int(2, 0));
            var pair = Template("Pair", Part(FormationShape.Horizontal, 2));
            var row = Template("Row", Part(FormationShape.Horizontal, 3));
            var tube = Template("Tube", Part(FormationShape.Tube, 2));
            var plan = new TemplatePlan();

            Assert.IsTrue(new TemplateSelector().TryPick(_grid, new[] { pair, row, tube },
                new TemplateQuery(ScenarioKind.Sky, 5, MostOnTheBoard, null, completion: completion), _members,
                _settings, _ => 0, () => 0.6f, plan));

            Assert.AreEqual(expected, plan.Template.Name);
        }

        [Test]
        public void Selector_WithNoGrowthBias_KeepsToTheWeights_HoweverLongTheBoardHasNotGrown()
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(2, 0));
            var pair = Template("Pair", Part(FormationShape.Horizontal, 2));
            var row = Template("Row", Part(FormationShape.Horizontal, 3));
            var tube = Template("Tube", Part(FormationShape.Tube, 2));
            var plan = new TemplatePlan();

            Assert.IsTrue(new TemplateSelector().TryPick(_grid, new[] { pair, row, tube },
                new TemplateQuery(ScenarioKind.Sky, 5, MostOnTheBoard, null, 10), _members, _settings,
                _ => 0, () => 0.6f, plan));

            Assert.AreEqual("Row", plan.Template.Name);
        }

        [Test]
        public void Selector_WhenNoneMayBeCalled_PicksOnlyTheBoardsCount()
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(2, 0));
            var pair = Template("Pair", Part(FormationShape.Horizontal, 2));
            var row = Template("Row", Part(FormationShape.Horizontal, 3));

            var plan = Pick(new[] { pair, row }, random: 0.9f, canCall: false);

            Assert.AreSame(pair, plan.Template);
        }

        [Test]
        public void Selector_KeepsToTheTemplatesScenarioAndLevels()
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(2, 0));
            var meadow = Template("Worm", FormationScenarios.Meadow, 1, Part(FormationShape.Horizontal, 2));
            var late = Template("Late", FormationScenarios.Sky, 10, Part(FormationShape.Horizontal, 2));
            var sky = Template("Pair", FormationScenarios.Sky, 1, Part(FormationShape.Horizontal, 3));

            var plan = Pick(new[] { meadow, late, sky }, random: 0f, level: 5);

            Assert.AreSame(sky, plan.Template);
        }

        [Test]
        public void Selector_LeavesOutTheTemplateStanding_UnlessNothingElseFits()
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(2, 0));
            var pair = Template("Pair", Part(FormationShape.Horizontal, 2));
            var slash = Template("Slash", Part(FormationShape.DiagonalDownRight, 2));

            Assert.AreSame(slash, Pick(new[] { pair, slash }, random: 0f, standing: pair).Template);
            Assert.AreSame(pair, Pick(new[] { pair }, random: 0f, standing: pair).Template);
        }

        [Test]
        public void Selector_ACoverWithNothingToCover_DoesNotMatch()
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(2, 0), new Vector2Int(4, 0));
            var guard = Template("Guard", Part(FormationShape.ItemCover, 3));

            var selector = new TemplateSelector();
            Assert.IsFalse(selector.TryPick(_grid, new[] { guard }, Query(), _members, _settings, _ => 0, () => 0f,
                new TemplatePlan()));
        }

        [Test]
        public void Selector_GivesEveryUnbreakableASlot_AcrossTheParts()
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(4, 0),
                new Vector2Int(5, 0));
            var twin = Template("Twin rows", Part(FormationShape.Horizontal, 3), Part(FormationShape.Horizontal, 2));

            var plan = Pick(new[] { twin }, random: 0f);

            var assigned = Enumerable.Range(0, plan.PartCount).SelectMany(i => plan.Part(i).Assignments).ToList();
            CollectionAssert.AreEquivalent(_members, assigned.Select(a => a.Member));
            Assert.AreEqual(5, assigned.Select(a => a.Target).Distinct().Count());
            Assert.AreEqual(0, plan.CalledCount);
        }

        [Test]
        public void SlantedTube_RunsBothWays_AcrossTheSpotsItOffers()
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0),
                new Vector2Int(4, 0), new Vector2Int(5, 0));
            _settings.SpotChoices.Returns(1000);
            var ways = new HashSet<bool>();

            for (var pick = 0; pick < 400; pick++)
            {
                _layout = new TemplateLayout();
                var chosen = pick;
                Assert.IsTrue(PlanPart(new FormationPart(FormationShape.SlantedTube, 3), _ => chosen));
                ways.Add(RunsRight(SplitIntoLines(Slots())[0]));
            }

            CollectionAssert.AreEquivalent(new[] { true, false }, ways, "down-right and down-left");
        }

        // Every join bends and takes its corner's two members, so a tube running straight on from the last (the
        // same shape, the same way) is no join at all: it is one longer tube.
        [Test]
        public void JoinedTube_RunningStraightOnFromTheLastOne_IsRefused([Values(0, 1, 5, 11)] int pick)
        {
            _settings.SpotChoices.Returns(12);
            var none = new List<IWriteableFormationMember>();
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Tube, 2), _ => pick, none));

            Assert.IsFalse(PlanPart(new FormationPart(FormationShape.Tube, 2, joined: true), _ => pick, none));
        }

        [Test]
        public void JoinedSlantedTube_OfTheSameShape_BendsIntoTheOtherSlant_AsAChevron()
        {
            _settings.SpotChoices.Returns(12);
            var none = new List<IWriteableFormationMember>();
            var chevrons = 0;
            for (var pick = 0; pick < 12; pick++)
            {
                _layout.Clear();
                Assert.IsTrue(PlanPart(new FormationPart(FormationShape.SlantedTube, 2), _ => pick, none));
                var first = _planner.LastSlots.ToList();
                var joined = new FormationPart(FormationShape.SlantedTube, 2, joined: true);

                if (!PlanPart(joined, _ => 0, none))
                {
                    continue;
                }

                chevrons++;
                var second = _planner.LastSlots.ToList();
                Assert.AreEqual(joined.Members + FormationPart.BendMembers, second.Count, "its two lines and the corner");
                Assert.AreEqual(2, second.Count - 4, "the corner takes exactly two");
                CollectionAssert.IsEmpty(first.Intersect(second));
                Assert.AreNotEqual(
                    HexCoordinates.DirectionBetween(first[0], first[1]),
                    HexCoordinates.DirectionBetween(second[0], second[1]), "the second slants the other way");
                AssertOneSealedTunnel(first, second, 2);
            }

            Assert.Greater(chevrons, 0, "some first tube leaves room for the bend");
        }

        [TestCase((int)FormationShape.SlantedTube, (int)FormationShape.SlantedTube, 10)]
        [TestCase((int)FormationShape.Tube, (int)FormationShape.Tube, 10)]
        [TestCase((int)FormationShape.Tube, (int)FormationShape.SlantedTube, 10)]
        public void Total_AJoinedTubeAlwaysTakesTheBendsTwoMembers_WhateverItsShape(int first, int second, int total)
        {
            var template = Template(
                "Joined", new FormationPart((FormationShape)first, 2),
                new FormationPart((FormationShape)second, 2, joined: true));

            Assert.AreEqual(total, template.Total);
        }

        [Test]
        public void Total_AThreePartBend_CountsEachJoinsCorner()
        {
            var template = Template(
                "S-bend", new FormationPart(FormationShape.SlantedTube, 2),
                new FormationPart(FormationShape.SlantedTube, 1, joined: true),
                new FormationPart(FormationShape.SlantedTube, 2, joined: true));

            Assert.AreEqual(4 + (2 + 2) + (4 + 2), template.Total);
        }

        [TestCase((int)FormationShape.SpinningTube, 3, 1, 6, true)]
        [TestCase((int)FormationShape.SpinningTube, 2, 1, 4, true)]
        [TestCase((int)FormationShape.Slider, 3, 2, 6, true)]
        [TestCase((int)FormationShape.Slider, 2, 1, 2, true)]
        [TestCase((int)FormationShape.Slider, 3, 0, 3, true)]
        [TestCase((int)FormationShape.Tube, 3, 1, 6, false)]
        [TestCase((int)FormationShape.Cross, 3, 1, 5, false)]
        public void Part_TakesAsManyMembersAsItsShapeLaysOut_AndMovesWhenItTurnsOrSlides(
            int shape, int length, int height, int members, bool moves)
        {
            var part = new FormationPart((FormationShape)shape, length, height: height);

            Assert.AreEqual(members, part.Members);
            Assert.AreEqual(moves, part.Moves);
        }

        [Test]
        public void Part_CalledSlotsCountTowardTheShotWall()
        {
            // Six unbreakables and one called fill a row of seven: the called one is what closes the board.
            AddMembers(new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0),
                new Vector2Int(4, 0), new Vector2Int(5, 0));

            Assert.IsFalse(PlanPart(new FormationPart(FormationShape.Horizontal, 7)), "walls the board across");
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Horizontal, 6)), "one short of the width");
        }

        [Test]
        public void Part_MayStandOnASlotAnEarlierPartsUnbreakableLeaves()
        {
            BuildGrid(3, 7);
            FillRowWithOutsiders(0);
            FillRowWithOutsiders(1);
            FillRowWithOutsiders(2);
            var row = new FormationPart(FormationShape.Horizontal, 3);
            Assert.IsFalse(PlanPart(row), "every row held by unbreakables that stay");

            _layout.Left.AddRange(new[] { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) });

            Assert.IsTrue(PlanPart(row));
            Assert.IsTrue(Slots().All(s => s.y == 1), "the row they left");
            Assert.AreEqual(3, _called.Count);
        }

        [Test]
        public void CoverPart_AtAnEdge_TakesOnlyACountItsHostHasRoomFor()
        {
            PlaceItem(new Vector2Int(0, 3));

            Assert.IsFalse(PlanPart(new FormationPart(FormationShape.ItemCover, 6)), "the edge leaves five");
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.ItemCover, 5)));
            Assert.AreEqual(5, Slots().Count);
        }

        [TestCase((int)FormationShape.Horizontal, 0, false)]
        [TestCase((int)FormationShape.Horizontal, 1, true)]
        [TestCase((int)FormationShape.Ring, 1, false)]
        [TestCase((int)FormationShape.Ring, 2, true)]
        [TestCase((int)FormationShape.Ring, 6, false)]
        [TestCase((int)FormationShape.Spinner, 3, true)]
        [TestCase((int)FormationShape.Spinner, 4, false)]
        [TestCase((int)FormationShape.Spinner, 5, true)]
        [TestCase((int)FormationShape.Tube, 2, true)]
        [TestCase((int)FormationShape.Tube, 3, false)]
        [TestCase((int)FormationShape.SlantedTube, 1, false)]
        [TestCase((int)FormationShape.Hinge, 1, false)]
        [TestCase((int)FormationShape.Hinge, 2, true)]
        [TestCase((int)FormationShape.Hinge, 3, true)]
        [TestCase((int)FormationShape.Hinge, 4, true)]
        [TestCase((int)FormationShape.Hinge, 5, false)]
        [TestCase((int)FormationShape.Cross, 3, false)]
        [TestCase((int)FormationShape.Cross, 5, true)]
        [TestCase((int)FormationShape.Cross, 7, false)]
        [TestCase((int)FormationShape.Cross, 9, true)]
        [TestCase((int)FormationShape.SpinningCross, 3, false)]
        [TestCase((int)FormationShape.SpinningCross, 5, true)]
        [TestCase((int)FormationShape.SpinningCross, 9, true)]
        [TestCase((int)FormationShape.SpinningCross, 13, false)]
        [TestCase((int)FormationShape.SpinningTube, 4, true)]
        [TestCase((int)FormationShape.SpinningTube, 6, true)]
        [TestCase((int)FormationShape.SpinningTube, 8, true)]
        [TestCase((int)FormationShape.SpinningTube, 2, false)]
        [TestCase((int)FormationShape.SpinningTube, 5, false)]
        [TestCase((int)FormationShape.SpinningTube, 10, false)]
        [TestCase((int)FormationShape.Slider, 1, true)]
        [TestCase((int)FormationShape.Slider, 6, true)]
        [TestCase((int)FormationShape.Propeller, 1, false)]
        [TestCase((int)FormationShape.Propeller, 3, false)]
        [TestCase((int)FormationShape.Propeller, 4, true)]
        [TestCase((int)FormationShape.Propeller, 5, false)]
        [TestCase((int)FormationShape.Propeller, 7, true)]
        [TestCase((int)FormationShape.Propeller, 10, false)]
        [TestCase((int)FormationShape.Boomerang, 1, false)]
        [TestCase((int)FormationShape.Boomerang, 2, false)]
        [TestCase((int)FormationShape.Boomerang, 3, true)]
        [TestCase((int)FormationShape.Boomerang, 4, false)]
        [TestCase((int)FormationShape.Boomerang, 5, true)]
        [TestCase((int)FormationShape.Boomerang, 7, false)]
        public void TakesCount_FollowsEachShapesRule(int shape, int count, bool expected)
        {
            Assert.AreEqual(expected, FormationPlanner.TakesCount((FormationShape)shape, count));
        }

        [Test]
        public void TryPlanPart_AfterAnotherPart_PlansAsAFreshPlannerDoes()
        {
            AddMembers(new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2));
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Tube, 2)));
            var row = new FormationPart(FormationShape.Horizontal, 3);
            var viaUsed = new List<FormationAssignment>();
            var viaFresh = new List<FormationAssignment>();

            Assert.IsTrue(_planner.TryPlanPart(
                _grid, row, _members, new TemplateLayout(), _settings, _ => 0, viaUsed, new List<Vector2Int>()));
            Assert.IsTrue(new FormationPlanner().TryPlanPart(
                _grid, row, _members, new TemplateLayout(), _settings, _ => 0, viaFresh, new List<Vector2Int>()));

            CollectionAssert.AreEqual(viaFresh.Select(a => a.Target), viaUsed.Select(a => a.Target));
        }

        [Test]
        public void Selector_WhenTheCallersPicksLeaveALaterPartNoRoom_FallsBackToTheCheapestSpots()
        {
            // Only row 1 is open (rows 0 and 2 are unbreakables): a pair of the row's third slot leaves no four
            // in a row for the second part, a pair from the edge does.
            BuildGrid(7, 7);
            FillRowWithOutsiders(0);
            FillRowWithOutsiders(2);
            _settings.SpotChoices.Returns(8);
            System.Func<int, int> third = n => System.Math.Min(2, n - 1);
            var pair = new FormationPart(FormationShape.Horizontal, 2);
            var four = new FormationPart(FormationShape.Horizontal, 4);
            Assert.IsTrue(PlanPart(pair, third), "the pick itself fits");
            Assert.IsFalse(PlanPart(four, third), "but strands the second part");
            _layout = new TemplateLayout();

            var plan = Pick(new[] { Template("Pair and four", pair, four) }, random: 0f, pick: third);

            Assert.AreEqual(6, plan.CalledCount);
            CollectionAssert.AreEquivalent(
                new[] { new Vector2Int(0, 1), new Vector2Int(1, 1) }, plan.Part(0).Called);
            Assert.AreEqual(4, plan.Part(1).Called.Count);
        }

        [Test]
        public void ShippedCatalog_EveryPartTakesACountItsShapeCan_AndNoTemplateTakesMoreThanFourteen()
        {
            var templates = Shipped().Templates;
            Assert.IsNotEmpty(templates);
            foreach (var template in templates)
            {
                Assert.LessOrEqual(template.Total, MostOnTheBoard, template.Name);
                for (var i = 0; i < template.Parts.Count; i++)
                {
                    var part = template.Parts[i];
                    Assert.IsTrue(FormationPlanner.TakesCount(part.Shape, part.Members), $"{template.Name}: part {i}");
                    if (part.Joined)
                    {
                        Assert.IsTrue(part.IsTube && i > 0 && template.Parts[i - 1].IsTube,
                            $"{template.Name}: a joined part is a tube after a tube");
                    }
                }
            }
        }

        [Test]
        public void ShippedCatalog_EverySkyAndWaterTemplateFitsAnEmptyBoard_OnItsFirstLevel()
        {
            var settings = Shipped();
            BuildGrid(6, 11);
            PlaceItem(new Vector2Int(2, 3));
            foreach (var template in settings.Templates)
            {
                // The meadow's templates deal out its walking snakes rather than find room on the board.
                if (!template.Scenarios.Includes(ScenarioKind.Sky) && !template.Scenarios.Includes(ScenarioKind.Water))
                {
                    continue;
                }

                var query = new TemplateQuery(ScenarioKind.Sky, template.FromLevel, MostOnTheBoard, null);
                Assert.IsTrue(new TemplateSelector().TryPick(_grid, new[] { template }, query, _members, settings,
                    _ => 0, () => 0f, new TemplatePlan()), template.Name);
            }
        }

        // The templates that stand a spinning tube, a slider, a propeller, a boomerang or a bend are the ones whose room is hard to find: each
        // must lay out on an empty board whichever of the cheapest spots the caller picks first.
        [Test]
        public void ShippedCatalog_EveryTemplateWithATurningTubeASliderAPropellerABoomerangOrABend_LaysOutWhateverSpotIsPicked(
            [Values(0, 2, 5, 11)] int pick)
        {
            var settings = Shipped();
            BuildGrid(6, 11);
            var hard = settings.Templates.Where(t => t.Parts.Any(p =>
                p.Shape is FormationShape.SpinningTube or FormationShape.Slider or FormationShape.Propeller
                    or FormationShape.Boomerang || p.Joined)).ToList();
            Assert.IsNotEmpty(hard);
            foreach (var template in hard)
            {
                var query = new TemplateQuery(ScenarioKind.Sky, template.FromLevel, MostOnTheBoard, null);

                Assert.IsTrue(new TemplateSelector().TryPick(_grid, new[] { template }, query, _members, settings,
                    n => System.Math.Min(pick, n - 1), () => 0f, new TemplatePlan()), $"{template.Name}, pick {pick}");
            }
        }

        [Test]
        public void SpinningTube_PlansItsWallsAboutTheMiddleOfAFreeLine_ThatTurnsAllTheWayRound(
            [Values(2, 3, 4)] int length)
        {
            _settings.SpotChoices.Returns(12);
            var none = new List<IWriteableFormationMember>();
            var scratch = new List<Vector2Int>();
            for (var pick = 0; pick < 12; pick++)
            {
                _layout.Clear();

                Assert.IsTrue(PlanPart(new FormationPart(FormationShape.SpinningTube, length), _ => pick, none));

                var centre = _planner.TurnCentre.Value;
                var slots = Slots();
                Assert.AreEqual(2 * length, slots.Distinct().Count(), $"pick {pick}");
                Assert.IsFalse(slots.Contains(centre), "the centre is on the free line");
                Assert.IsTrue(Enumerable.Range(0, FormationSpinner.Axes).Any(direction =>
                {
                    var walls = new List<Vector2Int>();
                    FormationTube.AddSlots(FormationTube.AnchorAbout(centre, direction, length), direction, length, walls);
                    return walls.Count == slots.Count && walls.All(slots.Contains);
                }), $"pick {pick}: its walls are a tube about the centre, level or slanted");
                Assert.IsTrue(
                    FormationTube.TurnsAbout(_grid, centre, length, LastRowOfTheBoard, LastFlatRowOfTheBoard, scratch),
                    $"pick {pick}: it can turn all the way round");
            }
        }

        [Test]
        public void SpinningTube_OnABoardTooNarrowToTurnIn_HasNoSpot()
        {
            BuildGrid(3, 11);
            var none = new List<IWriteableFormationMember>();

            Assert.IsFalse(PlanPart(new FormationPart(FormationShape.SpinningTube, 4), free: none));
            Assert.IsNull(_planner.TurnCentre);
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.SpinningTube, 2), free: none), "a short one fits");
        }

        [Test]
        public void SpinningTube_AndASpinner_KeepOutOfEachOthersTurns()
        {
            var none = new List<IWriteableFormationMember>();
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.SpinningTube, 3), free: none));
            var tube = _planner.TurnCentre.Value;

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Spinner, 3), free: none));

            Assert.Greater(HexCoordinates.Distance(tube, _planner.TurnCentre.Value), FormationTube.SpinReach);
        }

        [Test]
        public void Slider_LaysABlockOfItsWidthAndHeight_AndSweepsItsTravelOnTheBoard(
            [Values(false, true)] bool diagonally)
        {
            const int travel = 2;
            var part = new FormationPart(
                FormationShape.Slider, 2, swing: travel, height: 2, slidesDiagonally: diagonally);

            Assert.IsTrue(PlanPart(part, free: new List<IWriteableFormationMember>()));

            var slots = _planner.LastSlots.ToList();
            Assert.AreEqual(4, slots.Distinct().Count());
            var direction = _planner.SlideDirection.Value;
            Assert.AreEqual(diagonally, direction % FormationSpinner.Axes != 0, "along its rows, or a diagonal");
            Assert.AreEqual(slots[0].y + 1, slots[2].y, "two rows");
            Assert.AreEqual(slots[0].y, slots[1].y);
            Assert.AreEqual(slots[2].y, slots[3].y);
            Assert.AreEqual(slots[1], HexCoordinates.Step(slots[0], 0), "each row from its west end");
            Assert.IsTrue(
                slots[2] == HexCoordinates.Step(slots[0], 1) || slots[2] == HexCoordinates.Step(slots[0], 2),
                "the second row one step down a diagonal");
            var sweep = new List<Vector2Int>();
            FormationSlider.Sweep(slots, direction, travel, sweep);
            var deepest = diagonally ? LastRowOfTheBoard : LastFlatRowOfTheBoard;
            Assert.IsTrue(sweep.All(s => _grid.InBounds(s) && s.y <= deepest), "the whole travel on the board, above the clearance");
        }

        [Test]
        public void Slider_WhoseTravelWouldRunOffTheBoard_HasNoSpot()
        {
            var none = new List<IWriteableFormationMember>();

            Assert.IsTrue(
                PlanPart(new FormationPart(FormationShape.Slider, 6, swing: 1), free: none), "six and one more slot fill seven");
            Assert.IsFalse(PlanPart(new FormationPart(FormationShape.Slider, 6, swing: 2), free: none));
            Assert.IsNull(_planner.SlideDirection);
            Assert.IsFalse(PlanPart(new FormationPart(FormationShape.Slider, 7, swing: 1), free: none));
        }

        [Test]
        public void Slider_NeverSweepsThroughAnUnbreakableThatIsNotItsOwn()
        {
            _settings.SpotChoices.Returns(12);
            var outsider = new Vector2Int(3, 3);
            _grid.Place(new UnbreakableBalloonModel(new BalloonModelConfig()), null, outsider);
            var none = new List<IWriteableFormationMember>();
            for (var pick = 0; pick < 12; pick++)
            {
                _layout.Clear();

                Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Slider, 2, swing: 3), _ => pick, none));

                var sweep = new List<Vector2Int>();
                FormationSlider.Sweep(_planner.LastSlots, _planner.SlideDirection.Value, 3, sweep);
                CollectionAssert.DoesNotContain(sweep, outsider, $"pick {pick}");
            }
        }

        [Test]
        public void Slider_SlidesThroughBalloons_ItTradesPlacesWith()
        {
            for (var row = 0; row < _grid.Rows; row++)
            {
                for (var col = 0; col < _grid.Columns; col++)
                {
                    _grid.Place(new BalloonModel(), null, new Vector2Int(col, row));
                }
            }

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Slider, 2, swing: 2), free: new List<IWriteableFormationMember>()));
        }

        [Test]
        public void TwoSliders_OfOneTemplate_NeverShareASlotEitherSweeps()
        {
            _settings.SpotChoices.Returns(12);
            var none = new List<IWriteableFormationMember>();
            var part = new FormationPart(FormationShape.Slider, 2, swing: 2, height: 2);
            for (var pick = 0; pick < 12; pick++)
            {
                _layout.Clear();
                Assert.IsTrue(PlanPart(part, _ => pick, none), $"first, pick {pick}");
                var firstSweep = SweepOfLastSlider(2);

                Assert.IsTrue(PlanPart(part, _ => pick, none), $"second, pick {pick}");
                var secondSweep = SweepOfLastSlider(2);

                CollectionAssert.IsEmpty(firstSweep.Intersect(secondSweep), $"pick {pick}");
            }
        }

        // With no snake walking, a meadow template lays each snake out as a row of its length. A snake as long as
        // the board is wide would wall it as a row, so it only forms grown from a snake already walking.
        [Test]
        public void ShippedCatalog_EveryMeadowTemplateLaysOutOnAnEmptyBoard_OnItsFirstLevel()
        {
            var settings = Shipped();
            BuildGrid(6, 11);
            foreach (var template in settings.Templates)
            {
                if (!template.Scenarios.Includes(ScenarioKind.Ground) || template.Parts.Any(p => p.Length >= _grid.Columns))
                {
                    continue;
                }

                var query = new TemplateQuery(ScenarioKind.Ground, template.FromLevel, MostOnTheBoard, null);
                Assert.IsTrue(new TemplateSelector().TryPick(_grid, new[] { template }, query, _members, settings,
                    _ => 0, () => 0f, new TemplatePlan()), template.Name);
            }
        }

        [Test]
        public void Cross_LaysTwoDiagonalsThroughOneSharedMiddle()
        {
            var part = new FormationPart(FormationShape.Cross, 3);
            Assert.AreEqual(5, part.Members);

            Assert.IsTrue(PlanPart(part, free: new List<IWriteableFormationMember>()));

            var slots = Slots();
            var middle = slots.Single(s => slots.All(o => o == s || HexCoordinates.Distance(s, o) == 1));
            var expected = new[] { 0, 1, 2, 4, 5 }.Select(d => d == 0 ? middle : HexCoordinates.Step(middle, d));
            CollectionAssert.AreEquivalent(expected, slots, "the middle and one slot each way along both diagonals");
        }

        // A wheel beside it must keep out of everything both sweep.
        [Test]
        public void SpinningCross_IsTwoLinesThroughTheSlotItTurnsAbout_AndKeepsItsDiscClear()
        {
            var part = new FormationPart(FormationShape.SpinningCross, 3);
            Assert.AreEqual(5, part.Members);
            var none = new List<IWriteableFormationMember>();

            Assert.IsTrue(PlanPart(part, free: none));

            var centre = _planner.TurnCentre.Value;
            var slots = Slots();
            Assert.AreEqual(5, slots.Distinct().Count());
            Assert.IsTrue(slots.Contains(centre));
            var arms = slots.Where(s => s != centre).Select(s => HexCoordinates.DirectionBetween(centre, s)).ToList();
            Assert.IsTrue(arms.All(d => arms.Contains(HexCoordinates.Turn(d, 3))), "each arm has its opposite");

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Spinner, 3), free: none));
            Assert.Greater(HexCoordinates.Distance(centre, _planner.TurnCentre.Value), 2, "neither turns into the other");
        }

        [TestCase((int)FormationShape.Propeller, 1, 4)]
        [TestCase((int)FormationShape.Propeller, 2, 7)]
        [TestCase((int)FormationShape.Boomerang, 1, 3)]
        [TestCase((int)FormationShape.Boomerang, 2, 5)]
        public void ArmedPart_TakesItsArmsAndTheMemberTheyTurnAbout_AndMoves(int shapeId, int arm, int members)
        {
            var shape = (FormationShape)shapeId;
            var part = new FormationPart(shape, arm);

            Assert.AreEqual(members, part.Members);
            Assert.IsTrue(part.Moves);
            Assert.IsTrue(FormationPlanner.TakesCount(shape, part.Members));
            Assert.IsTrue(FormationTurner.TurnsOnBeat(shape));
        }

        [Test]
        public void Propeller_IsAHubAndThreeArmsAThirdOfATurnApart_ThatTurnAboutTheHub(
            [Values(1, 2)] int arm)
        {
            var none = new List<IWriteableFormationMember>();

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Propeller, arm), free: none));

            var centre = _planner.TurnCentre.Value;
            var slots = Slots();
            Assert.AreEqual((3 * arm) + 1, slots.Distinct().Count());
            Assert.IsTrue(slots.Contains(centre), "the hub");
            var directions = ArmDirections(centre, slots, arm);
            Assert.AreEqual(3, directions.Count);
            Assert.IsTrue(directions.All(d => directions.Contains((d + 2) % 6)), "120 degrees apart");
            Assert.IsTrue(FormationSpinner.IsCentre(_grid, centre, arm, LastRowOfTheBoard, LastFlatRowOfTheBoard));
        }

        [Test]
        public void Boomerang_IsAnApexAndTwoArmsASixthOfATurnApart_ThatTurnAboutTheApex(
            [Values(1, 2)] int arm)
        {
            var none = new List<IWriteableFormationMember>();

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Boomerang, arm), free: none));

            var centre = _planner.TurnCentre.Value;
            var slots = Slots();
            Assert.AreEqual((2 * arm) + 1, slots.Distinct().Count());
            Assert.IsTrue(slots.Contains(centre), "the apex");
            var directions = ArmDirections(centre, slots, arm);
            Assert.AreEqual(2, directions.Count);
            var gap = directions[1] - directions[0];
            Assert.IsTrue(gap is 1 or 5, "60 degrees apart");
            Assert.IsTrue(FormationSpinner.IsCentre(_grid, centre, arm, LastRowOfTheBoard, LastFlatRowOfTheBoard));
        }

        // Unbreakables already standing as a boomerang cost nothing to keep, so each of the six ways it can point is
        // the cheapest lie for some board: it is not stuck to the three a spinner has.
        [Test]
        public void Boomerang_StandingAlready_IsPlannedPointingTheWayItStands([Values(0, 1, 2, 3, 4, 5)] int way)
        {
            var centre = new Vector2Int(3, 3);
            var stood = new[] { centre, FormationSpinner.Out(centre, way, 1), FormationSpinner.Out(centre, way + 1, 1) };
            AddMembers(stood);

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Boomerang, 1)));

            CollectionAssert.AreEquivalent(stood, Slots());
            Assert.IsEmpty(_called);
        }

        [Test]
        public void Propeller_StandingAlready_IsPlannedWhereItStands([Values(0, 1)] int way)
        {
            var centre = new Vector2Int(3, 3);
            var stood = new[]
            {
                centre, FormationSpinner.Out(centre, way, 1), FormationSpinner.Out(centre, way + 2, 1),
                FormationSpinner.Out(centre, way + 4, 1),
            };
            AddMembers(stood);

            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Propeller, 1)));

            CollectionAssert.AreEquivalent(stood, Slots());
            Assert.AreEqual(centre, _planner.TurnCentre.Value);
        }

        [Test]
        public void Boomerang_PlannedFromEveryPick_StaysWithinTheBoardItTurnsIn()
        {
            _settings.SpotChoices.Returns(12);
            var none = new List<IWriteableFormationMember>();
            for (var pick = 0; pick < 12; pick++)
            {
                _layout.Clear();

                Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Boomerang, 2), _ => pick, none), $"pick {pick}");

                var centre = _planner.TurnCentre.Value;
                Assert.IsTrue(FormationSpinner.IsCentre(_grid, centre, 2, LastRowOfTheBoard, LastFlatRowOfTheBoard), $"pick {pick}");
                Assert.IsTrue(Slots().Contains(centre) && Slots().Count == 5, $"pick {pick}");
            }
        }

        [Test]
        public void Propeller_OnABoardTooNarrowToTurnIn_HasNoSpot_UntilItsArmsAreShorter()
        {
            BuildGrid(3, 11);
            var none = new List<IWriteableFormationMember>();

            Assert.IsFalse(PlanPart(new FormationPart(FormationShape.Propeller, 2), free: none));
            Assert.IsNull(_planner.TurnCentre);
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Propeller, 1), free: none));
        }

        [TestCase((int)FormationShape.Propeller, (int)FormationShape.Propeller, 1, 1)]
        [TestCase((int)FormationShape.Propeller, (int)FormationShape.Boomerang, 2, 1)]
        [TestCase((int)FormationShape.Boomerang, (int)FormationShape.Boomerang, 1, 1)]
        [TestCase((int)FormationShape.Boomerang, (int)FormationShape.Spinner, 2, 1)]
        [TestCase((int)FormationShape.Propeller, (int)FormationShape.SpinningCross, 1, 1)]
        public void TwoTurningParts_NeverTurnIntoEachOther(int firstId, int secondId, int arm, int armAfter)
        {
            var first = (FormationShape)firstId;
            var second = (FormationShape)secondId;
            var none = new List<IWriteableFormationMember>();
            var secondLength = second is FormationShape.Spinner or FormationShape.SpinningCross ? (2 * armAfter) + 1 : armAfter;
            Assert.IsTrue(PlanPart(new FormationPart(first, arm), free: none));
            var centre = _planner.TurnCentre.Value;
            var firstSlots = Slots();

            Assert.IsTrue(PlanPart(new FormationPart(second, secondLength), free: none));

            Assert.Greater(HexCoordinates.Distance(centre, _planner.TurnCentre.Value), arm + armAfter, "the discs are apart");
            Assert.IsFalse(Slots().Any(s => firstSlots.Contains(s)), "no slot twice");
        }

        [Test]
        public void ShippedCatalog_TheTwoPartTurningTemplates_KeepTheirDiscsApart()
        {
            var twoDiscs = Shipped().Templates.Where(t =>
                t.Parts.Count == 2 && t.Parts.All(p => p.Shape is FormationShape.Propeller or FormationShape.Boomerang)).ToList();
            Assert.GreaterOrEqual(twoDiscs.Count, 2, "Twin boomerangs, and Propeller and boomerang");
            var none = new List<IWriteableFormationMember>();
            for (var pick = 0; pick < 6; pick++)
            {
                foreach (var template in twoDiscs)
                {
                    _layout.Clear();
                    _assignments.Clear();
                    _called.Clear();
                    Assert.IsTrue(PlanPart(template.Parts[0], _ => pick, none), $"{template.Name}, pick {pick}");
                    var centre = _planner.TurnCentre.Value;
                    var first = Slots();

                    Assert.IsTrue(PlanPart(template.Parts[1], _ => 0, none), $"{template.Name}, pick {pick}");

                    Assert.Greater(HexCoordinates.Distance(centre, _planner.TurnCentre.Value),
                        template.Parts[0].Length + template.Parts[1].Length, $"{template.Name}, pick {pick}");
                    Assert.AreEqual(template.Total, first.Concat(Slots()).Distinct().Count(),
                        $"{template.Name}: no slot twice");
                }
            }
        }

        [Test]
        public void TwoCovers_NeverStandRoundOneHost()
        {
            PlaceItem(new Vector2Int(3, 3));
            var none = new List<IWriteableFormationMember>();
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.ItemCover, 3), free: none));

            Assert.IsFalse(PlanPart(new FormationPart(FormationShape.ItemCover, 3), free: none));
        }

        [Test]
        public void TubeAfterARing_KeepsItsMiddleOutOfTheSweep()
        {
            _settings.SpotChoices.Returns(12);
            var none = new List<IWriteableFormationMember>();
            for (var pick = 0; pick < 12; pick++)
            {
                _layout.Clear();
                Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Ring, 4), _ => 0, none));
                var centre = _planner.TurnCentre.Value;
                if (!PlanPart(new FormationPart(FormationShape.Tube, 2), _ => pick, none))
                {
                    continue;
                }

                var middle = new List<Vector2Int>();
                FormationTube.AddMiddle(_planner.LastSlots[0], 0, 2, middle);
                Assert.IsTrue(middle.All(s => HexCoordinates.Distance(s, centre) > 1), $"pick {pick}");
            }
        }

        [Test]
        public void JoinedTube_AfterAPartBetween_DoesNotFit()
        {
            var none = new List<IWriteableFormationMember>();
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Tube, 2), free: none));
            Assert.IsTrue(PlanPart(new FormationPart(FormationShape.Horizontal, 2), free: none));

            Assert.IsFalse(PlanPart(new FormationPart(FormationShape.Tube, 2, joined: true), free: none));
        }

        [Test]
        public void Selector_CallsNoMoreThanTheQueryAllows()
        {
            AddMembers(new Vector2Int(0, 0), new Vector2Int(2, 0));
            var pair = Template("Pair", Part(FormationShape.Horizontal, 2));
            var row = Template("Row", Part(FormationShape.Horizontal, 3));
            var tube = Template("Tube", Part(FormationShape.Tube, 2));
            var plan = new TemplatePlan();

            Assert.IsTrue(new TemplateSelector().TryPick(_grid, new[] { tube, row, pair },
                new TemplateQuery(ScenarioKind.Sky, 5, 1, null), _members, _settings, _ => 0, () => 0f, plan));

            Assert.AreSame(row, plan.Template, "the tube would call two");
        }

        [Test]
        public void Selector_GivesEachPartItsSlotsInLaidOutOrder()
        {
            var tube = Template("Tube", Part(FormationShape.Tube, 3));

            var slots = Pick(new[] { tube }, random: 0f).Part(0).Slots;

            Assert.AreEqual(6, slots.Count);
            Assert.AreEqual(1, slots.Take(3).Select(s => s.y).Distinct().Count(), "the first line");
            Assert.AreEqual(2, Mathf.Abs(slots[3].y - slots[0].y), "then the second, a free row between");
            CollectionAssert.AreEqual(slots.Take(3).Select(s => s.x), slots.Skip(3).Select(s => s.x));
        }

        [Test]
        public void ShippedCatalog_MeadowTemplatesAreSnakesOnly_OfTwoOrMore_AndNoOthersHaveSnakes()
        {
            foreach (var template in Shipped().Templates)
            {
                var meadow = template.Scenarios.Includes(ScenarioKind.Ground);
                foreach (var part in template.Parts)
                {
                    Assert.AreEqual(meadow, part.Shape == FormationShape.Snake, template.Name);
                    Assert.IsTrue(!meadow || part.Length >= 2, $"{template.Name}: a snake of two or more");
                }
            }
        }

        // A row and a wheel on an empty board at 90% of the level, with a roll that lands on the first: past the
        // guarantee the wheel stands unless one that moves has been picked on the level already.
        [TestCase(false, "Wheel")]
        [TestCase(true, "Row")]
        public void Selector_PastTheGuarantee_TakesATemplateThatMoves_UnlessOneHasStoodThisLevel(
            bool movedThisLevel, string expected)
        {
            _settings.MovingGuaranteedFrom.Returns(0.8f);
            var row = Template("Row", Part(FormationShape.Horizontal, 3));
            var wheel = Template("Wheel", Part(FormationShape.Spinner, 3));

            Assert.AreEqual(expected, PickAt(0.9f, movedThisLevel, 0f, row, wheel).Template.Name);
        }

        [Test]
        public void Selector_PastTheGuarantee_WithNoTemplateThatMoves_TakesTheRest()
        {
            _settings.MovingGuaranteedFrom.Returns(0.8f);
            var row = Template("Row", Part(FormationShape.Horizontal, 3));

            Assert.AreSame(row, PickAt(0.9f, false, 0f, row).Template);
        }

        // Halfway through the level, at a pity of 2, the wheel weighs twice the row: a roll of 0.4 lands on it, and on
        // the row once one that moves has stood, when the two weigh the same.
        [TestCase(false, "Wheel")]
        [TestCase(true, "Row")]
        public void Selector_BeforeTheGuarantee_TheMoreOfTheLevelIsDone_TheMoreItFavoursATemplateThatMoves(
            bool movedThisLevel, string expected)
        {
            _settings.MovingPity.Returns(2f);
            var row = Template("Row", Part(FormationShape.Horizontal, 3));
            var wheel = Template("Wheel", Part(FormationShape.Spinner, 3));

            Assert.AreEqual(expected, PickAt(0.5f, movedThisLevel, 0.4f, row, wheel).Template.Name);
        }

        [Test]
        public void ShippedCatalog_EveryTemplateIsDealtFromTheFirstLevelWithUnbreakables()
        {
            foreach (var template in Shipped().Templates)
            {
                Assert.AreEqual(FirstLevelWithUnbreakables, template.FromLevel, template.Name);
                Assert.AreEqual(0, template.ToLevel, $"{template.Name}: dealt to the end");
            }
        }

        // A water board that holds no unbreakables yet must still find a template it can call whole.
        [Test]
        public void ShippedCatalog_WaterTemplatesTakeFiveOrMore_AndSomeCanBeCalledOntoAnEmptyBoard()
        {
            var water = Shipped().Templates.Where(t => t.Scenarios.Includes(ScenarioKind.Water)).ToList();

            Assert.IsNotEmpty(water);
            foreach (var template in water)
            {
                Assert.GreaterOrEqual(template.Total, FewestOnWater, template.Name);
            }

            // A reshape calls at most a line's width.
            var columns = AssetDatabase.LoadAssetAtPath<SlotGridConfig>(GridConfigPath).SlotsSize.x;
            Assert.IsTrue(water.Any(t => t.Total <= columns));
        }

        private TemplatePlan PickAt(float completion, bool movedThisLevel, float roll, params FormationTemplate[] catalog)
        {
            var plan = new TemplatePlan();
            var query = new TemplateQuery(ScenarioKind.Sky, 5, MostOnTheBoard, null, completion: completion,
                movedThisLevel: movedThisLevel);
            Assert.IsTrue(new TemplateSelector().TryPick(_grid, catalog, query, _members, _settings, _ => 0, () => roll,
                plan));
            return plan;
        }

        // The slots the slider planned last passes over, each once.
        private List<Vector2Int> SweepOfLastSlider(int travel)
        {
            var sweep = new List<Vector2Int>();
            FormationSlider.Sweep(_planner.LastSlots, _planner.SlideDirection.Value, travel, sweep);
            return sweep;
        }

        private static IUnbreakableFormationSettings Shipped()
        {
            var config = AssetDatabase.LoadAssetAtPath<BalloonsConfiguration>(ConfigPath);
            Assert.IsNotNull(config, $"{ConfigPath} should load");
            return config.UnbreakableFormation;
        }

        private TemplatePlan Pick(
            IReadOnlyList<FormationTemplate> catalog, float random, bool canCall = true, int level = 5,
            FormationTemplate standing = null, System.Func<int, int> pick = null)
        {
            var plan = new TemplatePlan();
            Assert.IsTrue(new TemplateSelector().TryPick(_grid, catalog, Query(canCall, level, standing), _members,
                _settings, pick ?? (_ => 0), () => random, plan));
            return plan;
        }

        private static TemplateQuery Query(bool canCall = true, int level = 5, FormationTemplate standing = null)
        {
            return new TemplateQuery(ScenarioKind.Sky, level, canCall ? MostOnTheBoard : 0, standing);
        }

        private bool PlanPart(
            FormationPart part, System.Func<int, int> pick = null, List<IWriteableFormationMember> free = null)
        {
            return _planner.TryPlanPart(_grid, part, free ?? _members, _layout, _settings, pick ?? (_ => 0),
                _assignments, _called);
        }

        // The part's slots: its unbreakables' targets and the called ones.
        private List<Vector2Int> Slots()
        {
            return _assignments.Select(a => a.Target).Concat(_called).ToList();
        }

        // The directions from the centre the slots of an armed shape lie in, sorted: each of its arms is arm long.
        private static List<int> ArmDirections(Vector2Int centre, List<Vector2Int> slots, int arm)
        {
            var directions = new List<int>();
            foreach (var slot in slots.Where(s => s != centre))
            {
                Assert.IsTrue(FormationSpinner.TryLocate(centre, slot, arm, out var direction, out _), "on a line out from the hub");
                if (!directions.Contains(direction))
                {
                    directions.Add(direction);
                }
            }

            foreach (var direction in directions)
            {
                for (var i = 1; i <= arm; i++)
                {
                    Assert.IsTrue(slots.Contains(FormationSpinner.Out(centre, direction, i)), "each arm is unbroken");
                }
            }

            directions.Sort();
            return directions;
        }

        // Splits a tube's slots into its two lines: slots a step apart are on one line.
        private static List<List<Vector2Int>> SplitIntoLines(List<Vector2Int> slots)
        {
            var lines = new List<List<Vector2Int>>();
            foreach (var slot in slots)
            {
                var line = lines.FirstOrDefault(l => l.Any(s => HexCoordinates.Distance(s, slot) == 1));
                if (line == null)
                {
                    lines.Add(new List<Vector2Int> { slot });
                }
                else
                {
                    line.Add(slot);
                }
            }

            return lines;
        }

        private static bool RunsRight(List<Vector2Int> line)
        {
            var ordered = line.OrderBy(s => s.y).ToList();
            return HexCoordinates.DiagonalDown(ordered[0], true) == ordered[1];
        }

        // The two tubes' middle lines make one tunnel: every middle slot but the two at its open ends has a middle
        // slot or a wall (either tube's slots, or the board's edge) on every side.
        private void AssertOneSealedTunnel(List<Vector2Int> first, List<Vector2Int> second, int length)
        {
            var middle = Middle(first, length).Concat(Middle(second, length)).Distinct().ToList();
            var walls = first.Concat(second).ToList();
            var ends = 0;
            foreach (var slot in middle)
            {
                var neighbours = Enumerable.Range(0, HexCoordinates.Directions)
                    .Select(d => HexCoordinates.Step(slot, d)).ToList();
                if (neighbours.Count(middle.Contains) < 2)
                {
                    ends++;
                    continue;
                }

                foreach (var next in neighbours)
                {
                    Assert.IsTrue(middle.Contains(next) || walls.Contains(next) || !_grid.InBounds(next),
                        $"the tunnel at {slot} is open at {next}");
                }
            }

            Assert.AreEqual(2, ends, "one tunnel, open at its two ends");
        }

        private static List<Vector2Int> Middle(List<Vector2Int> slots, int length)
        {
            var middle = new List<Vector2Int>();
            FormationTube.AddMiddle(slots[0], HexCoordinates.DirectionBetween(slots[0], slots[1]), length, middle);
            return middle;
        }

        private void AddMembers(params Vector2Int[] slots)
        {
            foreach (var slot in slots)
            {
                var member = new UnbreakableBalloonModel(new BalloonModelConfig());
                _grid.Place(member, null, slot);
                _members.Add(member);
            }
        }

        private void PlaceItem(Vector2Int slot)
        {
            var host = new BalloonModel();
            host.Item.Value = ItemType.Bomb;
            _grid.Place(host, null, slot);
        }

        private void FillRowWithOutsiders(int row)
        {
            for (var col = 0; col < _grid.Columns; col++)
            {
                _grid.Place(new UnbreakableBalloonModel(new BalloonModelConfig()), null, new Vector2Int(col, row));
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
