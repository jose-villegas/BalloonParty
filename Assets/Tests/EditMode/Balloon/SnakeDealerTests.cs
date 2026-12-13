using System.Collections.Generic;
using System.Linq;
using BalloonParty.Balloon.Formation;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Level;
using BalloonParty.Shared;
using BalloonParty.Slots.Grid;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using static BalloonParty.Tests.Balloon.FormationTestCatalog;

namespace BalloonParty.Tests.Balloon
{
    // The meadow's snakes-only templates dealt out of the snakes walking (plan_formation_catalog, section 7). Every
    // board is 7 columns by 11 rows with a snake's last row at 6; a snake heading 0 lies head east, tail west.
    [TestFixture]
    public class SnakeDealerTests
    {
        private const int LastRow = 6;

        private SlotGrid _grid;
        private IUnbreakableFormationSettings _settings;
        private List<IWriteableFormationMember> _members;
        private List<StandingFormation> _standing;

        [SetUp]
        public void SetUp()
        {
            _settings = Substitute.For<IUnbreakableFormationSettings>();
            _settings.BottomClearance.Returns(2);
            _settings.HorizontalBottomClearance.Returns(4);
            _settings.SpotChoices.Returns(1);
            var gridConfig = Substitute.For<ISlotGridConfig>();
            gridConfig.SlotsSize.Returns(new Vector2Int(7, 11));
            _grid = new SlotGrid(gridConfig, new BalancePathHolder());
            _members = new List<IWriteableFormationMember>();
            _standing = new List<StandingFormation>();
        }

        [Test]
        public void DealsOnly_ATemplateOfSnakesAlone_IsTrue()
        {
            Assert.IsTrue(SnakeDealer.DealsOnly(Meadow(Part(FormationShape.Snake, 3))));
            Assert.IsTrue(SnakeDealer.DealsOnly(Meadow(Part(FormationShape.Snake, 3), Part(FormationShape.Snake, 2))));
        }

        [Test]
        public void DealsOnly_ATemplateWithAnotherShape_IsFalse()
        {
            Assert.IsFalse(SnakeDealer.DealsOnly(Meadow(Part(FormationShape.Horizontal, 3))));
            Assert.IsFalse(SnakeDealer.DealsOnly(Meadow(Part(FormationShape.Snake, 3), Part(FormationShape.ItemCover, 3))));
        }

        [Test]
        public void ASnake_DealtToASnakeOfItsLength_GoesOnAsItself()
        {
            var snake = Snake(1, 0, new Vector2Int(3, 2), new Vector2Int(2, 2), new Vector2Int(1, 2));

            var part = Deal(Meadow(Part(FormationShape.Snake, 3))).Part(0);

            Assert.AreSame(snake, part.Predecessor);
            Assert.AreEqual(0, part.Heading);
            CollectionAssert.AreEqual(snake.MemberList, part.Assignments.Select(a => a.Member), "head to tail, as it walks");
            Assert.IsTrue(part.Assignments.All(a => a.Target == a.Member.SlotIndex.Value), "no one moves");
            CollectionAssert.IsEmpty(part.Called);
        }

        [Test]
        public void ASnake_DealtToALongerPart_GrowsOneCalledSlotOnFromItsTail()
        {
            Snake(1, 0, new Vector2Int(3, 2), new Vector2Int(2, 2), new Vector2Int(1, 2));

            var plan = Deal(Meadow(Part(FormationShape.Snake, 4)));

            var part = plan.Part(0);
            Assert.AreEqual(3, part.Assignments.Count);
            CollectionAssert.AreEqual(new[] { new Vector2Int(0, 2) }, part.Called, "straight on, away from the body");
            Assert.AreEqual(new Vector2Int(0, 2), part.Slots.Last(), "last in the part's order");
            Assert.AreEqual(1, plan.CalledCount);
        }

