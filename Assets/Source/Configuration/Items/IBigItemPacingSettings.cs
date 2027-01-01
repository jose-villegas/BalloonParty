namespace BalloonParty.Configuration.Items
{
    /// <summary>
    ///     How the items whose effects fill the screen (<see cref="ItemSettings.BigEffect" />) are spread over the
    ///     board's cycles (<c>IBoardBeat</c>) instead of all landing with the wave that rolled them.
    /// </summary>
    public interface IBigItemPacingSettings
    {
        /// <summary>How far into each cycle the big items land, 0 to 1: 0.5 is half a cycle after it starts.</summary>
        float CycleShare { get; }

        /// <summary>How many big items land each cycle. 0 switches the pacing off: they land with their wave.</summary>
        int PerCycle { get; }

        /// <summary>How many big items may wait for their turn. One rolled while this many wait is lost.</summary>
        int MaxWaiting { get; }
    }
}
