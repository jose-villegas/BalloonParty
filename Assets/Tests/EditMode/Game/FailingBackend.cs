using System.Threading.Tasks;
using Shared.Persistence;

namespace BalloonParty.Tests.Game
{
    /// <summary>A store on the device that can fail.</summary>
    internal sealed class FailingBackend : ISaveBackend
    {
        private readonly MemoryBackend _stored = new();

        internal bool IsFull { get; set; }
        internal int FailReads { get; set; }
        internal bool IsLocked { get; set; }

        public BackendTraits Traits => BackendTraits.Inline;

        public Task<BackendAnswer> ReadAsync(string name, bool older)
        {
            if (IsLocked || FailReads > 0)
            {
                FailReads = System.Math.Max(0, FailReads - 1);
                return Task.FromResult(new BackendAnswer(SaveStatus.Failed, detail: "locked"));
            }

            return _stored.ReadAsync(name, older);
        }

        public Task<BackendAnswer> WriteAsync(string name, byte[] bytes, string expected)
        {
            return IsFull || IsLocked
                ? Task.FromResult(new BackendAnswer(SaveStatus.Failed, detail: "disk full"))
                : _stored.WriteAsync(name, bytes, expected);
        }

        public Task<BackendAnswer> DeleteAsync(string name, string expected)
        {
            return _stored.DeleteAsync(name, expected);
        }

        public Task<SaveList> ListAsync(string prefix)
        {
            return _stored.ListAsync(prefix);
        }
    }
}
