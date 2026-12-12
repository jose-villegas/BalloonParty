using BalloonParty.Localization;
#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using BalloonParty.Shared.Diagnostics;
using UnityEngine;
#endif

namespace BalloonParty.Game.Leaderboard
{
    /// <summary>
    ///     The player's country, as the phone says: its SIM's, else its mobile network's, else the region of its
    ///     locale, as an upper-case ISO 3166 code (<c>BR</c>). Empty when none of them says (a tablet on Wi-Fi whose
    ///     locale has no region). Off Android only the locale's region is read.
    /// </summary>
    internal static class DeviceCountry
    {
        internal static string Code()
        {
            string sim = null;
            string network = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var telephony = activity.Call<AndroidJavaObject>("getSystemService", "phone");
                if (telephony != null)
                {
                    sim = telephony.Call<string>("getSimCountryIso");
                    network = telephony.Call<string>("getNetworkCountryIso");
                }
            }
            catch (Exception exception)
            {
                Log.Warn("Leaderboard", $"Couldn't read the phone's country ({exception.Message}); using the locale's");
            }
#endif
            return CountryOf(sim, network, DeviceLocale.Tag());
        }

        /// <summary>The first of the SIM's country, the network's and the locale tag's region that is a country code.</summary>
        internal static string CountryOf(string sim, string network, string localeTag)
        {
            return Letters(sim) ?? Letters(network) ?? RegionOf(localeTag) ?? string.Empty;
        }

        // A language tag's region: a two-letter part after the language (pt-BR, zh-Hant-TW, en_GB).
        private static string RegionOf(string tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return null;
            }

            var parts = tag.Split('-', '_');
            for (var i = 1; i < parts.Length; i++)
            {
                var region = Letters(parts[i]);
                if (region != null)
                {
                    return region;
                }
            }

            return null;
        }

        private static string Letters(string code)
        {
            if (code == null || code.Length != 2 || !IsLetter(code[0]) || !IsLetter(code[1]))
            {
                return null;
            }

            return code.ToUpperInvariant();
        }

        private static bool IsLetter(char character)
        {
            return character is >= 'a' and <= 'z' or >= 'A' and <= 'Z';
        }
    }
}
