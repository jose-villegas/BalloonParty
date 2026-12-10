using UnityEngine;

namespace BalloonParty.Localization
{
    /// <summary><see cref="ILanguageStore" /> as one string in <c>PlayerPrefs</c>: the chosen language's code.</summary>
    internal sealed class PlayerPrefsLanguageStore : ILanguageStore
    {
        private const string Key = "Language";

        public string Read()
        {
            return PlayerPrefs.GetString(Key, string.Empty);
        }

        public void Write(string code)
        {
            PlayerPrefs.SetString(Key, code ?? string.Empty);
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }
    }
}
