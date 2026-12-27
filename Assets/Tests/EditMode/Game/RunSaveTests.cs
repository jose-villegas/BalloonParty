using System;
using System.Collections.Generic;
using System.Linq;
using BalloonParty.Game.Run;
using NUnit.Framework;
using Shared.Persistence;

namespace BalloonParty.Tests.Game
{
    [TestFixture]
    public class RunSaveTests
    {
        // As each build's RunSnapshot lays its fields out.
        private const string From008 =
            "{\"Version\":1,\"Level\":6,\"Seed\":-77,\"LevelStartScore\":2100,\"Hearts\":3,\"RetriesUsed\":1," +
            "\"OnGameOver\":false,\"FinalScore\":0,\"Cards\":[{\"Title\":\"Faster Reload\",\"Stacks\":2}]," +
            "\"FreeCardsDealt\":1,\"BonusCard\":\"\"}";

        private const string From008OnGameOver =
            "{\"Version\":1,\"Level\":8,\"Seed\":5,\"LevelStartScore\":4000,\"Hearts\":0,\"RetriesUsed\":2," +
            "\"OnGameOver\":true,\"FinalScore\":4321,\"Cards\":[],\"FreeCardsDealt\":0,\"BonusCard\":\"\"}";

        // 0.0.12 writes the same.
        private const string From0011 =
            "{\"Version\":1,\"Level\":9,\"Seed\":123,\"LevelStartScore\":5200,\"Hearts\":2,\"RetriesUsed\":0," +
            "\"OnGameOver\":false,\"FinalScore\":0,\"Cards\":[{\"Title\":\"Shield\",\"Stacks\":1}]," +
            "\"FreeCardsDealt\":2,\"BonusCard\":\"Shield\",\"RunSeconds\":321.5,\"Clocked\":true}";

        private const string From0013 =
            "{\"Version\":1,\"Level\":12,\"Seed\":456,\"LevelStartScore\":9900,\"Hearts\":4,\"RetriesUsed\":3," +
            "\"OnGameOver\":false,\"Cards\":[{\"Title\":\"Extra Pen\",\"Stacks\":1}],\"FreeCardsDealt\":2," +
            "\"BonusCard\":\"\",\"RunSeconds\":654.25,\"Clocked\":true}";

        private const string FromNewer = "{\"Version\":2,\"Level\":30,\"Hearts\":3}";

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
        public void NothingSaved_OffersNothingAndSavesNothing()
        {
            var save = Launch();

            Assert.IsFalse(save.TryLoad(out _));
            save.Clear();

            Assert.IsFalse(_prefs.HasKey(RunSave.Key));
            Assert.IsNull(Stored());
        }

        [Test]
        public void Write_IsThereAtTheNextLaunch()
        {
            Launch().Write(Run(5));

            AssertOffers(5);
            Assert.AreEqual(_prefs.GetString(RunSave.Key), Stored());
        }

        [Test]
        public void Clear_TheNextLaunchOffersNothing()
        {
            var save = Launch();
            save.Write(Run(5));

            save.Clear();

            Assert.IsFalse(save.TryLoad(out _));
            Assert.IsFalse(Launch().TryLoad(out _));
            Assert.IsFalse(_prefs.HasKey(RunSave.Key));
        }

        [Test]
        public void TryLoad_GivesASnapshotOfItsOwnEachTime()
        {
            var save = Launch();
            save.Write(Run(5));

            save.TryLoad(out var first);
            first.SpendRetry(3);
            save.TryLoad(out var second);

            Assert.AreEqual(0, second.RetriesUsed);
        }

        [TestCase(From008, 6)]
        [TestCase(From008OnGameOver, 8)]
        [TestCase(From0011, 9)]
        [TestCase(From0013, 12)]
        public void Update_FromAnOldBuild_OffersItsRunAndSavesIt(string old, int level)
        {
            _prefs.SetString(RunSave.Key, old);

            AssertOffers(level);

            Assert.AreEqual(old, Stored());
            Assert.AreEqual(old, _prefs.GetString(RunSave.Key), "The old build no longer finds its own");
            _prefs.Clear();
            AssertOffers(level);
        }

        [Test]
        public void Update_From0013_KeepsEveryField()
        {
            _prefs.SetString(RunSave.Key, From0013);

            Launch().TryLoad(out _);
            _prefs.Clear();
            Assert.IsTrue(Launch().TryLoad(out var run));

            Assert.AreEqual(456, run.Seed);
            Assert.AreEqual(9900, run.LevelStartScore);
            Assert.AreEqual(4, run.Hearts);
            Assert.AreEqual(3, run.RetriesUsed);
            Assert.AreEqual("Extra Pen", run.Cards.Single().Title);
            Assert.AreEqual(2, run.FreeCardsDealt);
            Assert.AreEqual(654.25d, run.RunSeconds);
            Assert.IsTrue(run.Clocked);
        }

