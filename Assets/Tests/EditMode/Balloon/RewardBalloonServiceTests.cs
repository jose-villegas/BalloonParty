using System.Collections.Generic;
using System.Reflection;
using BalloonParty.Balloon.Reward;
using BalloonParty.Balloon.Spawner;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Level;
using BalloonParty.Game.Assist;
using BalloonParty.Game.Health;
using BalloonParty.Game.Level;
using BalloonParty.Game.Upgrades;
using BalloonParty.Shared;
using NSubstitute;
using NUnit.Framework;
using UniRx;

namespace BalloonParty.Tests.Balloon
{
    [TestFixture]
    public class RewardBalloonServiceTests
    {
        private const int StartingHearts = 3;
        private const int Required = 100;
        private const int Cooldown = 4;
        private const int RollEvery = 3;

        private static readonly string[] Colors = { "Red", "Blue", "Purple" };
        private static readonly float[] Empty = new float[0];
        private static readonly float[] HeartChances = { 0.4f, 0.3f, 0.2f, 0.12f, 0.06f };
        private static readonly float[] GoldenChances = { 0.35f, 0.2f, 0.1f };

        private readonly Dictionary<string, int> _progress = new();

        private IRewardBalloonSettings _settings;
        private ILevelProgress _levelProgress;
        private ILevelParameters _level;
        private ReactiveProperty<int> _levelNumber;
        private ReactiveProperty<LevelUpPhase> _phase;
        private ReactiveProperty<int> _hearts;
        private IActiveLevelParameters _levelParams;
        private IPlayerHealth _health;
        private IPlayerNeed _need;
        private IAssistSettings _assist;
        private IWeaponStats _weapon;
        private INukeOddsSettings _nukeSettings;
        private INukeOdds _nukeOdds;
        private ISpawnClock _spawnClock;
        private RewardBalloonService _service;
        // The spawn clock's seconds on the level, read once a line, and how far each line moves it.
        private float _clockSeconds;
        private float _lineSeconds;
        private float _roll;
        private int _draws;

        [SetUp]
        public void SetUp()
        {
            _settings = Substitute.For<IRewardBalloonSettings>();
            _settings.PurpleGoldenAtCompletion.Returns(0.75f);
            _settings.PurpleRollEveryLines.Returns(1);
            // A sure single golden and no purple hearts by default, so a golden test sees only the golden; a purple
            // roll test sets its own lists (UsePurple).
            _settings.PurpleGoldenChances.Returns(new[] { 1f });
            _settings.PurpleHeartChances.Returns(Empty);
            _settings.HeartChanceMissingOne.Returns(0.04f);
            _settings.HeartChanceMissingTwo.Returns(0.12f);
            _settings.HeartCooldownSeconds.Returns(Cooldown);
            _settings.GoldenAtCompletion.Returns(0.75f);

            _levelNumber = new ReactiveProperty<int>(1);
            // As the spawn clock does, each level counts from 0; subscribed before the service, so it is 0 by the
            // time the service forgets the level.
            _clockSeconds = 0f;
            _lineSeconds = 1f;
            _levelNumber.Subscribe(_ => _clockSeconds = 0f);
            _spawnClock = Substitute.For<ISpawnClock>();
            _spawnClock.SecondsOnLevel.Returns(_ => _clockSeconds += _lineSeconds);
            _phase = new ReactiveProperty<LevelUpPhase>(LevelUpPhase.Playing);
            _progress.Clear();
            _levelProgress = Substitute.For<ILevelProgress>();
            _levelProgress.Level.Returns(_levelNumber);
            _levelProgress.Phase.Returns(_phase);
            _levelProgress.GetRequiredPoints().Returns(Required);
            _levelProgress.GetProgress(Arg.Any<string>())
                .Returns(call => _progress.TryGetValue(call.Arg<string>(), out var p) ? p : 0);

            _level = Substitute.For<ILevelParameters>();
            _level.AllowedColors.Returns(Colors);
            _level.IsExtraColorLevel.Returns(true);
            _levelParams = Substitute.For<IActiveLevelParameters>();
            _levelParams.Current.Returns(_level);

            _hearts = new ReactiveProperty<int>(StartingHearts);
            _health = Substitute.For<IPlayerHealth>();
            _health.Current.Returns(_hearts);
            _health.Max.Returns(StartingHearts);
            _need = Substitute.For<IPlayerNeed>();
            var pity = Substitute.For<IPitySettings>();
            pity.GrowthPerMiss.Returns(0.5f);
            pity.MaxChance.Returns(0.5f);
            _assist = Substitute.For<IAssistSettings>();
            _weapon = Substitute.For<IWeaponStats>();
            _assist.HeartPity.Returns(pity);

            // Only a catalogue with a Nuke entry reaches these; the odds read 0 until a test raises them.
            _nukeSettings = Substitute.For<INukeOddsSettings>();
            _nukeSettings.FromLevel.Returns(1);
            _nukeSettings.PerLevel.Returns(1);
            _nukeSettings.CooldownLines.Returns(3);
            _nukeOdds = Substitute.For<INukeOdds>();

            _roll = 1f;
            _draws = 0;
            _service = CreateService(BalloonType.Golden, BalloonType.Heart);
        }

        [TearDown]
        public void TearDown()
        {
            _service.Dispose();
        }

        [Test]
        public void Golden_PurpleLevelBelowTheThreshold_NotDue()
        {
            SetCompletion(0.7f);

            Assert.IsFalse(_service.TryTakeDue(out _));
        }

        [Test]
        public void Golden_PurpleLevelAtTheThreshold_Due()
        {
            SetCompletion(0.75f);

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Golden, type);
        }

        // With the single golden of an ordinary level off (OrdinaryGoldenEveryLevels 0, as the fixture leaves it).
        [Test]
        public void Golden_NormalLevel_NeverDue()
        {
            _level.IsExtraColorLevel.Returns(false);
            SetCompletion(0.95f);

            Assert.IsFalse(_service.TryTakeDue(out _));
        }

