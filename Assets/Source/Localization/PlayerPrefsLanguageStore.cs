using System;
using UnityEngine;

namespace BalloonParty.Localization
{
    /// <summary><see cref="ILanguageStore" /> as one string in <c>PlayerPrefs</c>.</summary>
    internal sealed class PlayerPrefsLanguageStore : ILanguageStore
    {
        private const string Key = "Language";

        // Kept by name, so reordering the enum can't turn a saved Spanish into Chinese.
        public LanguageChoice Read()
        {
            var saved = PlayerPrefs.GetString(Key, string.Empty);
            return Enum.TryParse(saved, out LanguageChoice choice) && Enum.IsDefined(typeof(LanguageChoice), choice)
                ? choice
                : LanguageChoice.Auto;
        }

        public void Write(LanguageChoice choice)
        {
            PlayerPrefs.SetString(Key, choice.ToString());
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }
    }
}
