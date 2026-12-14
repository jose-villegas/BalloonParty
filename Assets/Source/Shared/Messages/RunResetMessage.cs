namespace BalloonParty.Shared.Messages
{
    /// <summary>Broadcast after every <c>IRunResettable</c> has reset, for views that can't reset reactively (e.g. score progress bars, loaded projectile).</summary>
    public readonly struct RunResetMessage
    {
        /// <summary>True when the board was reset in the same pass (an immediate restart); false when a
        /// transition cinematic owns the board swap and signals completion via <c>RunRestartCompletedMessage</c>.</summary>
        public readonly bool BoardReset;

        /// <summary>True for the reset that puts the game back as boot shows it on the return to the launch screen:
        /// the run's save stays for Continue there.</summary>
        public readonly bool KeepsSave;

        public RunResetMessage(bool boardReset, bool keepsSave = false)
        {
            BoardReset = boardReset;
            KeepsSave = keepsSave;
        }
    }
}