        [Test]
        public void OrdinaryGolden_ACheckLevelWinsItsRoll_OneComesAtTheThreshold()
        {
            UseOrdinaryGolden(level: 10, roll: 0.3f);
            SetCompletion(0.7f);
            Assert.IsFalse(_service.TryTakeDue(out _), "below the threshold");

            SetCompletion(0.8f);
            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Golden, type);
        }

        [Test]
        public void OrdinaryGolden_ACheckLevelLosesItsRoll_NoneThisLevel()
        {
            UseOrdinaryGolden(level: 5, roll: 0.5f);
            SetCompletion(0.8f);

            Assert.IsFalse(LinesUntilDue(20));
        }

        // One roll a level: a lost roll on the first line isn't tried again on the next.
        [Test]
        public void OrdinaryGolden_RollsOnceALevel()
        {
            UseOrdinaryGolden(level: 5, roll: 0.5f);
            _service.TryTakeDue(out _);

            _roll = 0f;
            SetCompletion(0.8f);

            Assert.IsFalse(LinesUntilDue(20));
        }

        [Test]
        public void OrdinaryGolden_NotACheckLevel_NeverRolls()
        {
            UseOrdinaryGolden(level: 7, roll: 0f);
            SetCompletion(0.95f);

            Assert.IsFalse(LinesUntilDue(20));
            Assert.AreEqual(0, _draws);
        }

        // Off a purple level the golden is a single one: once it has come and gone, no other follows.
        [Test]
        public void OrdinaryGolden_IsASingleOne()
        {
            UseOrdinaryGolden(level: 5, roll: 0f);
            SetCompletion(0.8f);
            Assert.IsTrue(_service.TryTakeDue(out _));
            _service.Placed(BalloonType.Golden)();

            Assert.IsFalse(LinesUntilDue(20));
        }

        [Test]
        public void OrdinaryGolden_TheNextCheckLevelRollsAgain()
        {
            UseOrdinaryGolden(level: 5, roll: 0.5f);
            SetCompletion(0.8f);
            Assert.IsFalse(_service.TryTakeDue(out _));

            _levelNumber.Value = 10;
            _roll = 0.3f;

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Golden, type);
        }

        // The sure level is the player's first golden balloon: no roll, so even the worst roll brings it.
        [Test]
        public void SureGolden_ItsLevelAlwaysBringsOne_WithoutARoll()
        {
            UseOrdinaryGolden(level: 5, roll: 0.99f);
            _settings.SureGoldenLevel.Returns(5);
            SetCompletion(0.8f);

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Golden, type);
            Assert.AreEqual(0, _draws);
        }

        // The player's first golden balloon comes early, with the level still ahead of them.
        [Test]
        public void SureGolden_ComesEarly_AtItsOwnCompletion()
        {
            UseOrdinaryGolden(level: 5, roll: 0.99f);
            _settings.SureGoldenLevel.Returns(5);
            _settings.SureGoldenAtCompletion.Returns(0.1f);
            SetCompletion(0.05f);

            Assert.IsFalse(_service.TryTakeDue(out _));

            SetCompletion(0.12f);

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Golden, type);
        }

        // The early completion is the sure level's alone: a rolled one still waits for the usual completion.
        [Test]
        public void ARolledGolden_StillWaitsForTheUsualCompletion()
        {
            UseOrdinaryGolden(level: 10, roll: 0f);
            _settings.SureGoldenLevel.Returns(5);
            _settings.SureGoldenAtCompletion.Returns(0.1f);
            SetCompletion(0.12f);

            Assert.IsFalse(_service.TryTakeDue(out _));
        }

        [Test]
        public void SureGolden_OtherCheckLevelsStillRoll()
        {
            UseOrdinaryGolden(level: 10, roll: 0.99f);
            _settings.SureGoldenLevel.Returns(5);
            SetCompletion(0.8f);

            Assert.IsFalse(LinesUntilDue(20));
        }

        [Test]
        public void SureGolden_IsASingleOne()
        {
            UseOrdinaryGolden(level: 5, roll: 0.99f);
            _settings.SureGoldenLevel.Returns(5);
            SetCompletion(0.8f);
            Assert.IsTrue(_service.TryTakeDue(out _));
            _service.Placed(BalloonType.Golden)();

            Assert.IsFalse(LinesUntilDue(20));
        }

        [TestCase(5, 5, true)]
        [TestCase(5, 10, true)]
        [TestCase(5, 4, false)]
        [TestCase(5, 6, false)]
        [TestCase(0, 5, false)]
        [TestCase(5, 0, false)]
        public void IsOrdinaryGoldenLevel_EveryNthLevel(int every, int level, bool expected)
        {
            _settings.OrdinaryGoldenEveryLevels.Returns(every);
            var golden = PlatedRewardTuning.Golden(_settings);

            Assert.AreEqual(expected, PlatedRewardSchedule.IsOrdinaryLevel(in golden, level));
        }

        [Test]
        public void Golden_OutsidePlaying_NotDue()
        {
            SetCompletion(0.9f);
            _phase.Value = LevelUpPhase.Pending;

            Assert.IsFalse(_service.TryTakeDue(out _));
        }

        [Test]
        public void Golden_NotPlaced_StaysDue()
        {
            SetCompletion(0.8f);

            Assert.IsTrue(_service.TryTakeDue(out _));
            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Golden, type);
        }

        [Test]
        public void Golden_OncePerLevel_EvenAfterItLeaves()
        {
            SetCompletion(0.8f);
            _service.TryTakeDue(out _);
            var left = _service.Placed(BalloonType.Golden);
            left();

            Assert.IsFalse(_service.TryTakeDue(out _));
        }

        [Test]
        public void Golden_NextLevel_DueAgain()
        {
            SetCompletion(0.8f);
            _service.TryTakeDue(out _);
            _service.Placed(BalloonType.Golden)();

            _levelNumber.Value = 2;

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Golden, type);
        }

        [Test]
        public void Golden_StillOnTheBoardIntoTheNextLevel_NotDueUntilItLeaves()
        {
            SetCompletion(0.8f);
            _service.TryTakeDue(out _);
            var left = _service.Placed(BalloonType.Golden);
            _levelNumber.Value = 2;

            Assert.IsFalse(_service.TryTakeDue(out _));
            left();
            Assert.IsTrue(_service.TryTakeDue(out _));
        }

        [Test]
        public void Golden_AfterRunReset_DueAgain()
        {
            SetCompletion(0.8f);
            _service.TryTakeDue(out _);
            _service.Placed(BalloonType.Golden);

            _service.ResetRun(1);

            Assert.IsTrue(_service.TryTakeDue(out _));
        }

        [Test]
        public void PurpleGolden_BelowItsCompletion_NeitherRollsNorCounts()
        {
            UsePurple(GoldenChances, Empty);
            _roll = 0f;
            SetCompletion(0.74f);

            Assert.IsFalse(LinesUntilDue(6));
            Assert.AreEqual(0, _draws);

            SetCompletion(0.8f);

            Assert.AreEqual(1, FirstDueLine(BalloonType.Golden, 5), "the first line at its completion rolls");
        }

        [TestCase(0.34f, true)]
        [TestCase(0.35f, false)]
        public void PurpleGolden_FirstLineAtItsCompletion_RollsAgainstTheFirstChance(float roll, bool due)
        {
            UsePurple(GoldenChances, Empty);
            _roll = roll;
            SetCompletion(0.8f);

            Assert.AreEqual(due, _service.TryTakeDue(out var type));
            if (due)
            {
                Assert.AreEqual(BalloonType.Golden, type);
            }
        }

        [Test]
        public void PurpleGolden_LostRoll_RollsAgainEveryNthLine()
        {
            UsePurple(GoldenChances, Empty);
            _roll = 1f;
            SetCompletion(0.8f);
            var expectedDraws = new[] { 1, 1, 1, 2, 2, 2, 3 };

            for (var line = 0; line < expectedDraws.Length; line++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _), $"line {line + 1}");
                Assert.AreEqual(expectedDraws[line], _draws, $"draws after line {line + 1}");
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void PurpleGolden_EachRoll_JustUnderItsEntryOfTheList_Wins(int placed)
        {
            UsePurple(GoldenChances, Empty);
            PlaceGoldens(placed);
            SkipToTheNextRoll(placed);
            _roll = GoldenChances[placed] - 0.001f;

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Golden, type);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void PurpleGolden_EachRoll_AtItsEntryOfTheList_Loses(int placed)
        {
            UsePurple(GoldenChances, Empty);
            PlaceGoldens(placed);
            SkipToTheNextRoll(placed);
            _roll = GoldenChances[placed];

            Assert.IsFalse(_service.TryTakeDue(out _));
        }

        [Test]
        public void PurpleGolden_ThreeAtMost_ACertainRollForAFourthBringsNone()
        {
            UsePurple(GoldenChances, Empty);
            PlaceGoldens(3);
            _roll = 0f;

            Assert.IsFalse(LinesUntilDue(30));
        }

        [Test]
        public void PurpleGolden_WonRoll_StaysDueEveryLineWithoutRollingAgain()
        {
            UsePurple(GoldenChances, Empty);
            _roll = 0f;
            SetCompletion(0.8f);
            Assert.IsTrue(_service.TryTakeDue(out _));

            _roll = 1f;
            for (var line = 0; line < 6; line++)
            {
                Assert.IsTrue(_service.TryTakeDue(out var type), $"line {line + 1} after the win");
                Assert.AreEqual(BalloonType.Golden, type);
            }

            Assert.AreEqual(1, _draws);
        }

        [Test]
        public void PurpleGolden_WhileOneIsOnTheBoard_LinesDontCountOrRoll()
        {
            UsePurple(GoldenChances, Empty);
            _roll = 0f;
            SetCompletion(0.8f);
            Assert.IsTrue(_service.TryTakeDue(out _));
            var left = _service.Placed(BalloonType.Golden);

            Assert.IsFalse(LinesUntilDue(10));
            Assert.AreEqual(1, _draws, "only the roll that won");
            left();

            Assert.AreEqual(RollEvery, FirstDueLine(BalloonType.Golden, 10), "the count starts over once it's gone");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PurpleGolden_NewLevelOrRunReset_ForgetsWhatWasOwed(bool runReset)
        {
            UsePurple(GoldenChances, Empty);
            _roll = 0f;
            SetCompletion(0.8f);
            Assert.IsTrue(_service.TryTakeDue(out _));

            StartOver(runReset);
            SetCompletion(0.5f);

            Assert.IsFalse(LinesUntilDue(10));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PurpleGolden_NewLevelOrRunReset_CountsPlacedStartOverAndTheFirstLineRolls(bool runReset)
        {
            UsePurple(GoldenChances, Empty);
            PlaceGoldens(1);

            StartOver(runReset);
            _roll = GoldenChances[0] - 0.001f;

            Assert.IsTrue(_service.TryTakeDue(out _), "the first chance, on the first line, not the second's");
        }

        [TestCase(0.39f, true)]
        [TestCase(0.4f, false)]
        public void PurpleHeart_FirstLineAtFullHearts_RollsAgainstTheFirstChance(float roll, bool due)
        {
            UsePurple(Empty, HeartChances);
            _roll = roll;

            Assert.AreEqual(due, _service.TryTakeDue(out var type));
            if (due)
            {
                Assert.AreEqual(BalloonType.Heart, type);
            }
        }

        [Test]
        public void PurpleHeart_LostRoll_RollsAgainEveryNthLine()
        {
            UsePurple(Empty, HeartChances);
            _roll = 1f;
            var expectedDraws = new[] { 1, 1, 1, 2, 2, 2, 3 };

            for (var line = 0; line < expectedDraws.Length; line++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _), $"line {line + 1}");
                Assert.AreEqual(expectedDraws[line], _draws, $"draws after line {line + 1}");
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void PurpleHeart_EachRoll_JustUnderItsEntryOfTheList_Wins(int placed)
        {
            UsePurple(Empty, HeartChances);
            PlaceHearts(placed);
            SkipToTheNextRoll(placed);
            _roll = HeartChances[placed] - 0.001f;

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Heart, type);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void PurpleHeart_EachRoll_AtItsEntryOfTheList_Loses(int placed)
        {
            UsePurple(Empty, HeartChances);
            PlaceHearts(placed);
            SkipToTheNextRoll(placed);
            _roll = HeartChances[placed];

            Assert.IsFalse(_service.TryTakeDue(out _));
        }

        [Test]
        public void PurpleHeart_FiveAtMost_ACertainRollForASixthBringsNone()
        {
            UsePurple(Empty, HeartChances);
            PlaceHearts(5);
            _roll = 0f;

            Assert.IsFalse(HeartWithin(30));
        }

        [Test]
        public void PurpleHeart_ACertainChance_WinsWithoutADraw()
        {
            UsePurple(Empty, new[] { 1f });
            _roll = 1f;

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Heart, type);
            Assert.AreEqual(0, _draws);
        }

        [Test]
        public void PurpleHeart_WonRoll_StaysDueEveryLineWithoutRollingAgain()
        {
            UsePurple(Empty, HeartChances);
            _roll = 0f;
            Assert.IsTrue(_service.TryTakeDue(out _));

            _roll = 1f;
            for (var line = 0; line < 6; line++)
            {
                Assert.IsTrue(_service.TryTakeDue(out var type), $"line {line + 1} after the win");
                Assert.AreEqual(BalloonType.Heart, type);
            }

            Assert.AreEqual(1, _draws);
        }

        [Test]
        public void PurpleHeart_WhileOneIsOnTheBoard_LinesDontCountOrRoll()
        {
            UsePurple(Empty, HeartChances);
            _roll = 0f;
            Assert.IsTrue(_service.TryTakeDue(out _));
            var left = _service.Placed(BalloonType.Heart);

            Assert.IsFalse(HeartWithin(10));
            Assert.AreEqual(1, _draws, "only the roll that won");
            left();

            Assert.AreEqual(RollEvery, FirstDueLine(BalloonType.Heart, 10), "the count starts over once it's gone");
        }

        [Test]
        public void PurpleHeart_HurtAndTheCooldown_DoNotApplyOnPurple()
        {
            UsePurple(Empty, HeartChances);
            _hearts.Value = 1;
            PlaceHearts(1);

            Assert.AreEqual(RollEvery, FirstDueLine(BalloonType.Heart, 10), "sooner than the off-purple cooldown");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PurpleHeart_NewLevelOrRunReset_ForgetsWhatWasOwedAndTheFirstLineRolls(bool runReset)
        {
            UsePurple(Empty, HeartChances);
            _roll = 0f;
            Assert.IsTrue(_service.TryTakeDue(out _));

            StartOver(runReset);
            _roll = 1f;

            Assert.IsFalse(_service.TryTakeDue(out _), "what the last level won is gone");
            Assert.AreEqual(2, _draws, "and this line rolled afresh");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PurpleHeart_NewLevelOrRunReset_CountsPlacedStartOver(bool runReset)
        {
            UsePurple(Empty, HeartChances);
            PlaceHearts(1);

            StartOver(runReset);
            _roll = HeartChances[0] - 0.001f;

            Assert.IsTrue(_service.TryTakeDue(out _), "the first chance, on the first line, not the second's");
        }

        [Test]
        public void PurpleRolls_TheGoldenTakesTheLine_TheHeartRollsOnTheNextAndWasNotCounted()
        {
            UsePurple(GoldenChances, HeartChances);
            _roll = 0f;
            SetCompletion(0.8f);

            Assert.IsTrue(_service.TryTakeDue(out var first));
            Assert.AreEqual(BalloonType.Golden, first);
            Assert.AreEqual(1, _draws, "the golden's roll alone");
            _service.Placed(BalloonType.Golden);

            Assert.IsTrue(_service.TryTakeDue(out var second), "the heart's first roll, still on its first line");
            Assert.AreEqual(BalloonType.Heart, second);
        }

        [Test]
        public void PurpleRolls_OneOfEachOnTheBoard_NothingMoreIsDue()
        {
            UsePurple(GoldenChances, HeartChances);
            _roll = 0f;
            SetCompletion(0.8f);

            _service.TryTakeDue(out _);
            _service.Placed(BalloonType.Golden);
            _service.TryTakeDue(out _);
            _service.Placed(BalloonType.Heart);

            Assert.IsFalse(_service.TryTakeDue(out _), "one of each on the board, nothing more");
        }

        [Test]
        public void PurpleRolls_NoGoldenEntry_TheHeartStillRolls()
        {
            UsePurple(GoldenChances, HeartChances);
            _service.Dispose();
            _service = CreateService(BalloonType.Heart);
            _roll = 0f;
            SetCompletion(0.9f);

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Heart, type);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PurpleRolls_NoListsConfigured_NothingIsDueAndNothingThrows(bool nullLists)
        {
            _roll = 0f;
            UsePurple(nullLists ? null : Empty, nullLists ? null : Empty);
            SetCompletion(1f);

            Assert.DoesNotThrow(() => Assert.IsFalse(LinesUntilDue(10) || HeartWithin(10)));
        }

        [Test]
        public void Heart_FullHearts_NeverDue()
        {
            _level.IsExtraColorLevel.Returns(false);
            _roll = 0f;

            for (var i = 0; i < 20; i++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _));
            }
        }

        [Test]
        public void Heart_PastTheMaxFromExtraHearts_NeverDueOffPurple()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = StartingHearts + 2;
            _roll = 0f;

            for (var i = 0; i < Cooldown * 3; i++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _));
            }
        }

        [Test]
        public void Heart_PendingButExtraHeartsPutItPastTheMax_NoLongerDue()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = StartingHearts - 1;
            _roll = 0f;
            Assert.IsTrue(_service.TryTakeDue(out _));

            _hearts.Value = StartingHearts + 1;

            Assert.IsFalse(_service.TryTakeDue(out _));
        }

        // Party Favors: 25% a stack. Each case's draw loses at the plain chance and wins at the raised one.
        [Test]
        public void PartyFavors_RaisesAnOrdinaryLevelsRoll()
        {
            UseOrdinaryGolden(level: 10, roll: 0.45f);
            _weapon.RewardBalloonOdds.Returns(0.25f);
            SetCompletion(0.8f);

            Assert.IsTrue(LinesUntilDue(1), "40% x 1.25 = 50%");
        }

        [Test]
        public void PartyFavors_RaisesAPurpleLevelsRoll()
        {
            UsePurple(new[] { 0.35f }, Empty);
            _weapon.RewardBalloonOdds.Returns(0.25f);
            _roll = 0.4f;
            SetCompletion(0.8f);

            Assert.IsTrue(_service.TryTakeDue(out var type), "35% x 1.25 = 43.75%");
            Assert.AreEqual(BalloonType.Golden, type);
        }

        [Test]
        public void PartyFavors_RaisesTheHeartsRoll()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = StartingHearts - 1;
            _weapon.RewardBalloonOdds.Returns(1f);
            _roll = 0.06f;

            Assert.IsTrue(_service.TryTakeDue(out var type), "4% x 2 = 8%");
            Assert.AreEqual(BalloonType.Heart, type);
        }

        [Test]
        public void PartyFavors_ReadLive_SoACardPickedMidLevelAppliesOnTheNextRoll()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = StartingHearts - 1;
            _roll = 0.06f;
            Assert.IsFalse(_service.TryTakeDue(out _), "4%");

            _weapon.RewardBalloonOdds.Returns(1f);
            Assert.IsTrue(_service.TryTakeDue(out _), "8%");
        }

        [Test]
        public void Heart_MissingOne_RollUnderTheChance_Due()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = StartingHearts - 1;
            _roll = 0.039f;

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Heart, type);
        }

        // 4% a second missing one heart: a line two seconds after the one before rolls 8%, half a second after 2%.
        [TestCase(2f, 0.079f, true)]
        [TestCase(2f, 0.081f, false)]
        [TestCase(0.5f, 0.019f, true)]
        [TestCase(0.5f, 0.021f, false)]
        public void Heart_RollsForTheSecondsSinceTheLineBefore(float lineSeconds, float roll, bool due)
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = StartingHearts - 1;
            _lineSeconds = lineSeconds;
            _roll = roll;

            Assert.AreEqual(due, _service.TryTakeDue(out _));
        }

        [Test]
        public void Heart_NewLevel_FirstLineRollsForTheSecondsSinceTheLevelBegan()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = StartingHearts - 1;
            _roll = 0.1f;
            Assert.IsFalse(_service.TryTakeDue(out _), "4%");

            _levelNumber.Value++;
            _lineSeconds = 3f;

            Assert.IsTrue(_service.TryTakeDue(out _), "three seconds into the level: 12%");
        }

        [Test]
        public void Heart_InNeed_PityBuildsPerSecond_NotPerLine()
        {
            // The last heart, 12% a second. Half-second lines roll half of it, and each miss at full need adds a
            // quarter of the 12% to the rate.
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = 1;
            _need.Need.Returns(1f);
            _lineSeconds = 0.5f;
            _roll = 0.085f;

            Assert.IsFalse(_service.TryTakeDue(out _), "6%");
            Assert.IsFalse(_service.TryTakeDue(out _), "7.5%");
            Assert.IsTrue(_service.TryTakeDue(out _), "9%");
        }

        [Test]
        public void Heart_InNeed_EachLineRolledWithoutOne_RaisesTheNextLinesChance()
        {
            // The last heart: 12% a second from the settings, a line a second, and each miss at full need adds half
            // of that.
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = 1;
            _need.Need.Returns(1f);
            _roll = 0.2f;

            Assert.IsFalse(_service.TryTakeDue(out _), "12%");
            Assert.IsFalse(_service.TryTakeDue(out _), "18%");
            Assert.IsTrue(_service.TryTakeDue(out var type), "24%");
            Assert.AreEqual(BalloonType.Heart, type);
        }

        [Test]
        public void Heart_OutOfNeed_LinesWithoutOne_KeepTheChance()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = 1;
            _roll = 0.2f;

            for (var i = 0; i < 10; i++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _));
            }
        }

        [Test]
        public void Heart_MissingOne_RollAtTheChance_NotDue()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = StartingHearts - 1;
            _roll = 0.04f;

            Assert.IsFalse(_service.TryTakeDue(out _));
        }

        [Test]
        public void Heart_WhileOneIsOnTheBoard_NotDue()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = 1;
            _roll = 0f;
            _service.TryTakeDue(out _);
            _service.Placed(BalloonType.Heart);

            for (var i = 0; i < Cooldown * 3; i++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _));
            }
        }

        [Test]
        public void Heart_AfterItLeaves_WaitsTheCooldownSeconds_NotLines()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = 1;
            _lineSeconds = 0.5f;
            _roll = 0f;
            _service.TryTakeDue(out _);
            _service.Placed(BalloonType.Heart)();

            for (var i = 1; i < Cooldown * 2; i++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _), $"half-second line {i} of the cooldown");
            }

            Assert.IsTrue(_service.TryTakeDue(out _));
        }

        [Test]
        public void Heart_AfterItLeaves_WaitsTheCooldown()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = 1;
            _roll = 0f;
            _service.TryTakeDue(out _);
            _service.Placed(BalloonType.Heart)();

            for (var i = 1; i < Cooldown; i++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _), $"line {i} of the cooldown");
            }

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Heart, type);
        }

        [Test]
        public void Heart_LeaveCallbackFromBeforeARunReset_IsIgnored()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = 1;
            _roll = 0f;
            _service.TryTakeDue(out _);
            var staleLeft = _service.Placed(BalloonType.Heart);

            _service.ResetRun(1);
            _service.TryTakeDue(out _);
            _service.Placed(BalloonType.Heart);
            staleLeft();

            for (var i = 0; i < Cooldown * 3; i++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _), "the new run's heart is still on the board");
            }
        }

        [Test]
        public void Heart_RunReset_FirstLineCanRoll()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = 1;
            _roll = 0f;
            _service.TryTakeDue(out _);
            _service.Placed(BalloonType.Heart)();

            _service.ResetRun(1);

            Assert.IsTrue(_service.TryTakeDue(out _));
        }

        [Test]
        public void Heart_RunReset_ClearsThePity()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = 1;
            _need.Need.Returns(1f);
            _roll = 0.2f;
            _service.TryTakeDue(out _);
            _service.TryTakeDue(out _);

            _service.ResetRun(1);
            _clockSeconds = 0f;

            Assert.IsFalse(_service.TryTakeDue(out _), "a new run starts at the settings' 12%");
        }

        [Test]
        public void Heart_RolledButNotPlaced_StaysDueWithoutRollingAgain()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = StartingHearts - 1;
            _roll = 0f;
            Assert.IsTrue(_service.TryTakeDue(out _));

            _roll = 1f;

            Assert.IsTrue(_service.TryTakeDue(out var type), "the line that had no room for it owes it");
            Assert.AreEqual(BalloonType.Heart, type);
        }

        [Test]
        public void Heart_PendingButHealedToFull_NoLongerDue()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = StartingHearts - 1;
            _roll = 0f;
            _service.TryTakeDue(out _);

            _hearts.Value = StartingHearts;

            Assert.IsFalse(_service.TryTakeDue(out _));
            _hearts.Value = StartingHearts - 1;
            _roll = 1f;
            Assert.IsFalse(_service.TryTakeDue(out _), "the pending heart was dropped, so this line rolls afresh");
        }

        [Test]
        public void Heart_AnEarlierHeartsLeaveCallback_DoesNotClearTheOneOnTheBoard()
        {
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = 1;
            _roll = 0f;
            _service.TryTakeDue(out _);
            var firstLeft = _service.Placed(BalloonType.Heart);
            firstLeft();
            for (var i = 0; i < Cooldown; i++)
            {
                _service.TryTakeDue(out _);
            }

            _service.Placed(BalloonType.Heart);
            firstLeft();

            for (var i = 0; i < Cooldown * 3; i++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _), "the second heart is still on the board");
            }
        }

        [Test]
        public void NoCatalogueEntries_NothingIsEverDue()
        {
            _service.Dispose();
            _service = CreateService();
            _hearts.Value = 1;
            _roll = 0f;
            SetCompletion(0.9f);

            Assert.IsFalse(_service.TryTakeDue(out _));
        }

        [Test]
        public void Nuke_ChanceOne_ComesBeforeADueGolden()
        {
            UseNuke(BalloonType.Golden, BalloonType.Heart);
            SetCompletion(0.8f);

            Assert.IsTrue(_service.TryTakeDue(out var first));
            Assert.AreEqual(BalloonType.Nuke, first);
            _service.Placed(BalloonType.Nuke);

            Assert.IsTrue(_service.TryTakeDue(out var second), "the golden was only held back a line");
            Assert.AreEqual(BalloonType.Golden, second);
        }

        [Test]
        public void Nuke_ChanceZero_LeavesTheGoldenItsLine()
        {
            UseNuke(BalloonType.Golden);
            _nukeOdds.Chance.Returns(0f);
            SetCompletion(0.8f);

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Golden, type);
        }

        // Party Favors raises the nuke's roll like the others'. Its chance comes from trouble, so calm stays near 0.
        [Test]
        public void Nuke_PartyFavors_RaisesItsChance()
        {
            UseNuke();
            _nukeOdds.Chance.Returns(0.3f);
            _roll = 0.45f;
            _weapon.RewardBalloonOdds.Returns(1f);

            Assert.IsTrue(_service.TryTakeDue(out var type), "0.45 is under 0.3 doubled");
            Assert.AreEqual(BalloonType.Nuke, type);
        }

        [Test]
        public void Nuke_WithoutPartyFavors_TheSameDrawMisses()
        {
            UseNuke();
            _nukeOdds.Chance.Returns(0.3f);
            _roll = 0.45f;

            Assert.IsFalse(_service.TryTakeDue(out _), "0.45 misses 0.3");
        }

        // The default catalogue has no Nuke entry: the odds are never read, so a game without one draws as before.
        [Test]
        public void Nuke_NoCatalogueEntry_NothingNukeHappensAndNoExtraDraws()
        {
            _nukeOdds.Chance.Returns(1f);
            SetCompletion(0.8f);

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Golden, type);
            Assert.AreEqual(0, _draws);
            _nukeOdds.DidNotReceive().LinePassed();
            _ = _nukeOdds.DidNotReceive().Chance;
        }

        [Test]
        public void Nuke_OutsidePlaying_NotDueAndTheLineIsNotCounted()
        {
            UseNuke(BalloonType.Golden);
            _phase.Value = LevelUpPhase.Pending;

            Assert.IsFalse(_service.TryTakeDue(out _));
            _nukeOdds.DidNotReceive().LinePassed();
        }

        [Test]
        public void Nuke_EveryLinePlayed_TellsTheOddsALinePassed()
        {
            UseNuke(BalloonType.Nuke);
            _nukeOdds.Chance.Returns(0f);

            _service.TryTakeDue(out _);
            _service.TryTakeDue(out _);

            _nukeOdds.Received(2).LinePassed();
        }

        [Test]
        public void Nuke_OnTheBoard_NotDueAgainUntilItLeavesAndTheCooldownPasses()
        {
            UseNuke(BalloonType.Nuke);
            _nukeSettings.PerLevel.Returns(5);
            Assert.IsTrue(_service.TryTakeDue(out _));
            var left = _service.Placed(BalloonType.Nuke);

            for (var line = 0; line < 6; line++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _), $"line {line + 1} with it on the board");
            }

            left();

            Assert.IsTrue(_service.TryTakeDue(out var type), "long past the cooldown");
            Assert.AreEqual(BalloonType.Nuke, type);
        }

        [Test]
        public void Nuke_PlacedAndGone_NextRollWaitsTheCooldownLines()
        {
            UseNuke(BalloonType.Nuke);
            _nukeSettings.PerLevel.Returns(5);
            _service.TryTakeDue(out _);
            _service.Placed(BalloonType.Nuke)();

            Assert.IsFalse(_service.TryTakeDue(out _), "line 1");
            Assert.IsFalse(_service.TryTakeDue(out _), "line 2");
            Assert.IsTrue(_service.TryTakeDue(out var type), "line 3, the cooldown over");
            Assert.AreEqual(BalloonType.Nuke, type);
        }

        [Test]
        public void Nuke_NewLevel_ResetsThePerLevelCap_AndDropsOneStillOwed()
        {
            UseNuke(BalloonType.Nuke);
            _nukeSettings.CooldownLines.Returns(0);
            _service.TryTakeDue(out _);
            _service.Placed(BalloonType.Nuke)();
            Assert.IsFalse(_service.TryTakeDue(out _), "the level's one is placed");

            _levelNumber.Value = 2;

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Nuke, type);

            _levelNumber.Value = 3;
            _nukeOdds.Chance.Returns(0f);
            Assert.IsFalse(_service.TryTakeDue(out _), "the owed one went with its level");
        }

        [Test]
        public void Nuke_RunReset_FirstLineHasNoCooldown_AndAStaleLeaveIsIgnored()
        {
            UseNuke(BalloonType.Nuke);
            _service.TryTakeDue(out _);
            var staleLeft = _service.Placed(BalloonType.Nuke);

            _service.ResetRun(1);
            Assert.IsTrue(_service.TryTakeDue(out _), "no cooldown for a run's first");
            _service.Placed(BalloonType.Nuke);
            staleLeft();

            for (var line = 0; line < 6; line++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _), $"line {line + 1}, the new one is still up");
            }
        }

        [TestCase(3, 2, false)]
        [TestCase(3, 3, true)]
        [TestCase(1, 1, true)]
        public void Nuke_FromLevel_NothingBeforeIt(int fromLevel, int level, bool due)
        {
            UseNuke(BalloonType.Nuke);
            _nukeSettings.FromLevel.Returns(fromLevel);
            _levelNumber.Value = level;

            Assert.AreEqual(due, _service.TryTakeDue(out _));
        }

        [TestCase(0, 0f)]
        [TestCase(-1, 0f)]
        [TestCase(1, 0.04f)]
        [TestCase(2, 0.12f)]
        [TestCase(3, 0.12f)]
        public void HeartChance_ByMissingHearts(int missing, float expected)
        {
            Assert.AreEqual(expected, RewardBalloonService.HeartChance(_settings, missing), 1e-5f);
        }

        [TestCase(12, 1, 1f)]
        [TestCase(12, 13, 0.5f)]
        [TestCase(12, 25, 1f / 3f)]
        [TestCase(0, 25, 1f)]
        public void HeartRunEase_ByLevel(int halvedAfter, int level, float expected)
        {
            _settings.HeartChanceHalvedAfterLevels.Returns(halvedAfter);

            Assert.AreEqual(expected, RewardBalloonService.HeartRunEase(_settings, level), 1e-5f);
        }

        // 4% missing one heart, halved twelve levels in.
        [TestCase(0.019f, true)]
        [TestCase(0.02f, false)]
        public void Heart_LateInARun_TheRollIsEased(float roll, bool due)
        {
            _settings.HeartChanceHalvedAfterLevels.Returns(12);
            _levelNumber.Value = 13;
            _level.IsExtraColorLevel.Returns(false);
            _hearts.Value = StartingHearts - 1;
            _roll = roll;

            Assert.AreEqual(due, _service.TryTakeDue(out _));
        }

        // The purple list's first 40%, halved twelve levels in.
        [TestCase(0.19f, true)]
        [TestCase(0.2f, false)]
        public void PurpleHeart_LateInARun_TheRollIsEased(float roll, bool due)
        {
            _settings.HeartChanceHalvedAfterLevels.Returns(12);
            _levelNumber.Value = 13;
            UsePurple(Empty, HeartChances);
            _roll = roll;

            Assert.AreEqual(due, _service.TryTakeDue(out _));
        }

        [Test]
        public void LevelCompletion_CapsEachColourAtItsGoal()
        {
            _progress["Red"] = 300;
            _progress["Blue"] = 0;
            _progress["Purple"] = 50;

            Assert.AreEqual(0.5f, LevelCompletion.Of(_levelProgress, Colors), 1e-5f);
        }

        [Test]
        public void LevelCompletion_EveryGoalMet_IsOne()
        {
            SetCompletion(1f);

            Assert.AreEqual(1f, LevelCompletion.Of(_levelProgress, Colors), 1e-5f);
        }

        [Test]
        public void LevelCompletion_NoGoalOrNoColours_IsZero()
        {
            SetCompletion(1f);

            Assert.AreEqual(0f, LevelCompletion.Of(_levelProgress, new string[0]));
            _levelProgress.GetRequiredPoints().Returns(0);
            Assert.AreEqual(0f, LevelCompletion.Of(_levelProgress, Colors));
        }

        // A bonus (purple) level always gets its first disco ball: the first entry is 1, so no roll can lose it.
        [Test]
        public void Disco_PurpleLevel_TheFirstIsSure()
        {
            UseDisco();
            _roll = 0.99f;
            SetCompletion(0.3f);

            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Disco, type);
        }

        [Test]
        public void Disco_PurpleLevelBelowItsThreshold_NotDue()
        {
            UseDisco();
            SetCompletion(0.2f);

            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 10));
        }

        // After the sure one, each further disco ball is a roll on the next entry.
        [Test]
        public void Disco_PurpleLevel_TheSecondIsARoll()
        {
            UseDisco();
            SetCompletion(0.3f);
            Assert.IsTrue(_service.TryTakeDue(out _));
            _service.Placed(BalloonType.Disco)();

            _roll = 0.25f;
            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 10), "a roll at the chance loses");

            _roll = 0.24f;
            Assert.AreEqual(1, FirstDueLine(BalloonType.Disco, 10));
        }

        [Test]
        public void Disco_PurpleLevel_TheListsLengthCapsTheLevel()
        {
            UseDisco();
            SetCompletion(0.3f);
            _roll = 0f;
            for (var i = 0; i < 2; i++)
            {
                Assert.Greater(FirstDueLine(BalloonType.Disco, 10), 0, $"disco {i + 1}");
                _service.Placed(BalloonType.Disco)();
            }

            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 20));
        }

        [Test]
        public void Disco_OneOnTheBoardAtATime()
        {
            UseDisco();
            SetCompletion(0.3f);
            _roll = 0f;
            Assert.IsTrue(_service.TryTakeDue(out _));
            var left = _service.Placed(BalloonType.Disco);

            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 10), "while one is on the board");

            left();
            Assert.AreEqual(1, FirstDueLine(BalloonType.Disco, 10));
        }

        // A disco ball placed before a run reset leaving afterwards must not clear the one on the board now.
        [Test]
        public void Disco_AStaleLeave_DoesNotFreeTheBoardsOne()
        {
            UseDisco();
            SetCompletion(0.3f);
            _roll = 0f;
            Assert.IsTrue(_service.TryTakeDue(out _));
            var staleLeft = _service.Placed(BalloonType.Disco);
            _service.ResetRun(1);
            Assert.IsTrue(_service.TryTakeDue(out _));
            _service.Placed(BalloonType.Disco);

            staleLeft();

            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 10));
        }

        // The golden balloon wins a line both are due on; the disco ball stays due and takes the next.
        [Test]
        public void Disco_TheGoldenWinsALine_TheDiscoComesOnTheNext()
        {
            UseDisco();
            SetCompletion(0.8f);

            Assert.IsTrue(_service.TryTakeDue(out var first));
            Assert.AreEqual(BalloonType.Golden, first);
            _service.Placed(BalloonType.Golden);

            Assert.IsTrue(_service.TryTakeDue(out var second));
            Assert.AreEqual(BalloonType.Disco, second);
        }

        [Test]
        public void Disco_WinsALineOverAHeart()
        {
            UseDisco();
            _settings.PurpleHeartChances.Returns(new[] { 1f });
            SetCompletion(0.3f);

            Assert.IsTrue(_service.TryTakeDue(out var first));
            Assert.AreEqual(BalloonType.Disco, first);
            _service.Placed(BalloonType.Disco);

            Assert.IsTrue(_service.TryTakeDue(out var second));
            Assert.AreEqual(BalloonType.Heart, second);
        }

        [Test]
        public void Disco_WithoutACatalogueEntry_NeverDue()
        {
            SetCompletion(0.3f);
            _settings.PurpleDiscoAtCompletion.Returns(0.25f);
            _settings.PurpleDiscoChances.Returns(new[] { 1f });

            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 10));
        }

        // The sure level is the player's first disco ball: no roll, early in the level.
        [Test]
        public void SureDisco_ItsLevelAlwaysBringsOne_Early()
        {
            UseDisco();
            UseOrdinaryLevel(level: 8, roll: 1f);
            SetCompletion(0.1f);
            Assert.IsFalse(_service.TryTakeDue(out _), "below the sure level's threshold");

            SetCompletion(0.2f);
            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Disco, type);
        }

        [Test]
        public void OrdinaryDisco_ACheckLevelWinsItsRoll_OneComesAtTheThreshold()
        {
            UseDisco();
            UseOrdinaryLevel(level: 12, roll: 0.44f);
            SetCompletion(0.3f);
            Assert.IsFalse(_service.TryTakeDue(out _), "below the threshold");

            SetCompletion(0.4f);
            Assert.IsTrue(_service.TryTakeDue(out var type));
            Assert.AreEqual(BalloonType.Disco, type);
        }

        [Test]
        public void OrdinaryDisco_ALostRoll_BringsNone()
        {
            UseDisco();
            UseOrdinaryLevel(level: 12, roll: 0.45f);
            SetCompletion(0.9f);

            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 20));
        }

        // Level 4 is a multiple of the disco's 4, but comes before its sure level: the player meets it there first.
        [Test]
        public void OrdinaryDisco_ACheckLevelBeforeTheSureLevel_NeverRolls()
        {
            UseDisco();
            UseOrdinaryLevel(level: 4, roll: 0f);
            SetCompletion(0.9f);

            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 20));
            Assert.AreEqual(0, _draws);
        }

        // The completion pity: on level 12 (a check level) the first roll is lost; then every 20% done rolls again,
        // 10% at the first step, 20% at the second, 30% at the third.
        [Test]
        public void DiscoPity_BelowTheFirstStep_RollsNothing()
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            Rolls(0.99f, 0f);
            SetCompletion(0.19f);

            Assert.IsFalse(_service.TryTakeDue(out _));
            Assert.AreEqual(1, _draws, "only the level's first roll");
        }

        [TestCase(0.09f, true)]
        [TestCase(0.11f, false)]
        public void DiscoPity_FirstStep_RollsItsChance_AndAWinIsDueAtOnceBelowTheThreshold(float draw, bool due)
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            Rolls(0.99f, draw);
            SetCompletion(0.2f);

            Assert.AreEqual(due, _service.TryTakeDue(out var type), "10% at the first step, 35% needed otherwise");
            if (due)
            {
                Assert.AreEqual(BalloonType.Disco, type);
            }

            Assert.AreEqual(2, _draws);
        }

        [TestCase(0.19f, true)]
        [TestCase(0.21f, false)]
        public void DiscoPity_SecondStep_RollsAChanceTwiceTheFirsts(float draw, bool due)
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            Rolls(0.99f, 0.5f, draw);
            SetCompletion(0.2f);
            Assert.IsFalse(_service.TryTakeDue(out _), "the first step lost");

            SetCompletion(0.4f);

            Assert.AreEqual(due, _service.TryTakeDue(out _), "20% at the second step");
            Assert.AreEqual(3, _draws);
        }

        [Test]
        public void DiscoPity_AWonRoll_StaysDueWithoutRollingAgain()
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            Rolls(0.99f, 0.05f, 0f);
            SetCompletion(0.2f);
            Assert.IsTrue(_service.TryTakeDue(out _));

            SetCompletion(0.6f);

            Assert.IsTrue(_service.TryTakeDue(out var type), "still due, not placed");
            Assert.AreEqual(BalloonType.Disco, type);
            Assert.AreEqual(2, _draws);
        }

        [TestCase(0.19f, true, 3)]
        [TestCase(0.5f, false, 3)]
        public void DiscoPity_OneLineCrossingTwoSteps_RollsBoth(float secondDraw, bool due, int draws)
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            Rolls(0.99f, 0.5f, secondDraw);
            SetCompletion(0.4f);

            Assert.AreEqual(due, _service.TryTakeDue(out _));
            Assert.AreEqual(draws, _draws);
        }

        [Test]
        public void DiscoPity_OneLineCrossingTwoSteps_StopsRollingOnceWon()
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            Rolls(0.99f, 0.05f, 0f);
            SetCompletion(0.4f);

            Assert.IsTrue(_service.TryTakeDue(out _));
            Assert.AreEqual(2, _draws, "the second step is not rolled once the first won");
        }

        [Test]
        public void DiscoPity_AStepAlreadyRolled_IsNotRolledOnLaterLines()
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            Rolls(0.99f, 0.5f, 0.5f);
            SetCompletion(0.2f);
            Assert.IsFalse(_service.TryTakeDue(out _));
            Assert.AreEqual(2, _draws);

            SetCompletion(0.25f);
            Assert.IsFalse(_service.TryTakeDue(out _));
            SetCompletion(0.39f);
            Assert.IsFalse(_service.TryTakeDue(out _));

            Assert.AreEqual(2, _draws, "no new step reached");
        }

        [Test]
        public void DiscoPity_ExactlyAStepOfCompletion_Rolls()
        {
            UseDiscoPity(every: 0.15f, perStep: 0.1f);
            Rolls(0.99f, 0.5f, 0.5f);
            SetCompletion(0.3f);

            Assert.IsFalse(_service.TryTakeDue(out _));
            Assert.AreEqual(3, _draws, "0.3 of 0.15 is two whole steps, whatever the float rounding");
        }

        [Test]
        public void DiscoPity_NextLevel_StartsItsStepsOver()
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            Rolls(0.99f, 0.5f);
            SetCompletion(0.2f);
            Assert.IsFalse(_service.TryTakeDue(out _));

            _levelNumber.Value = 16;
            Rolls(0.99f, 0.05f);

            Assert.IsTrue(_service.TryTakeDue(out var type), "the first step rolls again on the new level");
            Assert.AreEqual(BalloonType.Disco, type);
            Assert.AreEqual(2, _draws);
        }

        [TestCase(0f, 0.1f)]
        [TestCase(0.2f, 0f)]
        public void DiscoPity_EitherSettingZero_IsOff(float every, float perStep)
        {
            UseDiscoPity(every, perStep);
            Rolls(0.99f, 0f, 0f);
            SetCompletion(0.8f);

            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 5));
            Assert.AreEqual(1, _draws, "only the level's first roll");
        }

        [TestCase(4)]
        [TestCase(10)]
        public void DiscoPity_ALevelThatIsNotARollLevel_RollsNothing(int level)
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            UseOrdinaryLevel(level, roll: 0f);
            Rolls(0f, 0f);
            SetCompletion(0.9f);

            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 5), "4 is before the sure level, 10 off the cadence");
            Assert.AreEqual(0, _draws);
        }

        [Test]
        public void DiscoPity_APurpleLevel_RollsNothing()
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            _level.IsExtraColorLevel.Returns(true);
            Rolls(0f, 0f);
            SetCompletion(0.2f);

            Assert.IsFalse(_service.TryTakeDue(out _), "below the purple threshold, and no pity here");
            Assert.AreEqual(0, _draws);
        }

        [Test]
        public void DiscoPity_TheSureLevel_RollsNothing()
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            UseOrdinaryLevel(level: 8, roll: 0f);
            Rolls(0f, 0f);
            SetCompletion(0.2f);

            Assert.IsTrue(_service.TryTakeDue(out var type), "the sure level's own early timing");
            Assert.AreEqual(BalloonType.Disco, type);
            Assert.AreEqual(0, _draws);
        }

        [Test]
        public void DiscoPity_AWonFirstRoll_RollsNoPity()
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            Rolls(0f, 0f, 0f);
            SetCompletion(0.2f);
            Assert.IsFalse(_service.TryTakeDue(out _), "won, but the normal timing is 35%");

            SetCompletion(0.6f);

            Assert.IsTrue(_service.TryTakeDue(out _));
            Assert.AreEqual(1, _draws);
        }

        [Test]
        public void DiscoPity_APlacedOne_RollsNoMore()
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            Rolls(0.99f, 0f, 0f, 0f, 0f);
            SetCompletion(0.2f);
            Assert.IsTrue(_service.TryTakeDue(out _));
            _service.Placed(BalloonType.Disco)();

            SetCompletion(0.8f);

            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 5));
            Assert.AreEqual(2, _draws);
        }

        [Test]
        public void DiscoPity_PartyFavorsOdds_RaiseEachStepsChance()
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            _weapon.RewardBalloonOdds.Returns(0.5f);
            Rolls(0.99f, 0.14f);
            SetCompletion(0.2f);

            Assert.IsTrue(_service.TryTakeDue(out _), "10% x 1.5 = 15%");
        }

        [Test]
        public void DiscoPity_WithoutPartyFavors_TheSameDrawMisses()
        {
            UseDiscoPity(every: 0.2f, perStep: 0.1f);
            Rolls(0.99f, 0.14f);
            SetCompletion(0.2f);

            Assert.IsFalse(_service.TryTakeDue(out _));
        }

        // The golden balloon's tuning leaves the pity at 0 whatever the disco's is set to.
        [Test]
        public void GoldenBalloon_NeverGetsThePity()
        {
            _settings.DiscoPityEveryCompletion.Returns(0.2f);
            _settings.DiscoPityChancePerStep.Returns(0.9f);
            UseOrdinaryGolden(level: 10, roll: 0.99f);
            Rolls(0.99f, 0f, 0f);

            foreach (var completion in new[] { 0.2f, 0.4f, 0.6f, 0.7f })
            {
                SetCompletion(completion);
                Assert.IsFalse(LinesUntilDue(1), $"at {completion}");
            }

            Assert.AreEqual(1, _draws, "only the golden's first roll");
        }

        // Soft pity: each level without a golden balloon adds the growth to the next roll, 10% then 15%, 20%, 25%.
        [Test]
        public void GoldenSoftPity_EachLevelWithoutOne_RaisesTheNextRoll()
        {
            UseGoldenSoftPity(0.05f);
            _roll = 0.22f;

            for (var level = 6; level <= 8; level++)
            {
                _levelNumber.Value = level;
                Assert.IsFalse(LinesUntilDue(5), $"level {level}: under the draw");
            }

            _levelNumber.Value = 9;
            Assert.IsTrue(LinesUntilDue(1), "25% beats the draw");
        }

        [Test]
        public void GoldenSoftPity_APlacedOne_StartsTheCountOver()
        {
            UseGoldenSoftPity(0.05f);
            _levelNumber.Value = 7;
            _roll = 0f;
            Assert.IsTrue(LinesUntilDue(1));
            _service.Placed(BalloonType.Golden)();

            _levelNumber.Value = 8;
            _roll = 0.12f;
            Assert.IsFalse(LinesUntilDue(5), "back to 10%");
        }

        // Each kind keeps its own count: the disco ball's runs from its own sure level.
        [Test]
        public void DiscoSoftPity_CountsFromTheLastDiscoBall()
        {
            UseDisco();
            _settings.OrdinaryDiscoEveryLevels.Returns(1);
            _settings.OrdinaryDiscoChance.Returns(0.12f);
            _settings.OrdinaryChanceGrowthPerLevel.Returns(0.05f);
            UseOrdinaryLevel(level: 8, roll: 0.2f);
            SetCompletion(0.9f);
            Assert.AreEqual(1, FirstDueLine(BalloonType.Disco, 1), "the sure level");
            _service.Placed(BalloonType.Disco)();

            _levelNumber.Value = 9;
            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 5), "12%");
            _levelNumber.Value = 10;
            Assert.AreEqual(0, FirstDueLine(BalloonType.Disco, 5), "17%");
            _levelNumber.Value = 11;
            Assert.AreEqual(1, FirstDueLine(BalloonType.Disco, 1), "22%");
        }

        [TestCase(0, 0f, 45, 0, 0.2f)]
        [TestCase(20, 0f, 3, 0, 0.2f)]
        [TestCase(20, 0f, 5, 0, 0.2f)]
        [TestCase(20, 0f, 25, 0, 0.1f)]
        [TestCase(20, 0f, 45, 0, 0.2f / 3f)]
        [TestCase(0, 0.05f, 6, 5, 0.2f)]
        [TestCase(0, 0.05f, 8, 5, 0.3f)]
        [TestCase(0, 0.05f, 8, 0, 0.3f)]
        [TestCase(20, 0.05f, 25, 22, 0.2f)]
        [TestCase(0, 0.5f, 20, 5, 1f)]
        public void OrdinaryChance_EasesOffOverTheRun_AndGrowsWithEachLevelMissed(
            int halvedAfter, float growth, int level, int lastPlaced, float expected)
        {
            var tuning = new PlatedRewardTuning(1, 0.2f, 0.5f, 5, 0.1f, 0.15f, null, halvedAfter, growth);

            Assert.AreEqual(expected, PlatedRewardSchedule.OrdinaryChance(in tuning, level, lastPlaced), 1e-5f);
        }

        // Twenty levels past the sure level the 20% roll is 10%: a draw the sure level's chance would win, loses.
        [Test]
        public void OrdinaryGolden_LateInTheRun_RollsTheEasedChance()
        {
            UseOrdinaryGolden(level: 25, roll: 0.15f);
            _settings.OrdinaryGoldenEveryLevels.Returns(1);
            _settings.OrdinaryGoldenChance.Returns(0.2f);
            _settings.SureGoldenLevel.Returns(5);
            _settings.OrdinaryChanceHalvedAfterLevels.Returns(20);
            SetCompletion(0.8f);

            Assert.IsFalse(LinesUntilDue(5));
        }

        [TestCase(4, 0, 4, true)]
        [TestCase(4, 0, 6, false)]
        [TestCase(4, 8, 4, false)]
        [TestCase(4, 8, 8, true)]
        [TestCase(4, 8, 12, true)]
        [TestCase(0, 0, 4, false)]
        [TestCase(4, 0, 0, false)]
        public void IsOrdinaryLevel_EveryNthLevel_FromTheSureLevelOn(int every, int sure, int level, bool expected)
        {
            var tuning = new PlatedRewardTuning(every, 0.5f, 0.5f, sure, 0.1f, 0.5f, null);

            Assert.AreEqual(expected, PlatedRewardSchedule.IsOrdinaryLevel(in tuning, level));
        }

        private static BalloonPrefabEntry Entry(BalloonType type)
        {
            var entry = new BalloonPrefabEntry();
            typeof(BalloonPrefabEntry).GetField("_balloonType", BindingFlags.NonPublic | BindingFlags.Instance)!
                .SetValue(entry, type);
            return entry;
        }

        // The purple rolls on, every RollEvery lines. The service is reset so its counts are primed from these
        // settings, as a level's start does.
        private void UsePurple(IReadOnlyList<float> goldens, IReadOnlyList<float> hearts)
        {
            _settings.PurpleRollEveryLines.Returns(RollEvery);
            _settings.PurpleGoldenChances.Returns(goldens);
            _settings.PurpleHeartChances.Returns(hearts);
            _service.ResetRun(1);
        }

        [Test]
        public void LuckyWrap_FirstOrdinaryGiftIsSureAndPlated_AndOnlyOneComes()
        {
            _settings.SureDiscoAtCompletion.Returns(0.15f);
            _settings.OrdinaryDiscoEveryLevels.Returns(1);
            _service.Dispose();
            _service = CreateService(BalloonType.LuckyWrap);
            UseOrdinaryLevel(level: 7, roll: 1f);
            SetCompletion(0.14f);
            Assert.IsFalse(_service.TryTakeDue(out _));
            SetCompletion(0.15f);
            Assert.AreEqual(1, FirstDueLine(BalloonType.LuckyWrap, 1));
            var left = _service.Placed(BalloonType.LuckyWrap);
            Assert.IsTrue(_service.AnyOnBoard);
            left();
            Assert.IsFalse(_service.AnyOnBoard);
            Assert.IsFalse(_service.TryTakeDue(out _));
            UseOrdinaryLevel(level: 8, roll: 0.19f);
            Assert.AreEqual(1, FirstDueLine(BalloonType.LuckyWrap, 1));
        }

        private RewardBalloonService CreateService(params BalloonType[] catalogue)
        {
            var entries = new List<BalloonPrefabEntry>();
            foreach (var type in catalogue)
            {
                entries.Add(Entry(type));
            }

            var balloons = Substitute.For<IBalloonsConfiguration>();
            balloons.RewardBalloons.Returns(_settings);
            balloons.LuckyWrap.Returns(new LuckyWrapSettings());
            balloons.Entries.Returns(entries);
            balloons.NukeOdds.Returns(_nukeSettings);

            var service = new RewardBalloonService(
                balloons, _levelProgress, _levelParams, _health, _need, _assist, _weapon, _nukeOdds, _spawnClock)
            {
                Random01 = () =>
                {
                    _draws++;
                    return _roll;
                },
            };
            service.Start();
            return service;
        }

        private void StartOver(bool runReset)
        {
            if (runReset)
            {
                _service.ResetRun(1);
            }
            else
            {
                _levelNumber.Value++;
            }
        }

        // The purple level's next golden balloons, each won by a certain roll, placed and gone again.
        private void PlaceGoldens(int count)
        {
            SetCompletion(0.8f);
            for (var i = 0; i < count; i++)
            {
                _roll = 0f;
                Assert.Greater(FirstDueLine(BalloonType.Golden, 10), 0, $"golden {i + 1}");
                _service.Placed(BalloonType.Golden)();
            }
        }

        private void PlaceHearts(int count)
        {
            for (var i = 0; i < count; i++)
            {
                _roll = 0f;
                Assert.Greater(FirstDueLine(BalloonType.Heart, 10), 0, $"heart {i + 1}");
                _service.Placed(BalloonType.Heart)();
            }
        }

        // Up to the line of the next roll: the first of a level is on its first line, the ones after a placement
        // come RollEvery lines on.
        private void SkipToTheNextRoll(int placed)
        {
            if (placed == 0)
            {
                return;
            }

            for (var line = 1; line < RollEvery; line++)
            {
                Assert.IsFalse(_service.TryTakeDue(out _), $"line {line}, before the roll");
            }
        }

        // The 1-based line a balloon of the type falls due on, within the given number of lines; 0 for none.
        private int FirstDueLine(BalloonType wanted, int lines)
        {
            for (var line = 1; line <= lines; line++)
            {
                if (_service.TryTakeDue(out var type) && type == wanted)
                {
                    return line;
                }
            }

            return 0;
        }

        // Whether a heart balloon falls due within the given number of lines.
        private bool HeartWithin(int lines)
        {
            return FirstDueLine(BalloonType.Heart, lines) > 0;
        }

        // Whether a golden balloon falls due within the given number of lines, stopping at the first that does.
        private bool LinesUntilDue(int lines)
        {
            return FirstDueLine(BalloonType.Golden, lines) > 0;
        }

        // A non-purple level that is a check level for the single golden balloon (every 5th, a 40% chance),
        // with the roll it will make.
        private void UseOrdinaryGolden(int level, float roll)
        {
            _settings.OrdinaryGoldenEveryLevels.Returns(5);
            _settings.OrdinaryGoldenChance.Returns(0.4f);
            _level.IsExtraColorLevel.Returns(false);
            _levelNumber.Value = level;
            _roll = roll;
        }

        // A golden balloon rolled on every ordinary level at 10%, with the given soft pity; the sure level 5 has placed
        // its one and it is gone.
        private void UseGoldenSoftPity(float growth)
        {
            UseOrdinaryGolden(level: 5, roll: 0.99f);
            _settings.OrdinaryGoldenEveryLevels.Returns(1);
            _settings.OrdinaryGoldenChance.Returns(0.1f);
            _settings.SureGoldenLevel.Returns(5);
            _settings.OrdinaryChanceGrowthPerLevel.Returns(growth);
            SetCompletion(0.8f);
            Assert.IsTrue(LinesUntilDue(1), "the sure level");
            _service.Placed(BalloonType.Golden)();
        }

        // A catalogue with the disco ball, on its own numbers: sure first on a purple level from 25% done, then 25%;
        // off a purple level every 4th level from level 8 on (45%) at 35% done, and level 8 always, at 15% done.
        private void UseDisco()
        {
            _settings.PurpleDiscoAtCompletion.Returns(0.25f);
            _settings.PurpleDiscoChances.Returns(new[] { 1f, 0.25f });
            _settings.OrdinaryDiscoEveryLevels.Returns(4);
            _settings.OrdinaryDiscoChance.Returns(0.45f);
            _settings.DiscoAtCompletion.Returns(0.35f);
            _settings.SureDiscoLevel.Returns(8);
            _settings.SureDiscoAtCompletion.Returns(0.15f);
            _service.Dispose();
            _service = CreateService(BalloonType.Golden, BalloonType.Disco, BalloonType.Heart);
        }

        // The disco ball with its completion pity, on the ordinary check level 12 whose first roll (45%) is lost by
        // the draw Rolls then gives. Level 12 is set first, so the level's own start has already passed.
        private void UseDiscoPity(float every, float perStep)
        {
            UseDisco();
            _settings.DiscoPityEveryCompletion.Returns(every);
            _settings.DiscoPityChancePerStep.Returns(perStep);
            UseOrdinaryLevel(level: 12, roll: 0.99f);
        }

        // The next draws in order, then 1 (a loss); counts them from zero.
        private void Rolls(params float[] values)
        {
            var next = 0;
            _draws = 0;
            _service.Random01 = () =>
            {
                _draws++;
                return next < values.Length ? values[next++] : 1f;
            };
        }

        // A catalogue with the nuke balloon, its odds a sure thing.
        private void UseNuke(params BalloonType[] catalogue)
        {
            _nukeOdds.Chance.Returns(1f);
            _service.Dispose();
            var all = new List<BalloonType> { BalloonType.Nuke };
            all.AddRange(catalogue);
            _service = CreateService(all.ToArray());
        }

        // A non-purple level, with the roll it will make; the golden balloon's ordinary roll stays off.
        private void UseOrdinaryLevel(int level, float roll)
        {
            _level.IsExtraColorLevel.Returns(false);
            _levelNumber.Value = level;
            _roll = roll;
        }

        private void SetCompletion(float fraction)
        {
            foreach (var color in Colors)
            {
                _progress[color] = (int)System.Math.Round(Required * fraction);
            }
        }
    }
}
