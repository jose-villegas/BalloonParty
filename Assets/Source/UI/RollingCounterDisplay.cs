using BalloonParty.Shared.Animation;
using BalloonParty.UI.Binding;
using UnityEngine;

namespace BalloonParty.UI
{
    /// <summary>
    ///     Renders a counter value via <see cref="RollingTextAnimator"/> (per-digit odometer roll).
    /// </summary>
    [RequireComponent(typeof(RollingTextAnimator))]
    internal sealed class RollingCounterDisplay : MonoBehaviour, ICounterDisplay
    {
        private RollingTextAnimator _animator;

        private RollingTextAnimator Animator => _animator ??= GetComponent<RollingTextAnimator>();

        public void Display(int value)
        {
            Animator.SetThousands(value);
        }

        public void ShowPlaceholder()
        {
            Animator.ShowPlaceholder("--");
        }
    }
}
