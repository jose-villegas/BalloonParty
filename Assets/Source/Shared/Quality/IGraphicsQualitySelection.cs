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
        ///     On Auto, lowers what Auto gives this device by one quality and keeps it so on the device: play found the
        ///     quality too slow to hold. False, and nothing changes, off Auto or at Low.
        /// </summary>
        bool StepDownAuto();
    }
}
