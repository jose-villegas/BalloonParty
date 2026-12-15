namespace BalloonParty.Shared.Quality
{
    /// <summary>Where <see cref="GraphicsQualityModel" /> keeps the player's quality choice between launches.</summary>
    internal interface IGraphicsQualityStore
    {
        GraphicsQualityChoice Read();

        void Write(GraphicsQualityChoice choice);

        /// <summary>
        ///     The highest quality Auto may give this device, once play found it too slow; null if it never was in this
        ///     build of the game, as an update may be faster.
        /// </summary>
        GraphicsQuality? ReadAutoCeiling();

        void WriteAutoCeiling(GraphicsQuality ceiling);

        void Flush();
    }
}
