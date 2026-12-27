using System;

namespace BalloonParty.Game.Run
{
    /// <summary>The interrupted run's document, as <see cref="RunSave" /> saves it: a <see cref="RunSnapshot" />.</summary>
    [Serializable]
    internal sealed class SavedRun
    {
        public string Json;
    }
}