        [Test]
        public void GoingBackTo0013_FindsTheRunPlayedSince()
        {
            _prefs.SetString(RunSave.Key, From0013);
            Launch().Write(Run(14));

            Assert.IsTrue(new Build0013(_prefs).TryLoad(out var run));

            Assert.AreEqual(14, run.Level);
        }

        // The run played last is offered, whichever build played it and whichever got further.
        [Test]
        public void BackAndForth_OffersTheRunPlayedLast()
        {
            Launch().Write(Run(14));
            new Build0013(_prefs).Write(Run(3));

            AssertOffers(3);

            Launch().Write(Run(4));
            Assert.IsTrue(new Build0013(_prefs).TryLoad(out var run));
            Assert.AreEqual(4, run.Level);
            AssertOffers(4);
        }

        [Test]
        public void RunFinishedHere_DoesNotComeBackFrom0013()
        {
            _prefs.SetString(RunSave.Key, From0013);
            Launch().Clear();

            Assert.IsFalse(new Build0013(_prefs).TryLoad(out _));
            Assert.IsFalse(Launch().TryLoad(out _));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void KilledWhileClearing_TheFinishedRunIsNotOfferedAgain(bool isKeyGone)
        {
            Launch().Write(Run(5));
            var save = new RunSave(_folder.Open(), new KilledPrefs(_prefs, isKeyGone));

            Assert.Throws<OperationCanceledException>(() => save.Clear());

            Assert.IsFalse(Launch().TryLoad(out _));
            Assert.IsFalse(_prefs.HasKey(RunSave.Key));
        }

        [Test]
        public void KilledWhileClearing_ALaterRunOf0013IsOffered()
        {
            Launch().Write(Run(5));
            var save = new RunSave(_folder.Open(), new KilledPrefs(_prefs, false));
            Assert.Throws<OperationCanceledException>(() => save.Clear());

            new Build0013(_prefs).Write(Run(2));

            AssertOffers(2);
        }

        [Test]
        public void ThePrefsAreGone_TheDocumentBringsTheRunBackToBoth()
        {
            Launch().Write(Run(5));
            _prefs.Clear();

            AssertOffers(5);

            Assert.IsTrue(new Build0013(_prefs).TryLoad(out _));
        }

        // The app was killed after the prefs were saved and before the document was.
        [Test]
        public void OnlyThePrefsWereSaved_TheyWin()
        {
            Launch().Write(Run(5));
            _prefs.SetString(RunSave.Key, Run(6).ToJson());

            AssertOffers(6);

            Assert.AreEqual(_prefs.GetString(RunSave.Key), Stored());
        }

        [Test]
        public void DamagedDocument_ThePrefsRunIsOfferedAndTheDamagedOneKept()
        {
            Launch().Write(Run(5));
            _folder.Damage("save.run.a", "save.run.b");

            AssertOffers(5);

            Assert.AreEqual(_prefs.GetString(RunSave.Key), Stored());
            Assert.That(Kept(), Is.Not.Empty);
        }

        [Test]
        public void DamagedDocumentAndNoPrefs_OffersTheLevelBefore()
        {
            var save = Launch();
            save.Write(Run(5));
            save.Write(Run(6));
            _folder.Damage("save.run.b");
            _prefs.Clear();

            AssertOffers(5);
            AssertOffers(5);
        }

        [TestCase("not a run")]
        [TestCase("{\"Version\":1,\"Level\":0,\"Hearts\":3}")]
        [TestCase(FromNewer)]
        public void UnreadablePrefs_AreKeptAndTheDocumentsRunIsOffered(string unreadable)
        {
            Launch().Write(Run(5));
            _prefs.SetString(RunSave.Key, unreadable);

            AssertOffers(5);

            Assert.AreEqual(unreadable, KeptJson());
            Assert.IsTrue(new Build0013(_prefs).TryLoad(out _));
            Launch().TryLoad(out _);
            Assert.AreEqual(1, Kept().Count, "Kept once more at the next launch");
        }

        [Test]
        public void UnreadablePrefsAndNoDocument_AreKeptAndNothingIsOffered()
        {
            _prefs.SetString(RunSave.Key, FromNewer);

            Assert.IsFalse(Launch().TryLoad(out _));

            Assert.AreEqual(FromNewer, KeptJson());
            Assert.IsFalse(_prefs.HasKey(RunSave.Key));
        }

        [Test]
        public void UnreadablePrefsThatCannotBeKept_StayWhereTheyAre()
        {
            _prefs.SetString(RunSave.Key, FromNewer);

            Assert.IsFalse(new RunSave(new Saves(new FailingBackend { IsFull = true }), _prefs).TryLoad(out _));

            Assert.AreEqual(FromNewer, _prefs.GetString(RunSave.Key));
        }

        [Test]
        public void DocumentOfANewerVersion_IsLeftAloneAndThePrefsCarryTheRun()
        {
            var saves = _folder.Open();
            var newer = new SaveType<SavedRun>("run", ProgressSaves.Run.Version + 1);
            saves.SaveNow(saves.Open(newer), new SavedRun { Json = FromNewer });
            var before = _folder.ReadFiles();

            Launch().Write(Run(5));

            AssertOffers(5);
            CollectionAssert.AreEqual(before, _folder.ReadFiles());
        }

        [Test]
        public void FullDisk_ThePrefsKeepTheRunAndTheNextLaunchSavesIt()
        {
            var backend = new FailingBackend { IsFull = true };
            var save = new RunSave(new Saves(backend), _prefs);

            save.Write(Run(5));

            Assert.IsTrue(save.TryLoad(out _));
            backend.IsFull = false;
            Assert.IsTrue(new RunSave(new Saves(backend), _prefs).TryLoad(out _));
            Assert.IsTrue(new RunSave(new Saves(backend), new MemoryPrefs()).TryLoad(out var run));
            Assert.AreEqual(5, run.Level);
        }

        // A new run's reset clears the save: one that couldn't be read just then is none the player gave up.
        [Test]
        public void TheLoadFailsOnce_ClearLeavesTheUnseenRun()
        {
            var backend = new FailingBackend();
            new RunSave(new Saves(backend), _prefs).Write(Run(5));
            _prefs.Clear();
            backend.FailReads = 1;

            var save = new RunSave(new Saves(backend), _prefs);
            Assert.IsFalse(save.TryLoad(out _));
            backend.FailReads = 1;
            save.Clear();

            Assert.IsTrue(save.TryLoad(out var run));
            Assert.AreEqual(5, run.Level);
        }

        [Test]
        public void TheLoadFails_ANewRunKeepsTheUnseenOneAside()
        {
            var backend = new FailingBackend();
            new RunSave(new Saves(backend), _prefs).Write(Run(5));
            _prefs.Clear();
            backend.FailReads = 1;

            new RunSave(new Saves(backend), _prefs).Write(Run(2));

            Assert.IsTrue(new RunSave(new Saves(backend), new MemoryPrefs()).TryLoad(out var run));
            Assert.AreEqual(2, run.Level);
            var kept = ProgressSaves.Answer(new Saves(backend).ListAsync("run.kept-")).Names;
            Assert.AreEqual(1, kept.Count);
        }

        private static RunSnapshot Run(int level)
        {
            return new RunSnapshot { Level = level, Hearts = 3, Seed = level * 11, RunSeconds = 12.3d, Clocked = true };
        }

        // A launch of the game: everything it knows comes from the files and the prefs.
        private RunSave Launch()
        {
            return new RunSave(_folder.Open(), _prefs);
        }

        private void AssertOffers(int level)
        {
            Assert.IsTrue(Launch().TryLoad(out var run), "No run is offered");
            Assert.AreEqual(level, run.Level);
        }

        private string Stored()
        {
            return Read(ProgressSaves.Run);
        }

        private IReadOnlyList<string> Kept()
        {
            return ProgressSaves.Answer(_folder.Open().ListAsync("run.kept-")).Names;
        }

        private string KeptJson()
        {
            return Read(new SaveType<SavedRun>(Kept().Single(), ProgressSaves.Run.Version));
        }

        private string Read(SaveType<SavedRun> type)
        {
            var answer = ProgressSaves.Answer(_folder.Open().Open(type).LoadAsync());
            return answer.TryGetCurrent(out var stored) ? stored.Value.Json : null;
        }

        /// <summary>The prefs of an app that is killed when it deletes a key: right before or right after.</summary>
        private sealed class KilledPrefs : IDevicePrefs
        {
            private readonly IDevicePrefs _prefs;
            private readonly bool _isKeyGone;

            internal KilledPrefs(IDevicePrefs prefs, bool isKeyGone)
            {
                _prefs = prefs;
                _isKeyGone = isKeyGone;
            }

            public bool HasKey(string key)
            {
                return _prefs.HasKey(key);
            }

            public int GetInt(string key)
            {
                return _prefs.GetInt(key);
            }

            public void SetInt(string key, int value)
            {
                _prefs.SetInt(key, value);
            }

            public string GetString(string key)
            {
                return _prefs.GetString(key);
            }

            public void SetString(string key, string value)
            {
                _prefs.SetString(key, value);
            }

            public void DeleteKey(string key)
            {
                if (_isKeyGone)
                {
                    _prefs.DeleteKey(key);
                }

                throw new OperationCanceledException("killed");
            }

            public void Save()
            {
                _prefs.Save();
            }
        }

        /// <summary>The saved run as 0.0.13, and every build since 0.0.8, reads and writes it.</summary>
        private sealed class Build0013
        {
            private readonly MemoryPrefs _prefs;

            internal Build0013(MemoryPrefs prefs)
            {
                _prefs = prefs;
            }

            internal bool TryLoad(out RunSnapshot snapshot)
            {
                if (RunSnapshot.TryParse(_prefs.GetString("RunSave"), out snapshot))
                {
                    return true;
                }

                _prefs.DeleteKey("RunSave");
                return false;
            }

            internal void Write(RunSnapshot snapshot)
            {
                _prefs.SetString("RunSave", snapshot.ToJson());
            }
        }
    }
}
