using UnityEngine;

namespace BalloonParty.Shared.SceneLight
{
    /// <summary>The main light: the one that falls everywhere, under the lights that are turned on. The shaders read it
    /// from three globals, and light nothing differently until it is first set.</summary>
    public static class AmbientLight
    {
        private static readonly int DirectionId = Shader.PropertyToID("_SceneLightDir");
        private static readonly int ColorId = Shader.PropertyToID("_SceneLightColor");
        private static readonly int IntensityId = Shader.PropertyToID("_SceneLightIntensity");

        /// <summary>How bright it is: 1, which it is until it is first set, leaves the picture as it was drawn.</summary>
        public static float Intensity =>
            Shader.GetGlobalColor(ColorId).a > 0.5f ? Shader.GetGlobalFloat(IntensityId) : 1f;

        /// <param name="direction">Toward the light: shadows fall the other way.</param>
        /// <param name="color">Its colour; the alpha is ignored.</param>
        /// <param name="intensity">How bright it is: 1 leaves the picture as it was drawn.</param>
        public static void Set(Vector2 direction, Color color, float intensity)
        {
            // The shaders take an alpha of 1 to mean that the light has been set.
            color.a = 1f;
            Shader.SetGlobalVector(DirectionId, direction);
            Shader.SetGlobalColor(ColorId, color);
            Shader.SetGlobalFloat(IntensityId, intensity);
        }
    }
}
