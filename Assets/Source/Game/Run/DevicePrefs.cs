using Shared.Persistence;
using UnityEngine;

namespace BalloonParty.Game.Run
{
    /// <summary><see cref="IDevicePrefs" /> over <c>PlayerPrefs</c>. Refused while tests run, as the saves are.</summary>
    internal sealed class DevicePrefs : IDevicePrefs
    {
        private const string Store = "PlayerPrefs";

        public int GetInt(string key)
        {
            RealStore.Check(Store);
            return PlayerPrefs.GetInt(key, 0);
        }

        public void SetInt(string key, int value)
        {
            RealStore.Check(Store);
            PlayerPrefs.SetInt(key, value);
        }

        public string GetString(string key)
        {
            RealStore.Check(Store);
            return PlayerPrefs.GetString(key, string.Empty);
        }

        public void SetString(string key, string value)
        {
            RealStore.Check(Store);
            PlayerPrefs.SetString(key, value);
        }

        public bool HasKey(string key)
        {
            RealStore.Check(Store);
            return PlayerPrefs.HasKey(key);
        }

        public void DeleteKey(string key)
        {
            RealStore.Check(Store);
            PlayerPrefs.DeleteKey(key);
        }

        public void Save()
        {
            RealStore.Check(Store);
            PlayerPrefs.Save();
        }
    }
}
