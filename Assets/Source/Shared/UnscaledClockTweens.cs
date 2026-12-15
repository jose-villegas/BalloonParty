using DG.Tweening;
using UnityEngine;
using VContainer.Unity;

namespace BalloonParty.Shared
{
    /// <summary>
    ///     Runs the tweens set on the <see cref="UnscaledClock" /> (<see cref="UnscaledClockTweenExtensions" />).
    ///     DOTween's own unscaled update can't be held for some tweens and not others, and the settings menu that
    ///     holds the clock has buttons that tween.
    /// </summary>
    internal sealed class UnscaledClockTweens : ITickable
    {
        public void Tick()
        {
            DOTween.ManualUpdate(Time.deltaTime, UnscaledClock.DeltaTime);
        }
    }

    internal static class UnscaledClockTweenExtensions
    {
        internal static T OnUnscaledClock<T>(this T tween)
            where T : Tween
        {
            return tween.SetUpdate(UpdateType.Manual, true);
        }
    }
}
