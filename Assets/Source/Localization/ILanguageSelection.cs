namespace BalloonParty.Localization
{
    /// <summary>The player's side of the language: what they chose, and what Auto gives their device.</summary>
    internal interface ILanguageSelection
    {
        LanguageChoice Choice { get; }

        /// <summary>The language Auto writes in: the device's, or English if the game isn't written in it.</summary>
        Language Detected { get; }

        /// <summary>Writes in the choice at once; <see cref="Save" /> keeps it past a kill.</summary>
        void Choose(LanguageChoice choice);

        void Save();
    }
}
