using UnityEngine;

namespace BalloonParty.Shared.SceneLight
{
    /// <summary>The rectangle of the world the light field covers, centred on the world's origin, and its size in
    /// texels.</summary>
    internal sealed class LightFieldArea
    {
        private const int MinTexels = 4;

        internal Vector2 Size { get; }
        internal int Width { get; }
        internal int Height { get; }
        internal Vector2 Min => Size * -0.5f;

        internal LightFieldArea(Vector2 size, float texelsPerUnit)
        {
            Size = size;
            Width = Mathf.Max(MinTexels, Mathf.RoundToInt(size.x * texelsPerUnit));
            Height = Mathf.Max(MinTexels, Mathf.RoundToInt(size.y * texelsPerUnit));
        }

        internal Vector2 WorldToUV(Vector3 world)
        {
            return new Vector2(world.x / Size.x + 0.5f, world.y / Size.y + 0.5f);
        }

        /// <summary>A world length as a share of the width. The shaders scale the vertical distance by the area's height
        /// over its width, so a radius is as long up as it is across.</summary>
        internal float LengthToUV(float length)
        {
            return length / Size.x;
        }
    }
}
