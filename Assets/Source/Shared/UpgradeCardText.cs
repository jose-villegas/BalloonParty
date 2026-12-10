using BalloonParty.Localization;

namespace BalloonParty.Shared
{
    /// <summary>
    ///     A card's words as the UI writes them, in the player's language (<c>card.&lt;kind&gt;.title</c> and
    ///     <c>.description</c> in the string tables). The title leads with the card's hand-drawn icon: a sprite in the
    ///     <see cref="IconAssetName" /> TextMeshPro sprite asset, named by the card's <see cref="UpgradeKind" />, which
    ///     takes the text's colour, so it is tinted and faded with the words around it.
    /// </summary>
    internal static class UpgradeCardText
    {
        internal const string IconAssetName = "CardIcons";

        internal static string Title(IUpgradeCardSettings card, ILocalizer localizer)
        {
            return $"<sprite=\"{IconAssetName}\" name=\"{card.Kind}\" tint=1> " +
                   localizer.Get(LocalizationKeys.CardTitle(card.Kind));
        }

        internal static string Description(IUpgradeCardSettings card, ILocalizer localizer)
        {
            return localizer.Get(LocalizationKeys.CardDescription(card.Kind));
        }
    }
}
