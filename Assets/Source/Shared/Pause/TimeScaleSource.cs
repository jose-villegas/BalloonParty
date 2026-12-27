namespace BalloonParty.Shared.Pause
{
    public enum TimeScaleSource
    {
        /// <summary>A camera-rig cinematic segment is warping time (slow-mo ramp / restore).</summary>
        Cinematic,

        /// <summary>The level-up popup freezes the world (0) while it is on screen.</summary>
        LevelUpPopup,

        /// <summary>The level-transition Ascent's slow-mo while the old level's balloons pop.</summary>
        LevelTransition,

        /// <summary>A shot's doomed 'last breath' — bullet-time while it drifts to the wall it dies on.</summary>
        LastShield,

        /// <summary>A brief slow-mo dip as a piercing shot discharges — shattering the toughs it plowed.</summary>
        PierceDischarge,

        /// <summary>The level-up ceremony's tipping beat and its hand-off to the popup. Claimed
        /// EXCLUSIVELY for the beat so a doomed shot's LastShield curve can't drag it slower than the
        /// ceremony asked for.</summary>
        LevelUpCeremony,

        /// <summary>An editor tool holding the world still to take a shot (<c>Editor/ReadmeShotCapture</c>);
        /// claimed exclusively, so nothing in play moves it on.</summary>
        Capture,

        /// <summary>Play coming back after a card reveal held the board: eased up from a standstill once the card
        /// is out (<c>Game/CardReveal/CardRevealBoardHold</c>).</summary>
        CardReveal,

        /// <summary>The settings menu holds the world still (0) while it is open in play.</summary>
        Menu,

        RewardPop
    }
}
