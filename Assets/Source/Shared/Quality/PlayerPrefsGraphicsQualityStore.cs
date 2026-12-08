using System;
using UnityEngine;

namespace BalloonParty.Shared.Quality
{
    internal sealed class PlayerPrefsGraphicsQualityStore : IGraphicsQualityStore
    {
        private const string DefaultKey = "GraphicsQuality";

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
            var saved = PlayerPrefs.GetString(_key, string.Empty);
            return Enum.TryParse(saved, out GraphicsQualityChoice choice) && Enum.IsDefined(typeof(GraphicsQualityChoice), choice)
                ? choice
                : GraphicsQualityChoice.Auto;
        }

        public void Write(GraphicsQualityChoice choice)
        {
            PlayerPrefs.SetString(_key, choice.ToString());
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }
    }
}
