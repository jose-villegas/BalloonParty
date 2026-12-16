using UnityEngine;

namespace BalloonParty.Configuration
{
    internal static class GameDisplayExtensions
    {
        // Wider than any screen: an ultrawide monitor is 2.4 times as wide as tall.
        private const float WidestAspect = 2.5f;

        /// <summary>
        ///     The camera's view at rest on the screen as it is now, in world units. A foldable opening, a split
        ///     screen or a turned tablet changes it while the game runs, so whatever is sized from it keeps the size
        ///     it used and compares.
        /// </summary>
        internal static Vector2 ViewSize(this IGameDisplayConfiguration display)
        {
            var height = display.GetOrthogonalSize() * 2f;
            return new Vector2(height * Mathf.Max(1, Screen.width) / Mathf.Max(1, Screen.height), height);
        }

        /// <summary>
        ///     The size of a stationary backdrop quad that covers the view on any screen, upright or sideways, with
        ///     <paramref name="overscan" /> to spare for a camera shake or pan. One size for all, so nothing follows
        ///     the screen; what falls off it costs nothing to draw.
        /// </summary>
        internal static Vector3 BackdropScale(this IGameDisplayConfiguration display, float overscan)
        {
            var side = Mathf.Max(display.ReferenceWorldWidth, display.ReferenceWorldHeight) * WidestAspect
                * Mathf.Max(1f, overscan);
            return new Vector3(side, side, 1f);
        }
    }
}
