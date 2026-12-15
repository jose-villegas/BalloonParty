using Shared.Haptics;

namespace BalloonParty.Haptics
{
    /// <summary>Plays a pulse at the player's vibration strength.</summary>
    internal interface IHapticPlayer
    {
        void Play(in HapticPulse pulse);
    }
}