        [Test]
        public void ATail_GrowsThroughABalloonASnakeWalksThrough()
        {
            Snake(1, 0, new Vector2Int(3, 2), new Vector2Int(2, 2), new Vector2Int(1, 2));
            _grid.Place(new BalloonModel(), null, new Vector2Int(0, 2));

            var part = Deal(Meadow(Part(FormationShape.Snake, 4))).Part(0);

            CollectionAssert.AreEqual(new[] { new Vector2Int(0, 2) }, part.Called);
        }

        [Test]
        public void ATail_BendsASixtyDegreesRound_WhatASnakeNeverWalksThrough()
        {
            Snake(1, 0, new Vector2Int(3, 2), new Vector2Int(2, 2), new Vector2Int(1, 2));
            _grid.Place(new ToughBalloonModel(new BalloonModelConfig(BalloonType.Tough, hitsToPop: 1)), null,
                new Vector2Int(0, 2));

            var part = Deal(Meadow(Part(FormationShape.Snake, 4))).Part(0);

            CollectionAssert.AreEqual(new[] { new Vector2Int(0, 1) }, part.Called, "north-west of the tail, the right turn");
        }

        [Test]
        public void ATail_NeverGrowsBelowTheLastRowASnakeWalks()
        {
            Snake(1, 4, new Vector2Int(3, 4), new Vector2Int(3, 5));

            var part = Deal(Meadow(Part(FormationShape.Snake, 4))).Part(0);

            CollectionAssert.AreEqual(new[] { new Vector2Int(4, 6), new Vector2Int(5, 6) }, part.Called,
                "one on down the diagonal to the last row, then along it");
            Assert.IsTrue(part.Slots.All(s => s.y <= LastRow));
        }

        [Test]
        public void ATail_WithNoRoomToGrow_FailsTheTemplate()
        {
            // The tail in the corner, its only way out walled by a tough.
            Snake(1, 0, new Vector2Int(1, 0), new Vector2Int(0, 0));
            _grid.Place(new ToughBalloonModel(new BalloonModelConfig(BalloonType.Tough, hitsToPop: 1)), null,
                new Vector2Int(0, 1));

            Assert.IsFalse(TryDeal(Meadow(Part(FormationShape.Snake, 3)), out _));
        }

        [Test]
        public void ASnake_DealtToTwoShorterParts_LeavesItsTailBehindTurnedRound()
        {
            var snake = Snake(1, 0, new Vector2Int(4, 2), new Vector2Int(3, 2), new Vector2Int(2, 2), new Vector2Int(1, 2));

            var plan = Deal(Meadow(Part(FormationShape.Snake, 2), Part(FormationShape.Snake, 2)));

            var head = plan.Part(0);
            Assert.AreSame(snake, head.Predecessor, "the first of the equal parts goes on as the snake");
            CollectionAssert.AreEqual(snake.MemberList.Take(2), head.Assignments.Select(a => a.Member));
            Assert.AreEqual(0, head.Heading);
            var cut = plan.Part(1);
            Assert.IsNull(cut.Predecessor, "no snake walks it: a formation of its own");
            Assert.AreEqual(3, cut.Heading, "the old tail end leads, heading west");
            CollectionAssert.AreEqual(snake.MemberList.Skip(2).Reverse(), cut.Assignments.Select(a => a.Member));
            Assert.IsTrue(cut.Assignments.All(a => a.Target == a.Member.SlotIndex.Value), "no one moves");
            Assert.AreEqual(0, plan.CalledCount);
        }

        [Test]
        public void ALoneMemberCutOff_HeadsBackTheOtherWay_AndGrowsOnFromTheSlotAheadOfItsOldSnake()
        {
            var snake = Snake(1, 0, new Vector2Int(3, 2), new Vector2Int(2, 2), new Vector2Int(1, 2));

            var plan = Deal(Meadow(Part(FormationShape.Snake, 2), Part(FormationShape.Snake, 2)));

            var cut = plan.Part(1);
            Assert.AreEqual(3, cut.Heading, "the opposite of the snake's");
            Assert.AreSame(snake.MemberList[2], cut.Assignments.Single().Member);
            Assert.AreEqual(new Vector2Int(1, 2), cut.Assignments.Single().Target);
            CollectionAssert.AreEqual(new[] { new Vector2Int(1, 3) }, cut.Called,
                "east of it is the other part's: its tail turns south-east");
            CollectionAssert.IsEmpty(plan.Part(0).Called);
        }

