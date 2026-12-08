using UnityEngine;

namespace BalloonParty.Shared.Quality
{
    /// <summary>The size of a buffer drawn over the whole screen at a downscale, as the graphics quality shares it.</summary>
    internal static class ScreenBuffer
    {
        // Floored as the screen's size over the downscale always was, so a share of 1 keeps every buffer's size.
        public static Vector2Int Size(int downscale, IGraphicsQuality quality)
        {
            var share = quality?.Tier.ScreenBufferScale ?? 1f;
            var divisor = Mathf.Max(1, downscale);
            return new Vector2Int(
                Mathf.Max(1, (int)(Screen.width * share) / divisor),
                Mathf.Max(1, (int)(Screen.height * share) / divisor));
        }
    }
}
