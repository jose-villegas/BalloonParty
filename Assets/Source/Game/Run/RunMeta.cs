using System;
using BalloonParty.Shared.Diagnostics;
using Shared.Persistence;
using UniRx;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     <see cref="IRunMeta" /> kept twice: as a document of <see cref="ISaves" />, and under the keys builds up
    ///     to 0.0.13 use. Each best is the higher of the two, so neither an update, nor going back to such a build
    ///     and playing on there, nor the loss of one of them takes a best away.
    /// </summary>
    internal class RunMeta : IRunMeta
    {
        internal const string BestLevelKey = "BestLevel";
        internal const string BestScoreKey = "BestScore";

        private const string LogTag = "RunMeta";

        private readonly ISaves _saves;
        private readonly ISaveDocument<RunRecord> _document;
        private readonly IDevicePrefs _prefs;
        private readonly ReactiveProperty<int> _bestLevel = new();
        private readonly ReactiveProperty<int> _bestScore = new();

        private bool HasBest => _bestLevel.Value > 0 || _bestScore.Value > 0;

        public IReadOnlyReactiveProperty<int> BestLevel => _bestLevel;
        public IReadOnlyReactiveProperty<int> BestScore => _bestScore;

        public RunMeta(ISaves saves, IDevicePrefs prefs)
        {
            _saves = saves;
            _document = saves.Open(ProgressSaves.Best);
            _prefs = prefs;
            Load();
        }

        public void RecordRun(int level, int score)
        {
            if (Raise(level, score))
            {
                SavePrefs();
                SaveDocument();
            }
        }

        private void Load()
        {
            var answer = ProgressSaves.Answer(_document.LoadAsync());
            var isNewer = answer.Status == SaveStatus.NewerVersion;
            if (answer.Status != SaveStatus.Done && answer.Status != SaveStatus.Missing)
            {
                Log.Warn(LogTag, $"The best run's save gave {answer.Status}: {answer.Detail}");
            }

            // Kept under another name, it no longer stands in the way of the next save. One of a newer version stays
            // where that version finds it.
            if (answer.Status == SaveStatus.Unreadable)
            {
                ProgressSaves.Answer(_document.SetAsideAsync());
            }

            var stored = answer.TryGetCurrent(out var state) ? state.Value : new RunRecord();
            var isStored = answer.Status == SaveStatus.Done;
            var prefsLevel = _prefs.GetInt(BestLevelKey);
            var prefsScore = _prefs.GetInt(BestScoreKey);
            Raise(stored.BestLevel, stored.BestScore);
            Raise(prefsLevel, prefsScore);
            if (!HasBest)
            {
                RaiseFromKept();
            }

            if (prefsLevel != _bestLevel.Value || prefsScore != _bestScore.Value)
            {
                SavePrefs();
            }

            if (!isNewer && HasBest && (!isStored || !IsBest(stored)))
            {
                SaveDocument();
            }
        }

        // A kill right after a damaged save was set aside leaves its best, or the one before it, only there.
        private void RaiseFromKept()
        {
            var kept = ProgressSaves.Answer(_saves.ListAsync(ProgressSaves.Best.Name + ".kept-"));
            foreach (var name in kept.Names)
            {
                var answer = ProgressSaves.Answer(_saves.Open(ProgressSaves.BestNamed(name)).LoadAsync());
                if (answer.TryGetCurrent(out var state) && Raise(state.Value.BestLevel, state.Value.BestScore))
                {
                    Log.Warn(LogTag, $"The best run was only left in {name}");
                }
            }
        }

        private bool Raise(int level, int score)
        {
            var raised = level > _bestLevel.Value || score > _bestScore.Value;
            _bestLevel.Value = Math.Max(level, _bestLevel.Value);
            _bestScore.Value = Math.Max(score, _bestScore.Value);
            return raised;
        }

        private bool IsBest(RunRecord record)
        {
            return record.BestLevel == _bestLevel.Value && record.BestScore == _bestScore.Value;
        }

        private void SavePrefs()
        {
            _prefs.SetInt(BestLevelKey, _bestLevel.Value);
            _prefs.SetInt(BestScoreKey, _bestScore.Value);
            _prefs.Save();
        }

        private void SaveDocument()
        {
            var answer = SaveBest();

            // Something is stored that this game hasn't seen: another copy of it saved, or the load had failed.
            if (answer.Status == SaveStatus.Conflict)
            {
                if (answer.TryGetCurrent(out var stored) && Raise(stored.Value.BestLevel, stored.Value.BestScore))
                {
                    SavePrefs();
                }

                _document.Rebase(answer);
                answer = SaveBest();
            }

            if (answer.Status != SaveStatus.Done)
            {
                Log.Warn(LogTag, $"The best run is only in the prefs; its save gave {answer.Status}: {answer.Detail}");
            }
        }

        private SaveAnswer<RunRecord> SaveBest()
        {
            return _saves.SaveNow(_document,
                new RunRecord { BestLevel = _bestLevel.Value, BestScore = _bestScore.Value });
        }
    }
}
