namespace BalloonParty.Localization
{
    /// <summary>Where the player's language choice is kept between launches.</summary>
    internal interface ILanguageStore
    {
        /// <summary>The kept choice, or Auto if none is kept.</summary>
        LanguageChoice Read();

        void Write(LanguageChoice choice);

        void Flush();
    }
}
