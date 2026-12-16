using BalloonParty.Configuration;
using UnityEngine;

namespace BalloonParty.Shared.Disturbance
{
    /// <summary>Converts world positions/radii to the normalised UV space the stamp shaders expect.</summary>
    internal class DisturbanceFieldCoordinates
    {
        public Rect Bounds { get; }
        public int Width { get; }
        public int Height { get; }

        /// <param name="margin">How far past the view the field reaches on every side, in world units.</param>
        public DisturbanceFieldCoordinates(
            IGameDisplayConfiguration displayConfig, float texelsPerUnit, float margin = 0f)
        {
            var orthoSize = displayConfig.GetOrthogonalSize();
            var aspect = (float)Screen.width / Screen.height;
            var worldHeight = orthoSize * 2f + margin * 2f;
            var worldWidth = orthoSize * 2f * aspect + margin * 2f;

            Bounds = new Rect(-worldWidth * 0.5f, -worldHeight * 0.5f, worldWidth, worldHeight);
            Width = Mathf.Max(4, Mathf.RoundToInt(worldWidth * texelsPerUnit));
            Height = Mathf.Max(4, Mathf.RoundToInt(worldHeight * texelsPerUnit));
        }

        public Vector2 WorldToUV(Vector3 worldPos)
        {
            return new Vector2(
                (worldPos.x - Bounds.xMin) / Bounds.width,
                (worldPos.y - Bounds.yMin) / Bounds.height);
        }

        // Normalised against width only; the stamp shaders scale the vertical delta by the field's
        // height/width ratio, so the radius reads as world units on both axes (a true circle).
        public float WorldRadiusToUV(float worldRadius)
        {
            return Bounds.width > 0.001f ? worldRadius / Bounds.width : 0.1f;
        }
    }
}
