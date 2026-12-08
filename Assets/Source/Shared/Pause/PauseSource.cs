namespace BalloonParty.Shared.Pause
{
    public enum PauseSource
    {
        /// <summary>Cinematic sequence is playing (e.g. level-up trail pan-in).</summary>
        Cinematic,

        /// <summary>A modal overlay has taken control of the screen (e.g. level-up popup).</summary>
        LevelUp,

        // Explicit values keep the numbering from before Overflow (2) was removed.

        /// <summary>The board is being cleared and re-populated for the new level (the Ascent).</summary>
        LevelTransition = 3,

        /// <summary>The debug cheat console is open — holds the thrower so stray fires don't disturb testing.</summary>
        Cheat = 4,

        /// <summary>A card reveal is playing over play (a retry's bonus card): the player can't aim through it.</summary>
        CardReveal = 5,

        /// <summary>The settings menu is open in play, or the player left the run for the launch screen through
        /// it: held until a run reset (Continue, or a new run) lets go of every source.</summary>
        Menu = 6
    }
}
