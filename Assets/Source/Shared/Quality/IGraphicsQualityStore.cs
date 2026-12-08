namespace BalloonParty.Shared.Quality
{
    /// <summary>Where <see cref="GraphicsQualityModel" /> keeps the player's quality choice between launches.</summary>
    internal interface IGraphicsQualityStore
    {
        GraphicsQualityChoice Read();

        void Write(GraphicsQualityChoice choice);

        void Flush();
    }
}
