using System;
using System.Globalization;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using BalloonParty.Shared.Diagnostics;
#endif

namespace BalloonParty.Localization
{
    /// <summary>
    ///     The device's locale as a language tag (<c>pt-BR</c>, <c>zh-Hant-TW</c>), which <see cref="LanguageSet.Match" />
    ///     turns into a language. Android reports it through Java. Elsewhere the culture's name gives the region, unless
    ///     its language disagrees with the device's (a runtime that reports a stock culture), when the device's
    ///     language alone is used.
    /// </summary>
    internal static class DeviceLocale
    {
        internal static string Tag()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var localeClass = new AndroidJavaClass("java.util.Locale");
                using var locale = localeClass.CallStatic<AndroidJavaObject>("getDefault");
                var tag = locale.Call<string>("toLanguageTag");
                if (!string.IsNullOrEmpty(tag))
                {
                    return tag;
                }
            }
            catch (Exception exception)
            {
                Log.Warn("Localization", $"Couldn't read the Android locale ({exception.Message}); using the system language");
            }
#endif
            return Choose(CultureInfo.CurrentUICulture.Name, Application.systemLanguage);
        }

        /// <summary>The culture's tag if its language is the device's, else the device's language alone.</summary>
        internal static string Choose(string cultureName, SystemLanguage system)
        {
            var systemTag = TagFor(system);
            if (string.IsNullOrEmpty(cultureName))
            {
                return systemTag;
            }

            if (string.IsNullOrEmpty(systemTag))
            {
                return cultureName;
            }

            var cultureLanguage = cultureName.Split('-', '_')[0];
            var systemLanguage = systemTag.Split('-')[0];
            return string.Equals(cultureLanguage, systemLanguage, StringComparison.OrdinalIgnoreCase)
                ? cultureName
                : systemTag;
        }

        /// <summary>A Unity system language as a language tag; empty for one Unity doesn't know.</summary>
        internal static string TagFor(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.Afrikaans: return "af";
                case SystemLanguage.Arabic: return "ar";
                case SystemLanguage.Basque: return "eu";
                case SystemLanguage.Belarusian: return "be";
                case SystemLanguage.Bulgarian: return "bg";
                case SystemLanguage.Catalan: return "ca";
                case SystemLanguage.Chinese: return "zh";
                case SystemLanguage.ChineseSimplified: return "zh-Hans";
                case SystemLanguage.ChineseTraditional: return "zh-Hant";
                case SystemLanguage.Czech: return "cs";
                case SystemLanguage.Danish: return "da";
                case SystemLanguage.Dutch: return "nl";
                case SystemLanguage.English: return "en";
                case SystemLanguage.Estonian: return "et";
                case SystemLanguage.Faroese: return "fo";
                case SystemLanguage.Finnish: return "fi";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.German: return "de";
                case SystemLanguage.Greek: return "el";
                case SystemLanguage.Hebrew: return "he";
                case SystemLanguage.Hindi: return "hi";
                case SystemLanguage.Hungarian: return "hu";
                case SystemLanguage.Icelandic: return "is";
                case SystemLanguage.Indonesian: return "id";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Korean: return "ko";
                case SystemLanguage.Latvian: return "lv";
                case SystemLanguage.Lithuanian: return "lt";
                case SystemLanguage.Norwegian: return "no";
                case SystemLanguage.Polish: return "pl";
                case SystemLanguage.Portuguese: return "pt";
                case SystemLanguage.Romanian: return "ro";
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.SerboCroatian: return "sh";
                case SystemLanguage.Slovak: return "sk";
                case SystemLanguage.Slovenian: return "sl";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Swedish: return "sv";
                case SystemLanguage.Thai: return "th";
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Ukrainian: return "uk";
                case SystemLanguage.Vietnamese: return "vi";
                default: return string.Empty;
            }
        }
    }
}
