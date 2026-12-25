using System;
using System.IO;
using System.Threading.Tasks;
using Shared.Persistence;
using UnityEngine;
using VContainer;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     The player's progress on the device: which documents there are, and the one place that knows where they
    ///     are kept.
    /// </summary>
    internal static class ProgressSaves
    {
        internal const string Folder = "saves";

        internal static readonly SaveType<RunRecord> Best = BestNamed("best");

        /// <summary>
        ///     Of the snapshot's version, so a run saved by a newer game is left for that game. Raising it needs a
        ///     step (<c>Upgrade</c>), or every run saved before is unreadable.
        /// </summary>
        internal static readonly SaveType<SavedRun> Run =
            new SaveType<SavedRun>("run", RunSnapshot.CurrentVersion).Check(FindProblem);

        /// <summary>
        ///     Files on the device. While the editor runs tests nothing outlives the game, so one that loads the real
        ///     scenes can't touch the progress of whoever runs it. A player has no such branch: there it would lose
        ///     the player's progress without a word.
        /// </summary>
        internal static void RegisterProgressSaves(this IContainerBuilder builder)
        {
#if UNITY_EDITOR
            if (RealStore.IsRefused)
            {
                builder.RegisterInstance<ISaves>(new Saves(new MemoryBackend()));
                builder.RegisterInstance<IDevicePrefs>(new MemoryPrefs());
                return;
            }
#endif

            builder.RegisterInstance<ISaves>(
                new Saves(new FileBackend(Path.Combine(Application.persistentDataPath, Folder))));
            builder.RegisterInstance<IDevicePrefs>(new DevicePrefs());
        }

        /// <summary>The best run's document under another name, as one that was set aside has.</summary>
        internal static SaveType<RunRecord> BestNamed(string name)
        {
            return new SaveType<RunRecord>(name, version: 1)
                .Check(record => record.BestLevel < 0 || record.BestScore < 0 ? "A best below zero" : null);
        }

        /// <summary>Saves and has the answer when it returns, so a kill right after it loses nothing.</summary>
        internal static SaveAnswer<T> SaveNow<T>(this ISaves saves, ISaveDocument<T> document, T whole) where T : class
        {
            var saving = document.SaveAsync(whole);
            Answer(saves.FlushAsync());
            return Answer(saving);
        }

        /// <summary>The answer of a store on the device, which is there when the call returns.</summary>
        internal static T Answer<T>(Task<T> asked)
        {
            Answer((Task)asked);
            return asked.Result;
        }

        private static string FindProblem(SavedRun run)
        {
            return run.Json == null || (run.Json.Length > 0 && !RunSnapshot.TryParse(run.Json, out _))
                ? "It holds no run that can be played"
                : null;
        }

        // Waiting here for a store that answers later would hang the game for good.
        private static void Answer(Task asked)
        {
            if (!asked.IsCompleted)
            {
                throw new InvalidOperationException("Progress needs a store that answers at once.");
            }

            asked.GetAwaiter().GetResult();
        }
    }
}
