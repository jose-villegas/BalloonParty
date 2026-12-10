namespace BalloonParty.Localization
{
    /// <summary>Where the player's language choice is kept between launches, as a language code.</summary>
    internal interface ILanguageStore
    {
        /// <summary>The kept language's code, or empty for Auto.</summary>
        string Read();

        void Write(string code);

        void Flush();
    }
}
