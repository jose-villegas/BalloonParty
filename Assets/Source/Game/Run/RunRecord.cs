using System;

namespace BalloonParty.Game.Run
{
    /// <summary>The best run's document, as <see cref="RunMeta" /> saves it.</summary>
    [Serializable]
    internal sealed class RunRecord
    {
        public int BestLevel;
        public int BestScore;
    }
}
