using System;

namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     The interrupted run's document, as <see cref="RunSave" /> saves it: a <see cref="RunSnapshot" /> as the
    ///     very text the prefs hold, so the two can be compared, or empty for no run.
    /// </summary>
    [Serializable]
    internal sealed class SavedRun
    {
        public string Json;

        /// <summary>The text of the run that was finished last, until another is saved.</summary>
        public string Finished;
    }
}
