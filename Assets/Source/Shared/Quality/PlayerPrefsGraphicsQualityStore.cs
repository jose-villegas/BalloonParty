using System;
using UnityEngine;

namespace BalloonParty.Shared.Quality
{
    internal sealed class PlayerPrefsGraphicsQualityStore : IGraphicsQualityStore
    {
        private const string DefaultKey = "GraphicsQuality";
        private const string CeilingSuffix = ".AutoCeiling";

        private const char BuildSeparator = ' ';

        private readonly string _key;
        private readonly string _build;

        public PlayerPrefsGraphicsQualityStore() : this(DefaultKey, Application.buildGUID)
        {
        }

        internal PlayerPrefsGraphicsQualityStore(string key, string build)
        {
            _key = key;
            _build = build;
        }

        // Kept by name, so reordering the enum can't turn a saved Low into High.
        public GraphicsQualityChoice Read()
        {
            return Parse(PlayerPrefs.GetString(_key, string.Empty), out GraphicsQualityChoice choice) ? choice : GraphicsQualityChoice.Auto;
        }

        public void Write(GraphicsQualityChoice choice)
        {
            PlayerPrefs.SetString(_key, choice.ToString());
        }

        public GraphicsQuality? ReadAutoCeiling()
        {
            var saved = PlayerPrefs.GetString(_key + CeilingSuffix, string.Empty).Split(BuildSeparator);
            return saved.Length == 2 && saved[1] == _build && Parse(saved[0], out GraphicsQuality ceiling)
                ? ceiling
                : null;
        }

        // With the build that was too slow: the next may be faster, so it finds out for itself.
        public void WriteAutoCeiling(GraphicsQuality ceiling)
        {
            PlayerPrefs.SetString(_key + CeilingSuffix, $"{ceiling}{BuildSeparator}{_build}");
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }

        private static bool Parse<T>(string saved, out T value) where T : struct, Enum
        {
            return Enum.TryParse(saved, out value) && Enum.IsDefined(typeof(T), value);
        }
    }
}
