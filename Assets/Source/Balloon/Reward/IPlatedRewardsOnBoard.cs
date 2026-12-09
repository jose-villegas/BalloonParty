namespace BalloonParty.Balloon.Reward
{
    /// <summary>Whether a plated reward balloon (the golden balloon, the disco ball), which only piercing pops, stands on the board.</summary>
    internal interface IPlatedRewardsOnBoard
    {
        bool AnyOnBoard { get; }
    }
}
