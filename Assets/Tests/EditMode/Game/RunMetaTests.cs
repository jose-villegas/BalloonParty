using System;
using System.Text.RegularExpressions;
using BalloonParty.Game.Run;
using NUnit.Framework;
using Shared.Persistence;
using UnityEngine;
using UnityEngine.TestTools;

namespace BalloonParty.Tests.Game
{
    [TestFixture]
    public class RunMetaTests
    {
        private SaveFolder _folder;
        private MemoryPrefs _prefs;

        [SetUp]
        public void SetUp()
        {
            _folder = new SaveFolder();
            _prefs = new MemoryPrefs();
        }

        [TearDown]
        public void TearDown()
        {
            _folder.Dispose();
        }

        [Test]
        public void RecordRun_HigherLevel_UpdatesBestLevel()
        {
            var meta = Launch();

            meta.RecordRun(5, 100);

            Assert.AreEqual(5, meta.BestLevel.Value);
        }

        [Test]
        public void RecordRun_LowerLevel_KeepsBestLevel()
        {
            var meta = Launch();
            meta.RecordRun(5, 100);

            meta.RecordRun(3, 40);

            Assert.AreEqual(5, meta.BestLevel.Value);
        }

        [Test]
        public void RecordRun_TracksLevelAndScoreIndependently()
        {
            var meta = Launch();
            meta.RecordRun(5, 10);

            // A shorter run with a higher score still raises best score, not best level.
            meta.RecordRun(2, 80);

            AssertBest(meta, 5, 80);
            AssertBest(Launch(), 5, 80);
        }

        [Test]
        public void RecordRun_PersistsAcrossLaunches()
        {
            Launch().RecordRun(7, 250);

            AssertBest(Launch(), 7, 250);
        }

        [Test]
        public void Launch_NothingSaved_IsZeroAndSavesNothing()
        {
            AssertBest(Launch(), 0, 0);

            Assert.That(_prefs.HasKey(RunMeta.BestLevelKey), Is.False);
            Assert.That(Stored(), Is.Null);
        }

        [Test]
        public void Update_From0013_FindsTheBestAndSavesIt()
        {
            new Build0013(_prefs).RecordRun(12, 43210);

            AssertBest(Launch(), 12, 43210);

            AssertStored(12, 43210);
        }

        [Test]
        public void GoingBackTo0013_FindsWhatWasPlayedSince()
        {
            new Build0013(_prefs).RecordRun(12, 43210);
            Launch().RecordRun(15, 60000);

            var old = new Build0013(_prefs);

            Assert.AreEqual(15, old.BestLevel);
            Assert.AreEqual(60000, old.BestScore);
        }

        [Test]
        public void BackAndForth_KeepsTheBestOfBothBuilds()
        {
            new Build0013(_prefs).RecordRun(12, 43210);
            Launch().RecordRun(15, 60000);
            new Build0013(_prefs).RecordRun(18, 50000);

            AssertBest(Launch(), 18, 60000);
            AssertStored(18, 60000);

            Launch().RecordRun(4, 70000);
            var old = new Build0013(_prefs);
            Assert.AreEqual(18, old.BestLevel);
            Assert.AreEqual(70000, old.BestScore);
        }

        [Test]
        public void Launch_PrefsGone_TheSaveBringsThemBack()
        {
            Launch().RecordRun(9, 900);
            _prefs.Clear();

            AssertBest(Launch(), 9, 900);

            var old = new Build0013(_prefs);
            Assert.AreEqual(9, old.BestLevel);
            Assert.AreEqual(900, old.BestScore);
        }

        // The app was killed after the prefs were saved and before the document was.
        [Test]
        public void Launch_OnlyThePrefsWereSaved_CatchesUp()
        {
            Launch().RecordRun(9, 900);
            _prefs.SetInt(RunMeta.BestLevelKey, 10);
            _prefs.SetInt(RunMeta.BestScoreKey, 1000);

            AssertBest(Launch(), 10, 1000);
            AssertStored(10, 1000);
        }

        [Test]
        public void Launch_DamagedSave_TakesThePrefsAndKeepsTheDamagedOne()
        {
            Launch().RecordRun(9, 900);
            _folder.Damage("save.best.a", "save.best.b");
            ExpectWarning("Unreadable");

            AssertBest(Launch(), 9, 900);

            AssertStored(9, 900);
            Assert.That(ProgressSaves.Answer(_folder.Open().ListAsync("best.kept-")).Names, Is.Not.Empty);
        }

        [Test]
        public void Launch_DamagedSaveAndNoPrefs_TakesTheSaveBefore()
        {
            var meta = Launch();
            meta.RecordRun(9, 900);
            meta.RecordRun(10, 1000);
            _folder.Damage("save.best.b");
            _prefs.Clear();
            ExpectWarning("Unreadable");

            AssertBest(Launch(), 9, 900);
            AssertStored(9, 900);
        }

        // The newest save was damaged, the prefs were gone, and the app was killed right after setting it aside.
        [Test]
        public void Launch_TheBestIsOnlyInWhatWasSetAside_FindsIt()
        {
            var meta = Launch();
            meta.RecordRun(9, 900);
            meta.RecordRun(10, 1000);
            _folder.Damage("save.best.b");
            _prefs.Clear();
            var document = _folder.Open().Open(ProgressSaves.Best);
            Assert.AreEqual(SaveStatus.Done, ProgressSaves.Answer(document.SetAsideAsync()).Status);
            Assert.That(Stored(), Is.Null);
            ExpectWarning("only left in");

            AssertBest(Launch(), 9, 900);

            AssertStored(9, 900);
            Assert.AreEqual(9, new Build0013(_prefs).BestLevel);
        }

