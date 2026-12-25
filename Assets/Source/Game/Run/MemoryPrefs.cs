#if UNITY_EDITOR
using System.Collections.Generic;

namespace BalloonParty.Game.Run
{
    /// <summary><see cref="IDevicePrefs" /> that forgets everything with the game, for tests. No player contains it.</summary>
    internal sealed class MemoryPrefs : IDevicePrefs
    {
        private readonly Dictionary<string, object> _values = new();

        public int GetInt(string key)
        {
            return _values.TryGetValue(key, out var value) && value is int number ? number : 0;
        }

        public void SetInt(string key, int value)
        {
            _values[key] = value;
        }

        public string GetString(string key)
        {
            return _values.TryGetValue(key, out var value) && value is string text ? text : string.Empty;
        }

        public void SetString(string key, string value)
        {
            _values[key] = value;
        }

        public bool HasKey(string key)
        {
            return _values.ContainsKey(key);
        }

        public void DeleteKey(string key)
        {
            _values.Remove(key);
        }

        public void Save()
        {
        }

        internal void Clear()
        {
            _values.Clear();
        }
    }
}
#endif
