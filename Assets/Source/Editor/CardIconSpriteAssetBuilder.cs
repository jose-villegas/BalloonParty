using BalloonParty.Shared;
using UnityEditor;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Makes the <c>CardIcons</c> TextMeshPro sprite asset the card titles draw their icons from
    ///     (<see cref="UpgradeCardText" />): one sprite per square cell of the atlas that
    ///     <c>Tools/art/make_card_icons.py</c> draws, named by its <see cref="UpgradeKind" />
    ///     (<see cref="SpriteAssetAtlas" />).
    /// </summary>
    internal static class CardIconSpriteAssetBuilder
    {
        private const string MenuPath = "Tools/BalloonParty/Upgrades/Build Card Icons";
        private const string AtlasPath = "Assets/Sprites/UI/CardIcons/card_icons.png";
        private const string AssetFolder = "Assets/Sprites/UI/CardIcons/Resources/Sprite Assets";

        // The cell's lower edge sits a little under the baseline, as a letter's descender does, so the drawing
        // centres on the words beside it.
        private const float AboveBaseline = 0.88f;

        // The atlas's cells, left to right, as make_card_icons.py lays them out.
        internal static readonly string[] IconNames =
        {
            "BallCap", "FasterReload", "Shield", "ItemOdds", "RaiseLimits", "SnipeChance", "RewardOdds"
        };

        // Drawn near its own size, so no mips to blur the strokes.
        [MenuItem(MenuPath)]
        internal static void Build()
        {
            SpriteAssetAtlas.Build(
                AtlasPath, $"{AssetFolder}/{UpgradeCardText.IconAssetName}.asset", IconNames, AboveBaseline, false);
        }
    }
}
