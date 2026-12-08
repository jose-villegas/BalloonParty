namespace BalloonParty.Game
{
    internal interface ILaunchReturn
    {
        /// <summary>
        ///     Brings the launch screen back over the game, which stays loaded behind it. False when the launch screen
        ///     can't load: the game is left showing.
        /// </summary>
        bool Return();
    }
}
