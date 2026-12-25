namespace BalloonParty.Game.Run
{
    /// <summary><see cref="IRunSave" /> as one JSON string in <c>PlayerPrefs</c>, beside the best-run record.</summary>
    internal sealed class PlayerPrefsRunSave : IRunSave
    {
        internal const string Key = "RunSave";

        private readonly IDevicePrefs _prefs;

        public PlayerPrefsRunSave(IDevicePrefs prefs)
        {
            _prefs = prefs;
        }

        public bool TryLoad(out RunSnapshot snapshot)
        {
            if (RunSnapshot.TryParse(_prefs.GetString(Key), out snapshot))
            {
                return true;
            }

            // Dropped once, so a bad save doesn't warn on every launch.
            if (_prefs.HasKey(Key))
            {
                Clear();
            }

            return false;
        }

        // Saved at once: the point is surviving a kill that gives no warning.
        public void Write(RunSnapshot snapshot)
        {
            _prefs.SetString(Key, snapshot.ToJson());
            _prefs.Save();
        }

        public void Clear()
        {
            if (!_prefs.HasKey(Key))
            {
                return;
            }

            _prefs.DeleteKey(Key);
            _prefs.Save();
        }
    }
}
