namespace BalloonParty.Balloon.Type
{
    /// <summary>
    ///     Member names are a telemetry wire contract — `TelemetryEnvelopeSerializer` keys balloon-type
    ///     breakdowns by them, so renaming one silently relabels historical data in the warehouse and
    ///     nothing in the build will complain. Append freely; rename only with that in mind.
    /// </summary>
    public enum BalloonType
    {
        Simple,
        Tough,
        Unbreakable,
        BubbleCluster,

        // Retired spawn types. Keep their telemetry IDs and old stage recipes readable.
        SimpleSilver,
        SimpleGold,

        // A colourable BalloonModel that starts in rainbow mode — see RainbowBalloonVariant.
        Rainbow,

        Tougher,

        // Reward balloons (PLAN-RewardBalloons): placed by RewardBalloonService, never by a level's mix.
        Golden,
        Heart,

        // PLAN-DiscoBalloon: a plated reward balloon whose pop paints the board rainbow.
        Disco,

        // PLAN-NukeBalloon: a lead-plated reward balloon whose pop clears the board.
        Nuke,
        LuckyWrap
    }
}