        [Test]
        public void Launch_NothingSetAsideCanBeRead_IsZeroAndSavesNothing()
        {
            Launch().RecordRun(9, 900);
            _folder.Damage("save.best.a", "save.best.b");
            _prefs.Clear();
            ExpectWarning("Unreadable");

            AssertBest(Launch(), 0, 0);
            AssertBest(Launch(), 0, 0);

            Assert.That(Stored(), Is.Null);
            Assert.That(_prefs.HasKey(RunMeta.BestLevelKey), Is.False);
        }

        [Test]
        public void NewerSave_IsLeftAlone()
        {
            var saves = _folder.Open();
            saves.SaveNow(saves.Open(new SaveType<RunRecord>("best", version: 2)),
                new RunRecord { BestLevel = 30, BestScore = 3 });
            var before = _folder.ReadFiles();
            _prefs.SetInt(RunMeta.BestLevelKey, 9);
            ExpectWarning("NewerVersion");
            ExpectWarning("NewerVersion");

            var meta = Launch();
            meta.RecordRun(11, 1100);

            AssertBest(meta, 11, 1100);
            Assert.AreEqual(11, _prefs.GetInt(RunMeta.BestLevelKey));
            CollectionAssert.AreEqual(before, _folder.ReadFiles());
        }

        [Test]
        public void RecordRun_TheSaveFails_ThePrefsKeepItAndTheNextLaunchSavesIt()
        {
            var backend = new FailingBackend { IsFull = true };
            var meta = new RunMeta(new Saves(backend), _prefs);
            ExpectWarning("Failed");

            meta.RecordRun(9, 900);

            AssertBest(meta, 9, 900);
            backend.IsFull = false;
            AssertBest(new RunMeta(new Saves(backend), _prefs), 9, 900);
            _prefs.Clear();
            AssertBest(new RunMeta(new Saves(backend), _prefs), 9, 900);
        }

        [Test]
        public void Launch_TheLoadFails_NeverSavesALowerBestOverIt()
        {
            var backend = new FailingBackend();
            new RunMeta(new Saves(backend), _prefs).RecordRun(20, 200);
            _prefs.Clear();
            backend.FailReads = 1;
            ExpectWarning("Failed");

            var meta = new RunMeta(new Saves(backend), _prefs);
            meta.RecordRun(3, 900);

            AssertBest(meta, 20, 900);
            AssertBest(new RunMeta(new Saves(backend), new MemoryPrefs()), 20, 900);
        }

        [Test]
        public void RecordRun_AnotherCopySavedMeanwhile_KeepsTheBestOfBoth()
        {
            var first = Launch();
            var second = new RunMeta(_folder.Open(), new MemoryPrefs());
            second.RecordRun(20, 200);

            first.RecordRun(3, 900);

            AssertBest(first, 20, 900);
            AssertStored(20, 900);
        }

        [Test]
        public void DevicePrefs_AreOutOfReachOfTests()
        {
            LogAssert.Expect(LogType.Error, new Regex("A test reached the real PlayerPrefs"));

            // A read: should the guard ever fail, this test must not be what changes the real record.
            Assert.Throws<InvalidOperationException>(() => new DevicePrefs().GetInt(RunMeta.BestLevelKey));
        }

        // A launch of the game: everything it knows comes from the files and the prefs.
        private RunMeta Launch()
        {
            return new RunMeta(_folder.Open(), _prefs);
        }

        private RunRecord Stored()
        {
            var answer = ProgressSaves.Answer(_folder.Open().Open(ProgressSaves.Best).LoadAsync());
            return answer.TryGetCurrent(out var stored) ? stored.Value : null;
        }

        private void AssertStored(int level, int score)
        {
            var stored = Stored();
            Assert.That(stored, Is.Not.Null, "Nothing is saved");
            Assert.AreEqual(level, stored.BestLevel);
            Assert.AreEqual(score, stored.BestScore);
        }

        private static void AssertBest(RunMeta meta, int level, int score)
        {
            Assert.AreEqual(level, meta.BestLevel.Value);
            Assert.AreEqual(score, meta.BestScore.Value);
        }

        private static void ExpectWarning(string status)
        {
            LogAssert.Expect(LogType.Warning, new Regex("RunMeta.*" + status));
        }

        /// <summary>The record as 0.0.13, and every build before it, reads and writes it.</summary>
        private sealed class Build0013
        {
            private readonly MemoryPrefs _prefs;

            internal int BestLevel { get; private set; }
            internal int BestScore { get; private set; }

            internal Build0013(MemoryPrefs prefs)
            {
                _prefs = prefs;
                BestLevel = prefs.GetInt("BestLevel");
                BestScore = prefs.GetInt("BestScore");
            }

            internal void RecordRun(int level, int score)
            {
                if (level > BestLevel)
                {
                    BestLevel = level;
                    _prefs.SetInt("BestLevel", level);
                }

                if (score > BestScore)
                {
                    BestScore = score;
                    _prefs.SetInt("BestScore", score);
                }
            }
        }
    }
}
