using BalloonParty.Shared;
using UnityEngine;

namespace BalloonParty.Haptics
{
    /// <summary>How long a lance's run to its wall lasts in real seconds, through the slow motion it flies in.</summary>
    internal static class LanceFlight
    {
        private const float GlideStep = 0.005f;

        // A time scale curve that ends at a standstill would never reach the wall.
        private const float LongestGlide = 4f;

        /// <param name="gameSeconds">The run's length at full speed.</param>
        /// <param name="timeScale">How fast the game runs as the run begins.</param>
        /// <param name="slowSeconds">How long it runs so, in real seconds, before it is back at full speed.</param>
        internal static float RunSeconds(float gameSeconds, float timeScale, float slowSeconds)
        {
            if (timeScale <= 0f)
            {
                return gameSeconds;
            }

            var slowed = gameSeconds / timeScale;
            return slowed <= slowSeconds ? slowed : slowSeconds + (gameSeconds - (slowSeconds * timeScale));
        }

        /// <summary>
        ///     The last breath: a glide that takes its time whatever its length, slowed by a curve over real time
        ///     while the ball flies alone (<c>ProjectileDoomedTimeScaleController</c>).
        /// </summary>
        internal static float GlideSeconds(IProjectileFlightConfig config, bool slowed)
        {
            var duration = config.LastShieldApproachDuration;
            if (!slowed || duration <= 0f)
            {
                return duration;
            }

            var seconds = 0f;
            var flown = 0f;
            while (flown < duration && seconds < duration * LongestGlide)
            {
                flown += GlideStep * Mathf.Clamp01(
                    config.LastShieldTimeScaleCurve.Evaluate(Mathf.Clamp01(seconds / duration)));
                seconds += GlideStep;
            }

            return seconds;
        }
    }
}
