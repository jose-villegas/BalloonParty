using System.Collections.Generic;

namespace BalloonParty.Localization
{
    /// <summary>The player's side of the language: what they chose, and what Auto gives their device.</summary>
    internal interface ILanguageSelection
    {
        /// <summary>The chosen language, or null for Auto (follow the device).</summary>
        Language Choice { get; }

        /// <summary>The language Auto writes in: the device's, or the source's if the game isn't written in it.</summary>
        Language Detected { get; }

        /// <summary>Every language there is to choose, the source first.</summary>
        IReadOnlyList<Language> Languages { get; }

        /// <summary>Writes in the choice (null for Auto) at once; <see cref="Save" /> keeps it past a kill.</summary>
        void Choose(Language language);

        void Save();
    }
}
