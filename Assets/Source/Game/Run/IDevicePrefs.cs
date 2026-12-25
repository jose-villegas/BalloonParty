namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     The device's <c>PlayerPrefs</c>, for the player's progress: the run's clock, and the keys builds up
    ///     to 0.0.13 keep the best run and the saved run under, read and written in step with their saves. Progress reaches the
    ///     prefs only through this, so tests can be kept away from the real ones.
    /// </summary>
    internal interface IDevicePrefs
    {
        /// <summary>The number under the key, or 0 when there is none.</summary>
        int GetInt(string key);

        void SetInt(string key, int value);

        /// <summary>The text under the key, or an empty one when there is none.</summary>
        string GetString(string key);

        void SetString(string key, string value);

        bool HasKey(string key);

        void DeleteKey(string key);

        void Save();
    }
}
