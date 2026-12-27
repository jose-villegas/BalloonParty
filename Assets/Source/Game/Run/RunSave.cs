using System;
using System.Globalization;
using BalloonParty.Shared.Diagnostics;
using Shared.Persistence;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     <see cref="IRunSave" /> kept twice, as the same text: in a document of <see cref="ISaves" />, and under the
    ///     key builds up to 0.0.13 use. A run goes to the key first, so a key that differs from the document was
    ///     written later, by such a build or right before a kill, and wins, unless it is the run the document says was
    ///     finished. An empty key never takes a run away.
    ///     What can't be read is kept under a name of its own and never offered.
    /// </summary>
    internal sealed class RunSave : IRunSave
    {
        internal const string Key = "RunSave";

        private const string LogTag = "RunSave";

        private readonly ISaves _saves;
        private readonly ISaveDocument<SavedRun> _document;
        private readonly IDevicePrefs _prefs;

        private string _json = string.Empty;
        private string _finished = string.Empty;
        private bool _loaded;

        // The document couldn't be reached, and there was no other word of a run.
        private bool _mayHoldUnseen;

        public RunSave(ISaves saves, IDevicePrefs prefs)
        {
            _saves = saves;
            _document = saves.Open(ProgressSaves.Run);
            _prefs = prefs;
        }

        public bool TryLoad(out RunSnapshot snapshot)
        {
            Load();
            return RunSnapshot.TryParse(_json, out snapshot);
        }

        // Saved at once: the point is surviving a kill that gives no warning.
        public void Write(RunSnapshot snapshot)
        {
            Load();
            _json = snapshot.ToJson();
            _finished = string.Empty;
            SavePrefs();
            SaveDocument();
        }

        // The document says that there is no run, rather than being deleted: deleting takes the state before along.
        // It goes first and names the run, so that after a kill in between neither copy brings it back.
        public void Clear()
        {
            Load();
            if (_json.Length == 0)
            {
                return;
            }

            _finished = _json;
            _json = string.Empty;
            SaveDocument();
            SavePrefs();
        }

        // Once, unless the document couldn't be reached: then each use asks again.
        private void Load()
        {
            if (_loaded)
            {
                return;
            }

            var answer = ProgressSaves.Answer(_document.LoadAsync());
            _loaded = answer.Status is SaveStatus.Done or SaveStatus.Missing or SaveStatus.Unreadable
                or SaveStatus.NewerVersion;
            if (answer.Status != SaveStatus.Done && answer.Status != SaveStatus.Missing)
            {
                Log.Warn(LogTag, $"The saved run's document gave {answer.Status}: {answer.Detail}");
            }

            // Kept under another name, it no longer stands in the way of the next save. One of a newer version stays
            // where that version finds it.
            if (answer.Status == SaveStatus.Unreadable)
            {
                ProgressSaves.Answer(_document.SetAsideAsync());
            }

            var isStored = answer.TryGetCurrent(out var state);
            Reconcile(isStored ? state.Value.Json : string.Empty, isStored ? state.Value.Finished : string.Empty);
            _mayHoldUnseen = !_loaded && _json.Length == 0;
            if (answer.Status == SaveStatus.NewerVersion)
            {
                return;
            }

            var isInStep = answer.Status == SaveStatus.Done && state.Value.Json == _json;
            if (_loaded && !isInStep && _json.Length > 0)
            {
                SaveDocument();
            }
        }

        // A key that differs is taken as the later one; nothing tells which is. Should a write reach the document and not
        // the prefs' own file, the older key wins, and the run goes back to the level saved before: at most that is lost.
        private void Reconcile(string stored, string finished)
        {
            var old = _prefs.GetString(Key);
            var isFinished = old.Length > 0 && old == finished;
            if (old.Length > 0 && !isFinished && RunSnapshot.TryParse(old, out _))
            {
                _json = old;
                return;
            }

            // An unreadable key stays where it is if it can't be kept elsewhere.
            _json = stored;
            if (isFinished || (old.Length > 0 ? KeepAside(old) : stored.Length > 0))
            {
                SavePrefs();
            }
        }

        private void SavePrefs()
        {
            if (_json.Length > 0)
            {
                _prefs.SetString(Key, _json);
            }
            else
            {
                _prefs.DeleteKey(Key);
            }

            _prefs.Save();
        }

        private void SaveDocument()
        {
            var answer = SaveJson();

            // Something is stored that this game hasn't seen: another copy of it saved, or the load had failed. The run
            // played here goes on, but one that was never offered is kept.
            if (answer.Status == SaveStatus.Conflict)
            {
                if (_mayHoldUnseen && answer.TryGetCurrent(out var stored) && stored.Value.Json.Length > 0)
                {
                    KeepAside(stored.Value.Json);
                }

                _document.Rebase(answer);
                answer = SaveJson();
            }

            if (answer.Status == SaveStatus.Done)
            {
                _loaded = true;
                _mayHoldUnseen = false;
                return;
            }

            Log.Warn(LogTag, $"The run is only in the prefs; its document gave {answer.Status}: {answer.Detail}");
        }

        private SaveAnswer<SavedRun> SaveJson()
        {
            return _saves.SaveNow(_document, new SavedRun { Json = _json, Finished = _finished });
        }

        private bool KeepAside(string json)
        {
            var name = ProgressSaves.Run.Name + ".kept-" +
                DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture);

            // Without the check: it is kept because it may not pass it.
            var kept = _saves.Open(new SaveType<SavedRun>(name, ProgressSaves.Run.Version));
            var answer = _saves.SaveNow(kept, new SavedRun { Json = json });
            Log.Warn(LogTag, $"A saved run that isn't offered is kept as {name}: {answer.Status} {answer.Detail}");
            return answer.Status == SaveStatus.Done;
        }
    }
}
