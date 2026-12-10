namespace BalloonParty.Game.Run
{
    /// <summary>
    ///     The run's play time, what the leaderboard ranks a level's reaching by (PLAN-Leaderboards). It counts
    ///     only while the board is live, and a retry keeps it, so the time a failed attempt took stays on it.
    /// </summary>
    internal interface IRunClock
    {
        /// <summary>Seconds of live play since the run began.</summary>
        double Seconds { get; }

        /// <summary>
        ///     Whether the time is known from the run's start: false for a run resumed from a save written before
        ///     the clock was, which the leaderboard leaves out.
        /// </summary>
        bool Ranked { get; }
    }
}
