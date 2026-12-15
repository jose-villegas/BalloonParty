namespace BalloonParty.Shared
{
    /// <summary>Run-level rules: starting hit points, retry allowance, the level-complete beat and upgrade cards.</summary>
    public interface IRunConfig
    {
        int StartingHitPoints { get; }

        /// <summary>
        ///     Hearts given back at each level-up, never past <see cref="StartingHitPoints" />; set it to
        ///     <see cref="StartingHitPoints" /> to refill to full, 0 for none.
        /// </summary>
        int LevelUpHeartRefill { get; }

        /// <summary>How many times the player may retry at the level reached, per run (0 or less = unlimited).</summary>
        int MaxRetries { get; }

        /// <summary>
        ///     Free retries per run; every retry after them needs an ad (0 = retries never need one).
        /// </summary>
        int RetriesBeforeAd { get; }

        /// <summary>The AdMob interstitial unit a plain retry plays on Android; empty for Google's test unit.</summary>
        string RetryAdUnitAndroid { get; }

        /// <summary>The AdMob rewarded unit a bonus retry plays on Android; empty for Google's test unit.</summary>
        string RewardedAdUnitAndroid { get; }

        /// <summary>Unscaled seconds a retry waits for an ad still loading before going on without one.</summary>
        float AdLoadTimeout { get; }

        /// <summary>
        ///     Whether continuing a colour streak grants a projectile shield. Off makes items the only
        ///     source of shields — a balance experiment; see <c>Projectile/README.md</c>.
        /// </summary>
        bool StreakGrantsShields { get; }

        /// <summary>
        ///     A ball deflecting off balloons this many times in a row without touching a wall earns a shield,
        ///     and again at each multiple; 0 = never. See <see cref="DeflectChainRule" />.
        /// </summary>
        int DeflectChainShieldEvery { get; }

        /// <summary>
        ///     Whether shields are placed along a flight the thrower can fly, rather than by the
        ///     plain weighted draw. Off restores the previous random placement.
        /// </summary>
        bool PlanShieldChains { get; }

        /// <summary>Tuning for that placement; unread while <see cref="PlanShieldChains" /> is off.</summary>
        IShieldChainSettings ShieldChain { get; }

        /// <summary>Seconds over which timeScale ramps from 1 to <see cref="LevelCompleteRampUpScale"/> after the completing flight ends.</summary>
        float LevelCompleteRampUpDuration { get; }

        /// <summary>Peak timeScale during the post-flight ramp-up (e.g. 2 = double speed).</summary>
        float LevelCompleteRampUpScale { get; }

        /// <summary>
        ///     Unscaled seconds after the level-complete beat before balls still in flight are popped
        ///     (force-destroyed; no new hits) so the level-up can present. 0 = wait for them to die.
        /// </summary>
        float LevelCompleteFlightGrace { get; }

        /// <summary>The upgrade cards a level-up deals, and how often.</summary>
        IUpgradeSettings Upgrades { get; }

        /// <summary>Help that comes only when the player needs it.</summary>
        IAssistSettings Assist { get; }
    }
}