        [Test]
        public void TwoShortSnakes_DealtToOneLongPart_TheOtherWalksToTheFirstsTail()
        {
            var first = Snake(1, 0, new Vector2Int(3, 2), new Vector2Int(2, 2));
            var second = Snake(2, 0, new Vector2Int(5, 4), new Vector2Int(4, 4));
            _standing.Reverse();

            var part = Deal(Meadow(Part(FormationShape.Snake, 4))).Part(0);

            Assert.AreSame(first, part.Predecessor, "the lower id of two of a length");
            CollectionAssert.AreEqual(
                first.MemberList.Concat(second.MemberList), part.Assignments.Select(a => a.Member),
                "the other snake's head first, behind the tail");
            CollectionAssert.AreEqual(
                new[] { new Vector2Int(3, 2), new Vector2Int(2, 2), new Vector2Int(1, 2), new Vector2Int(0, 2) },
                part.Assignments.Select(a => a.Target));
            CollectionAssert.IsEmpty(part.Called);
        }

        [Test]
        public void TheLongestSnake_GoesOnAsTheLongestPart()
        {
            var shorter = Snake(1, 0, new Vector2Int(3, 0), new Vector2Int(2, 0));
            var longer = Snake(2, 0, new Vector2Int(3, 4), new Vector2Int(2, 4), new Vector2Int(1, 4), new Vector2Int(0, 4));

            var plan = Deal(Meadow(Part(FormationShape.Snake, 2), Part(FormationShape.Snake, 4)));

            Assert.AreSame(shorter, plan.Part(0).Predecessor);
            Assert.AreSame(longer, plan.Part(1).Predecessor);
            Assert.AreEqual(0, plan.CalledCount);
        }

        [Test]
        public void ASnakeAmongEquals_IsDealtByItsId_NotItsPlaceInTheList()
        {
            var lower = Snake(1, 0, new Vector2Int(3, 0), new Vector2Int(2, 0));
            var higher = Snake(2, 0, new Vector2Int(3, 4), new Vector2Int(2, 4));
            _standing.Reverse();

            var plan = Deal(Meadow(Part(FormationShape.Snake, 2), Part(FormationShape.Snake, 2)));

            Assert.AreSame(lower, plan.Part(0).Predecessor);
            Assert.AreSame(higher, plan.Part(1).Predecessor);
        }

        [TestCase(0f, 0, 1)]
        [TestCase(0.9f, 3, 3)]
        public void LooseUnbreakables_AreSnakesOfOne_HeadingEastOrWest_AndTheOthersJoinTheFirst(
            float random, int heading, int joinerColumn)
        {
            var near = Loose(new Vector2Int(2, 2));
            var far = Loose(new Vector2Int(5, 5));

            var part = Deal(Meadow(Part(FormationShape.Snake, 2)), random).Part(0);

            Assert.IsNull(part.Predecessor, "no snake walks it");
            Assert.AreEqual(heading, part.Heading);
            Assert.AreEqual(2, part.Assignments.Count);
            Assert.AreSame(near, part.Assignments[0].Member, "the westmost in the board's order leads");
            Assert.AreEqual(new Vector2Int(2, 2), part.Assignments[0].Target);
            Assert.AreSame(far, part.Assignments[1].Member);
            Assert.AreEqual(new Vector2Int(joinerColumn, 2), part.Assignments[1].Target,
                "it glides to the slot on from the tail, away from the heading");
            CollectionAssert.IsEmpty(part.Called);
        }

        [Test]
        public void ALoneMember_NotInASnake_WalksToTheTailOfTheSnakeDealt()
        {
            var snake = Snake(1, 0, new Vector2Int(3, 2), new Vector2Int(2, 2));
            var loose = Loose(new Vector2Int(6, 6));

            var part = Deal(Meadow(Part(FormationShape.Snake, 3))).Part(0);

            Assert.AreSame(snake, part.Predecessor);
            Assert.AreSame(loose, part.Assignments.Last().Member);
            Assert.AreEqual(new Vector2Int(1, 2), part.Assignments.Last().Target);
            CollectionAssert.IsEmpty(part.Called);
        }

