namespace BalloonParty.Haptics
{
    /// <summary>Where <see cref="GameHaptics" /> keeps the player's vibration strength between launches.</summary>
    internal interface IVibrationStore
    {
        float Read(float fallback);

        void Write(float level);

        void Flush();
    }
}
