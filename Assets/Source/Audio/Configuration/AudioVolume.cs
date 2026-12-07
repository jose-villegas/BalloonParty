namespace BalloonParty.Audio.Configuration
{
    /// <summary>
    ///     A volume the player sets in the launch screen's settings. Effects is every sound but the music (the
    ///     Gameplay, UI and Stinger channels' mixer group). Append only: serialized by ordinal.
    /// </summary>
    internal enum AudioVolume
    {
        Effects,
        Music
    }
}
