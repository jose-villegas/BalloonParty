namespace BalloonParty.Balloon.Reward
{
    /// <summary>Whether a golden balloon, disco ball or Lucky Wrap stands on the board.</summary>
    internal interface IPlatedRewardsOnBoard
    {
        bool AnyOnBoard { get; }
    }
}
