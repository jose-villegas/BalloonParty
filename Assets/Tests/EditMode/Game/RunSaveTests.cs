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
        private SaveFolder _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = new SaveFolder();
        }

        [TearDown]
        public void TearDown()
        {
            _folder.Dispose();
        }

        [Test]
        public void NothingSaved_OffersNothing()
        {
            var save = Launch();

            save.Clear();

            Assert.IsFalse(save.TryLoad(out _));
            Assert.IsFalse(Launch().TryLoad(out _));
        }

        [Test]
        public void Write_TheNextLaunchHasEveryField()
        {
            var written = Run(12);
            written.LevelStartScore = 9900;
            written.RetriesUsed = 3;
            written.Cards.Add(new HeldCardRecord { Title = "Extra Pen", Stacks = 2 });
            written.FreeCardsDealt = 1;
            written.BonusCard = "Shield";

            Launch().Write(written);

            Assert.IsTrue(Launch().TryLoad(out var run));
            Assert.AreEqual(written.ToJson(), run.ToJson());
        }

        [Test]
        public void Clear_TheNextLaunchOffersNothing()
        {
            var save = Launch();
            save.Write(Run(5));
            save.Write(Run(6));

            save.Clear();

            Assert.IsFalse(save.TryLoad(out _));
            Assert.IsFalse(Launch().TryLoad(out _));
        }

        [Test]
        public void WriteAfterClear_IsOffered()
        {
            var save = Launch();
            save.Write(Run(5));
            save.Clear();

            save.Write(Run(2));

            AssertOffers(2);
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

        [Test]
        public void NewestSaveDamaged_OffersTheLevelBefore()
        {
            var save = Launch();
            save.Write(Run(5));
            save.Write(Run(6));
            _folder.Damage("save.run.b");

            AssertOffers(5);
            AssertOffers(5);
        }

        [Test]
        public void NewestSaveDamaged_TheRunEnds_TheNextLaunchOffersNothing()
        {
            var save = Launch();
            save.Write(Run(5));
            save.Write(Run(6));
            _folder.Damage("save.run.b");

            var next = Launch();
            Assert.IsTrue(next.TryLoad(out var run));
            Assert.AreEqual(5, run.Level);
            next.Clear();

            Assert.IsFalse(next.TryLoad(out _));
            Assert.IsFalse(Launch().TryLoad(out _));
        }

        [Test]
        public void EverythingDamaged_StartsCleanAndSavesAgain()
        {
            var save = Launch();
            save.Write(Run(5));
            save.Write(Run(6));
            _folder.Damage("save.run.a", "save.run.b");

            AssertStartsClean();
        }

        [TestCase("not a run")]
        [TestCase("{\"Version\":1,\"Level\":0,\"Hearts\":3}")]
        [TestCase("{\"Version\":2,\"Level\":30,\"Hearts\":3}")]
        public void SavedRunMakesNoSense_StartsCleanAndSavesAgain(string json)
        {
            Store(new SaveType<SavedRun>("run", ProgressSaves.Run.Version), json);

            AssertStartsClean();
        }

        [Test]
        public void SaveOfANewerVersion_StartsCleanAndSavesAgain()
        {
            Store(new SaveType<SavedRun>("run", ProgressSaves.Run.Version + 1), Run(30).ToJson());

            AssertStartsClean();
        }

        [Test]
        public void FullDisk_PlayGoesOnAndTheNextLaunchHasTheLevelBefore()
        {
            var backend = new FailingBackend();
            var save = new RunSave(new Saves(backend));
            save.Write(Run(5));
            backend.IsFull = true;

            save.Write(Run(6));

            Assert.IsTrue(save.TryLoad(out var played));
            Assert.AreEqual(6, played.Level);
            Assert.IsTrue(new RunSave(new Saves(backend)).TryLoad(out var saved));
            Assert.AreEqual(5, saved.Level);
        }

        [Test]
        public void FullDisk_AFinishedRunIsNotOfferedAgain()
        {
            var backend = new FailingBackend();
            var save = new RunSave(new Saves(backend));
            save.Write(Run(5));
            backend.IsFull = true;

            save.Clear();

            Assert.IsFalse(new RunSave(new Saves(backend)).TryLoad(out _));
        }

        // A new run's reset clears the save: one that couldn't be read just then is none the player gave up.
        [Test]
        public void TheLoadFailsOnce_ClearLeavesTheUnseenRun()
        {
            var backend = new FailingBackend();
            new RunSave(new Saves(backend)).Write(Run(5));
            backend.FailReads = 1;

            var save = new RunSave(new Saves(backend));
            Assert.IsFalse(save.TryLoad(out _));
            backend.FailReads = 1;
            save.Clear();

            Assert.IsTrue(save.TryLoad(out var run));
            Assert.AreEqual(5, run.Level);
        }

        [Test]
        public void TheLoadFails_TheRunPlayedIsSavedAllTheSame()
        {
            var backend = new FailingBackend();
            new RunSave(new Saves(backend)).Write(Run(5));
            backend.FailReads = 1;

            new RunSave(new Saves(backend)).Write(Run(2));

            Assert.IsTrue(new RunSave(new Saves(backend)).TryLoad(out var run));
            Assert.AreEqual(2, run.Level);
        }

        [Test]
        public void NothingCanBeReadOrWrittenForAWhile_TheRunPlayedStaysAndIsSavedLater()
        {
            var backend = new FailingBackend();
            new RunSave(new Saves(backend)).Write(Run(5));
            backend.IsLocked = true;
            var save = new RunSave(new Saves(backend));
            save.Write(Run(2));
            backend.IsLocked = false;

            Assert.IsTrue(save.TryLoad(out var played));
            Assert.AreEqual(2, played.Level);

            save.Write(Run(3));
            Assert.IsTrue(new RunSave(new Saves(backend)).TryLoad(out var saved));
            Assert.AreEqual(3, saved.Level);
        }

        [Test]
        public void ASaveThatMakesNoSenseCannotBeReadForAWhile_TheRunPlayedIsSavedLater()
        {
            var backend = new FailingBackend();
            var saves = new Saves(backend);
            saves.SaveNow(saves.Open(new SaveType<SavedRun>("run", ProgressSaves.Run.Version)),
                new SavedRun { Json = "not a run" });
            backend.IsLocked = true;
            var save = new RunSave(new Saves(backend));
            save.Write(Run(2));
            backend.IsLocked = false;

            save.Write(Run(3));

            Assert.IsTrue(new RunSave(new Saves(backend)).TryLoad(out var saved));
            Assert.AreEqual(3, saved.Level);
        }

        private static RunSnapshot Run(int level)
        {
            return new RunSnapshot { Level = level, Hearts = 3, Seed = level * 11, RunSeconds = 12.5d, Clocked = true };
        }

        // A launch of the game, after a kill too: everything it knows comes from the files.
        private RunSave Launch()
        {
            return new RunSave(_folder.Open());
        }

        private void AssertOffers(int level)
        {
            Assert.IsTrue(Launch().TryLoad(out var run), "No run is offered");
            Assert.AreEqual(level, run.Level);
        }

        private void AssertStartsClean()
        {
            var save = Launch();
            Assert.IsFalse(save.TryLoad(out _));

            save.Write(Run(2));

            AssertOffers(2);
            Assert.That(Kept(), Is.Not.Empty);
        }

        private IReadOnlyList<string> Kept()
        {
            return ProgressSaves.Answer(_folder.Open().ListAsync("run.kept-")).Names.ToArray();
        }

        private void Store(SaveType<SavedRun> type, string json)
        {
            var saves = _folder.Open();
            Assert.AreEqual(SaveStatus.Done, saves.SaveNow(saves.Open(type), new SavedRun { Json = json }).Status);
        }
    }
}
