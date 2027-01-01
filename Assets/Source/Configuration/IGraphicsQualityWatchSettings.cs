namespace BalloonParty.Configuration
{
    /// <summary>When Auto gives up a quality the device can't hold (<c>GraphicsQualityWatcher</c>).</summary>
    internal interface IGraphicsQualityWatchSettings
    {
        /// <summary>A frame slower than this rate is slow, whatever the game asks for.</summary>
        int SlowBelowFps { get; }

        /// <summary>
        ///     Under a target below <see cref="SlowBelowFps" /> (a run pinned at 30), a frame is slow only past this many
        ///     times the target's length.
        /// </summary>
        float MissedTargetFactor { get; }

        /// <summary>The play time one verdict is taken over.</summary>
        float WindowSeconds { get; }

        /// <summary>The share of a window's time spent in slow frames that makes the window slow.</summary>
        float SlowTimeShare { get; }

        /// <summary>Slow windows in a row that step Auto down a quality.</summary>
        int SlowWindowsToStep { get; }

        /// <summary>
        ///     How much shorter the mean frame has to get under a lower quality, as a share, for the step to be kept. A
        ///     smaller gain means quality isn't what was slow.
        /// </summary>
        float MinStepGain { get; }

        /// <summary>A frame longer than this is a load or a return from the background, and is left out.</summary>
        float HitchSeconds { get; }

        /// <summary>Play time left out after play starts or resumes, or the quality changes, while it settles.</summary>
        float SettleSeconds { get; }
    }
}
