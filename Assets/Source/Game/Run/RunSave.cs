using BalloonParty.Shared.Diagnostics;
using Shared.Persistence;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     <see cref="IRunSave" /> as a document of <see cref="ISaves" />. When the newest save is damaged, the level
    ///     saved before it is offered. What can't be read at all is set aside, and the game starts clean.
    /// </summary>
    internal sealed class RunSave : IRunSave
    {
        private const string LogTag = "RunSave";

        private readonly ISaves _saves;
        private readonly ISaveDocument<SavedRun> _document;

        private string _json = string.Empty;
        private bool _loaded;

        public RunSave(ISaves saves)
        {
            _saves = saves;
            _document = saves.Open(ProgressSaves.Run);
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

            // From here on this is the run, even if what is stored couldn't be read: a later load must not replace it.
            _loaded = true;
            SaveDocument();
        }

        // Deleted, as that works on a full disk too, and takes the level saved before along.
        public void Clear()
        {
            Load();
            if (_json.Length == 0)
            {
                return;
            }

            _json = string.Empty;
            var answer = ProgressSaves.Answer(_document.DeleteAsync());
            if (answer.Status != SaveStatus.Done && answer.Status != SaveStatus.Missing)
            {
                Log.Warn(LogTag, $"The finished run is still saved: {answer.Status} {answer.Detail}");
            }
        }

        // Once, unless the save couldn't be reached: then each use asks again, until a run is played here.
        private void Load()
        {
            if (_loaded)
            {
                return;
            }

            var answer = ProgressSaves.Answer(_document.LoadAsync());
            _loaded = answer.Status is SaveStatus.Done or SaveStatus.Missing || IsUnreadable(answer);
            if (answer.TryGetCurrent(out var state))
            {
                _json = state.Value.Json;
            }

            if (answer.Status != SaveStatus.Done && answer.Status != SaveStatus.Missing)
            {
                Log.Warn(LogTag, $"The saved run gave {answer.Status}: {answer.Detail}");
            }
        }

        private void SaveDocument()
        {
            var answer = SaveJson();

            // Something is stored that this game hasn't seen: another copy of it saved, or the load had failed. The run
            // played here goes on.
            if (answer.Status == SaveStatus.Conflict)
            {
                _document.Rebase(answer);
                answer = SaveJson();
            }
            else if (IsUnreadable(answer))
            {
                // It would stand in the way of every save. Only now, as until then the level before is offered from it.
                ProgressSaves.Answer(_document.SetAsideAsync());
                answer = SaveJson();
            }

            if (answer.Status != SaveStatus.Done)
            {
                Log.Warn(LogTag, $"The run isn't saved: {answer.Status} {answer.Detail}");
            }
        }

        private SaveAnswer<SavedRun> SaveJson()
        {
            return _saves.SaveNow(_document, new SavedRun { Json = _json });
        }

        private static bool IsUnreadable(SaveAnswer<SavedRun> answer)
        {
            return answer.Status is SaveStatus.Unreadable or SaveStatus.NewerVersion;
        }
    }
}
