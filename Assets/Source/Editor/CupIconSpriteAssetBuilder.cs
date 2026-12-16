using UnityEditor;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Makes the <c>CupIcons</c> TextMeshPro sprite asset the launch screen's top-scores ribbons start their lines
    ///     with: the gold, silver and bronze cups of the atlas that <c>Tools/art/make_cup_icons.py</c> draws
    ///     (<see cref="SpriteAssetAtlas" />).
    /// </summary>
    internal static class CupIconSpriteAssetBuilder
    {
        private const string MenuPath = "Tools/BalloonParty/Launch/Build Cup Icons";
        private const string AtlasPath = "Assets/Sprites/UI/CupIcons/cup_icons.png";
        private const string AssetFolder = "Assets/Sprites/UI/CupIcons/Resources/Sprite Assets";
        private const string AssetName = "CupIcons";
        private const float AboveBaseline = 0.84f;

        // The atlas's cells, left to right, as make_cup_icons.py lays them out, first place first.
        internal static readonly string[] IconNames = { "Gold", "Silver", "Bronze" };

        [MenuItem(MenuPath)]
        internal static void Build()
        {
            SpriteAssetAtlas.Build(AtlasPath, $"{AssetFolder}/{AssetName}.asset", IconNames, AboveBaseline, true);
        }

        /// <summary>The tag that writes the cup of <paramref name="place" />, 0 the first.</summary>
        internal static string TagOf(int place)
        {
            return $"<sprite=\"{AssetName}\" name=\"{IconNames[place]}\">";
        }
    }
}
