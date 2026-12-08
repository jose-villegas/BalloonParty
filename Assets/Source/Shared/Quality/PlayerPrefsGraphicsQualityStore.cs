using System;
using UnityEngine;

namespace BalloonParty.Shared.Quality
{
    internal sealed class PlayerPrefsGraphicsQualityStore : IGraphicsQualityStore
    {
        private const string DefaultKey = "GraphicsQuality";
        private const string CeilingSuffix = ".AutoCeiling";

        private readonly string _key;

        public PlayerPrefsGraphicsQualityStore() : this(DefaultKey)
        {
        }

        internal PlayerPrefsGraphicsQualityStore(string key)
        {
            _key = key;
        }

        // Kept by name, so reordering the enum can't turn a saved Low into High.
        public GraphicsQualityChoice Read()
        {
            return Parse(_key, out GraphicsQualityChoice choice) ? choice : GraphicsQualityChoice.Auto;
        }

        public void Write(GraphicsQualityChoice choice)
        {
            PlayerPrefs.SetString(_key, choice.ToString());
        }

        public GraphicsQuality? ReadAutoCeiling()
        {
            return Parse(_key + CeilingSuffix, out GraphicsQuality ceiling) ? ceiling : null;
        }

        public void WriteAutoCeiling(GraphicsQuality ceiling)
        {
            PlayerPrefs.SetString(_key + CeilingSuffix, ceiling.ToString());
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }

        private static bool Parse<T>(string key, out T value) where T : struct, Enum
        {
            var saved = PlayerPrefs.GetString(key, string.Empty);
            return Enum.TryParse(saved, out value) && Enum.IsDefined(typeof(T), value);
        }
    }
}