        [Test]
        public void APartNoSnakeIsLeftFor_IsARowCalledWhole()
        {
            var snake = Snake(1, 0, new Vector2Int(3, 2), new Vector2Int(2, 2), new Vector2Int(1, 2));

            var plan = Deal(Meadow(Part(FormationShape.Snake, 3), Part(FormationShape.Snake, 2)));

            var row = plan.Part(1);
            Assert.AreSame(snake, plan.Part(0).Predecessor);
            Assert.IsNull(row.Predecessor);
            Assert.IsNull(row.Heading, "laid out afresh: the service lines it up once its members come");
            CollectionAssert.IsEmpty(row.Assignments);
            Assert.AreEqual(2, row.Called.Count);
            CollectionAssert.IsEmpty(row.Called.Intersect(plan.Part(0).Slots), "clear of the snake");
        }

        [Test]
        public void TwoTails_NeverGrowOntoTheSameSlot()
        {
            Snake(1, 0, new Vector2Int(3, 2), new Vector2Int(2, 2));
            Snake(2, 0, new Vector2Int(3, 3), new Vector2Int(2, 3));

            var plan = Deal(Meadow(Part(FormationShape.Snake, 3), Part(FormationShape.Snake, 3)));

            var slots = plan.Part(0).Slots.Concat(plan.Part(1).Slots).ToList();
            Assert.AreEqual(6, slots.Count);
            Assert.AreEqual(6, slots.Distinct().Count());
            Assert.AreEqual(2, plan.CalledCount, "one grown on to each");
        }

        [Test]
        public void ASnakeOfToughs_IsNoSnakeToDealFrom()
        {
            var toughs = new StandingFormation { Id = 1, Shape = FormationShape.Snake, Heading = 0, Armoured = true };
            foreach (var slot in new[] { new Vector2Int(3, 2), new Vector2Int(2, 2) })
            {
                var tough = new ToughBalloonModel(new BalloonModelConfig(BalloonType.Tough, hitsToPop: 1));
                _grid.Place(tough, null, slot);
                toughs.MemberList.Add(tough);
            }

            _standing.Add(toughs);
            var loose = Loose(new Vector2Int(5, 5), new Vector2Int(6, 6));

            var plan = Deal(Meadow(Part(FormationShape.Snake, 2)));

            Assert.IsNull(plan.Part(0).Predecessor);
            CollectionAssert.AreEqual(loose, plan.Part(0).Assignments.Select(a => a.Member));
        }

        [Test]
        public void WithNoSnakesStanding_TheTemplateIsDealtFromTheUnbreakablesAlone()
        {
            Loose(new Vector2Int(2, 2), new Vector2Int(3, 3));
            var plan = new TemplatePlan();

            Assert.IsTrue(new TemplateSelector().TryPick(_grid, new[] { Meadow(Part(FormationShape.Snake, 2)) }, Query(),
                _members, _settings, _ => 0, () => 0f, plan), "no list of formations given");

            Assert.AreEqual(2, plan.Part(0).Assignments.Count);
        }

