namespace BalloonParty.Configuration
{
    /// <summary>
    ///     What one quality costs, as shares of the game as it is made (High is 1 everywhere, no frame-rate cap).
    ///     Each scales a base value from its own config; none replaces one.
    /// </summary>
    internal interface IGraphicsQualityTier
    {
        /// <summary>The share of the screen's resolution the cameras draw at (URP's render scale).</summary>
        float RenderScale { get; }

        /// <summary>The fastest frame rate the game asks for, or 0 for the display's own.</summary>
        int MaxFrameRate { get; }

        /// <summary>
        ///     The share of their resolution the buffers sized from the screen get (the scene capture, the effects
        ///     maps, the clearing mask), on top of <see cref="RenderScale" />.
        /// </summary>
        float ScreenBufferScale { get; }

        /// <summary>How many times longer the scene capture and the light field wait between refreshes.</summary>
        float RefreshScale { get; }

        /// <summary>The share of the dust specks that may be alive at once.</summary>
        float SpeckShare { get; }
    }
}
