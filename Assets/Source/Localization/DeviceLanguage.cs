using UnityEngine;

namespace BalloonParty.Localization
{
    /// <summary>Which of the game's languages a device's language gives, and what a choice comes to on it.</summary>
    internal static class DeviceLanguage
    {
        /// <summary>The language the device is set to, read from the system.</summary>
        internal static Language Current()
        {
            return From(Application.systemLanguage);
        }

        /// <summary>Spanish is Spanish, any Chinese is Simplified Chinese, every other language is English.</summary>
        internal static Language From(SystemLanguage system)
        {
            switch (system)
            {
                case SystemLanguage.Spanish:
                    return Language.Spanish;
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional:
                    return Language.ChineseSimplified;
                default:
                    return Language.English;
            }
        }

        /// <summary>The language <paramref name="choice" /> writes in on a device set to <paramref name="device" />.</summary>
        internal static Language Resolve(LanguageChoice choice, Language device)
        {
            switch (choice)
            {
                case LanguageChoice.English:
                    return Language.English;
                case LanguageChoice.Spanish:
                    return Language.Spanish;
                case LanguageChoice.ChineseSimplified:
                    return Language.ChineseSimplified;
                default:
                    return device;
            }
        }
    }
}
