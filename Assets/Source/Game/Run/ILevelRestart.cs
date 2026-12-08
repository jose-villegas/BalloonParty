namespace BalloonParty.Game.Run
{
    internal interface ILevelRestart
    {
        /// <summary>
        ///     Starts the level being played again as it began: the score, hearts and cards it began with, spending no
        ///     retry. With nothing saved for it (a new run's first level), a new run.
        /// </summary>
        void RestartLevel();
    }
}
