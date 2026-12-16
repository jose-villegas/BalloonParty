using UnityEngine;
using UnityEngine.Rendering;

namespace BalloonParty.Tests.SceneLight
{
    /// <summary>Paints and reads the small textures the lighting works in.</summary>
    internal static class LightPictures
    {
        internal static bool CanDraw => SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

        /// <summary>The texel at a point of the picture, (0, 0) its bottom left and (1, 1) its top right.</summary>
        internal static Color Read(RenderTexture source, float u, float v)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = source;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBAHalf, false, true);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            copy.Apply();
            RenderTexture.active = previous;
            var texel = copy.GetPixel(
                Mathf.Min((int)(u * source.width), source.width - 1),
                Mathf.Min((int)(v * source.height), source.height - 1));
            Object.DestroyImmediate(copy);
            return texel;
        }

        internal static void Fill(RenderTexture target, Color color)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            GL.Clear(false, true, color);
            RenderTexture.active = previous;
        }

        /// <summary>A scene copy as the gather reads it: a background nothing covers, alpha 0, and one block, alpha 1.</summary>
        internal static RenderTexture SceneCopy(int width, int height, Color background, Color block, Rect blockUV)
        {
            var pixels = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var at = new Vector2((x + 0.5f) / width, (y + 0.5f) / height);
                    var color = blockUV.Contains(at) ? block : background;
                    color.a = blockUV.Contains(at) ? 1f : 0f;
                    pixels.SetPixel(x, y, color);
                }
            }

            pixels.Apply();
            var copy = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = true,
                autoGenerateMips = true
            };
            Graphics.Blit(pixels, copy);
            Object.DestroyImmediate(pixels);
            return copy;
        }
    }
}
