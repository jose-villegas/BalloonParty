namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     Where the run clock is kept during a level, between the run's level-boundary saves, so closing the app
    ///     mid-level can't take back the time an attempt took. Tagged with the run's seed, so a resume takes only
    ///     its own run's time.
    /// </summary>
    internal interface IRunClockStore
    {
        bool TryLoad(int runSeed, out double seconds);

        void Write(int runSeed, double seconds);

        void Clear();
    }
}
