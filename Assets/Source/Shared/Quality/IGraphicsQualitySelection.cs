namespace BalloonParty.Shared.Quality
{
    /// <summary>The player's side of the graphics quality: what they chose, and what Auto would give them.</summary>
    internal interface IGraphicsQualitySelection : IGraphicsQuality
    {
        /// <summary>The quality Auto gives this device: the launch-time pick, under any ceiling play has set.</summary>
        GraphicsQuality Detected { get; }

        GraphicsQualityChoice Choice { get; }

        /// <summary>Holds at once; <see cref="Save" /> keeps it past a kill.</summary>
        void Choose(GraphicsQualityChoice choice);

        void Save();

        /// <summary>
        ///     On Auto, lowers what Auto gives this device by one quality, on trial: play found the quality too slow to
        ///     hold. It lasts until <see cref="KeepAutoStep" /> or <see cref="UndoAutoStep" />, and a launch forgets it.
        ///     False, and nothing changes, off Auto or at Low.
        /// </summary>
        bool StepDownAuto();

        /// <summary>The step on trial made play faster: keeps it on the device.</summary>
        void KeepAutoStep();

        /// <summary>The step on trial didn't help, so quality isn't what was slow: gives the quality back.</summary>
        void UndoAutoStep();
    }
}
