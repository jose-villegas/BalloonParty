#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using BalloonParty.Game.Run;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BalloonParty.Tests.PlayMode
{
    /// <summary>
    ///     The real Game scene, played by tests, leaves the progress of whoever runs them alone. The tests here only
    ///     read the real prefs and saves.
    /// </summary>
    public class RealProgressPlayModeTests : PlayModeGameTest
    {
        [UnityTest]
        public IEnumerator ProgressSavedByATest_StaysInMemory()
        {
            var level = PlayerPrefs.GetInt(RunMeta.BestLevelKey, -1);
            var score = PlayerPrefs.GetInt(RunMeta.BestScoreKey, -1);
            var run = PlayerPrefs.GetString(RunSave.Key, null);
            var clock = PlayerPrefs.GetString(PlayerPrefsRunClockStore.Key, null);
            var saves = ReadRealSaves();
            yield return LoadGameScene();

            var prefs = Resolve<IDevicePrefs>();
            Assert.IsInstanceOf<MemoryPrefs>(prefs);

            // Above the real best and above any the tests before this one left in the same game's memory.
            var meta = Resolve<IRunMeta>();
            var newLevel = Mathf.Max(level, meta.BestLevel.Value) + 1;
            var newScore = Mathf.Max(score, meta.BestScore.Value) + 1;
            meta.RecordRun(newLevel, newScore);
            Resolve<IRunSave>().Write(new RunSnapshot { Level = newLevel, Hearts = 1 });
            Resolve<IRunClockStore>().Write(1, 2d);

            Assert.AreEqual(newLevel, prefs.GetInt(RunMeta.BestLevelKey));
            Assert.IsTrue(prefs.HasKey(RunSave.Key));
            Assert.AreEqual("1:2", prefs.GetString(PlayerPrefsRunClockStore.Key));
            Resolve<IRunSave>().Clear();

            Assert.AreEqual(level, PlayerPrefs.GetInt(RunMeta.BestLevelKey, -1));
            Assert.AreEqual(score, PlayerPrefs.GetInt(RunMeta.BestScoreKey, -1));
            Assert.AreEqual(run, PlayerPrefs.GetString(RunSave.Key, null));
            Assert.AreEqual(clock, PlayerPrefs.GetString(PlayerPrefsRunClockStore.Key, null));
            CollectionAssert.AreEqual(saves, ReadRealSaves());
        }

        // Empty when there is no such folder, so one that a test makes counts as a change once it holds a file.
        private static string[] ReadRealSaves()
        {
            var folder = Path.Combine(Application.persistentDataPath, ProgressSaves.Folder);
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder).OrderBy(path => path, StringComparer.Ordinal)
                    .Select(path => Path.GetFileName(path) + ":" + Convert.ToBase64String(File.ReadAllBytes(path)))
                    .ToArray()
                : Array.Empty<string>();
        }
    }
}
#endif
