namespace BalloonParty.UI.ClothRibbon
{
    /// <summary>
    ///     What a <see cref="ClothRibbonGraphic" /> draws: the ribbon with its drop shadow under it, the ribbon alone,
    ///     or the shadow alone, for a shadow that has to be drawn earlier than the ribbon (under the ribbon's balloon).
    /// </summary>
    internal enum ClothRibbonPart
    {
        RibbonAndShadow,
        Ribbon,
        Shadow,
    }
}
