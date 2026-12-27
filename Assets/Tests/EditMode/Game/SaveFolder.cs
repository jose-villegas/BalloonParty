using System;
using System.IO;
using System.Linq;
using Shared.Persistence;

namespace BalloonParty.Tests.Game
{
    /// <summary>A phone's save files, in a temporary folder of a test's own.</summary>
    internal sealed class SaveFolder : IDisposable
    {
        private readonly string _path =
            Path.Combine(Path.GetTempPath(), "BalloonPartyTests-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(_path))
            {
                Directory.Delete(_path, true);
            }
        }

        /// <summary>As a launch of the game does: it knows nothing but the files.</summary>
        internal Saves Open()
        {
            return new Saves(new FileBackend(_path));
        }

        internal void Damage(params string[] names)
        {
            foreach (var path in names.Select(name => Path.Combine(_path, name)).Where(File.Exists))
            {
                var bytes = File.ReadAllBytes(path);
                bytes[bytes.Length - 1] ^= 0xff;
                File.WriteAllBytes(path, bytes);
            }
        }

        internal string[] ReadFiles()
        {
            return Directory.GetFiles(_path, "save.*").OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => Path.GetFileName(path) + Convert.ToBase64String(File.ReadAllBytes(path))).ToArray();
        }
    }
}
