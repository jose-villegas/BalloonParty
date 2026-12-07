namespace BalloonParty.Game
{
    /// <summary>The launch screen's way out into the game: the cloud ascent, then the switch. Taken once.</summary>
    internal interface ILaunchAscent
    {
        bool Triggered { get; }

        void Play();
    }
}
