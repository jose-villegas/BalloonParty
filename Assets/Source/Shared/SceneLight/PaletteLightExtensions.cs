using BalloonParty.Configuration.Palette;
using BalloonParty.Shared.Extensions;

namespace BalloonParty.Shared.SceneLight
{
    internal static class PaletteLightExtensions
    {
        /// <summary>The tint of a light in a palette colour, tagged with the entry's index, which is what a material's
        /// excluded light palettes name; an entry past the tags has its colour and no tag. A colour the palette doesn't
        /// have (none, rainbow) is the main light's.</summary>
        internal static LightTint LightTintOf(this IGamePalette palette, string colorId)
        {
            return palette.LightTintAt(palette.PaletteIndexOf(colorId));
        }

        internal static LightTint LightTintAt(this IGamePalette palette, int index)
        {
            return index >= 0 && index < palette.Colors.Count
                ? new LightTint(palette.Colors[index].Color, index)
                : default;
        }
    }
}