        [Test]
        public void ASnakeDealtToThreeParts_LeavesEachRemainderLeadingAwayFromThePartItWasCutFrom()
        {
            // Heading east, then bending: the last three go west, then south-west.
            var snake = Snake(1, 0, new Vector2Int(5, 2), new Vector2Int(4, 2), new Vector2Int(3, 2),
                new Vector2Int(2, 3), new Vector2Int(1, 3), new Vector2Int(1, 4));
            var members = snake.MemberList;

            var plan = Deal(Meadow(Part(FormationShape.Snake, 3), Part(FormationShape.Snake, 2), Part(FormationShape.Snake, 1)));

            Assert.AreSame(snake, plan.Part(0).Predecessor);
            Assert.AreEqual(0, plan.Part(0).Heading);
            CollectionAssert.AreEqual(members.Take(3), plan.Part(0).Assignments.Select(a => a.Member));
            Assert.AreEqual(2, plan.Part(1).Heading, "its old tail leads, on the way the line ran out");
            CollectionAssert.AreEqual(new[] { members[5], members[4] }, plan.Part(1).Assignments.Select(a => a.Member));
            Assert.AreEqual(0, plan.Part(2).Heading, "the one left over heads east, away from the two cut from it");
            Assert.AreSame(members[3], plan.Part(2).Assignments.Single().Member);
            Assert.AreEqual(0, plan.CalledCount);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ATailGrowing_ThatWouldCloseAShotWall_IsRefused_ButDealsWhereItLeavesAGap(bool wallsTheEastEnd)
        {
            // Row 2: unbreakables outside the plan at both edges, the snake between them with one slot open at its
            // tail. Growing into it links the west edge to the east, unless the east end is open.
            Outsider(new Vector2Int(0, 2));
            Outsider(new Vector2Int(1, 2));
            Outsider(new Vector2Int(5, 2));
            if (wallsTheEastEnd)
            {
                Outsider(new Vector2Int(6, 2));
            }

            Snake(1, 0, new Vector2Int(4, 2), new Vector2Int(3, 2));
            var dealt = TryDeal(Meadow(Part(FormationShape.Snake, 3)), out var plan);

            Assert.AreEqual(!wallsTheEastEnd, dealt);
            if (dealt)
            {
                CollectionAssert.AreEqual(new[] { new Vector2Int(2, 2) }, plan.Part(0).Called);
            }
        }

        [Test]
        public void ASnakeWithAGapBeforeItsTail_GrowsBackTheWayItHeads()
        {
            // The member between the last two popped: they are no neighbours, so the heading says where to grow.
            var snake = Snake(1, 0, new Vector2Int(4, 2), new Vector2Int(3, 2), new Vector2Int(1, 2));

            var part = Deal(Meadow(Part(FormationShape.Snake, 4))).Part(0);

            CollectionAssert.AreEqual(snake.MemberList, part.Assignments.Select(a => a.Member));
            CollectionAssert.AreEqual(new[] { new Vector2Int(0, 2) }, part.Called, "on west, behind the tail");
        }

        private FormationTemplate Meadow(params FormationPart[] parts)
        {
            return new FormationTemplate("Snakes", FormationScenarios.Meadow, 1, 1f, parts);
        }

        private static TemplateQuery Query()
        {
            return new TemplateQuery(ScenarioKind.Ground, 5, 8, null);
        }

        private TemplatePlan Deal(FormationTemplate template, float random = 0f)
        {
            Assert.IsTrue(TryDeal(template, out var plan, random), "the template is dealt");
            return plan;
        }

        private bool TryDeal(FormationTemplate template, out TemplatePlan plan, float random = 0f)
        {
            plan = new TemplatePlan();
            return new TemplateSelector().TryPick(_grid, new[] { template }, Query(), _members, _settings, _ => 0,
                () => random, plan, _standing);
        }

        // A snake standing on the board, its members head first on slots, heading as given.
        private StandingFormation Snake(int id, int heading, params Vector2Int[] slots)
        {
            var snake = new StandingFormation { Id = id, Shape = FormationShape.Snake, Heading = heading };
            foreach (var member in Loose(slots))
            {
                snake.MemberList.Add(member);
            }

            _standing.Add(snake);
            return snake;
        }

        private void Outsider(Vector2Int slot)
        {
            _grid.Place(new UnbreakableBalloonModel(new BalloonModelConfig()), null, slot);
        }

        private UnbreakableBalloonModel Loose(Vector2Int slot)
        {
            return Loose(new[] { slot })[0];
        }

        private UnbreakableBalloonModel[] Loose(params Vector2Int[] slots)
        {
            var added = new UnbreakableBalloonModel[slots.Length];
            for (var i = 0; i < slots.Length; i++)
            {
                added[i] = new UnbreakableBalloonModel(new BalloonModelConfig());
                _grid.Place(added[i], null, slots[i]);
                _members.Add(added[i]);
            }

            return added;
        }
    }
}
