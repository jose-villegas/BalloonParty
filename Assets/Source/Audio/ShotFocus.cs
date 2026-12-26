using System;
using BalloonParty.Projectile.Model;

namespace BalloonParty.Audio
{
    // Loading the next ball is automatic. Only a launch gives a ball the foreground,
    // and an older one never gets it back when a newer one lands.
    internal sealed class ShotFocus
    {
        private const float OpeningSeconds = 1.25f;

        private readonly Func<float> _clock;
        private IProjectileModel _latest;
        private float _until;
        private int _milestone;

        public ShotFocus(Func<float> clock)
        {
            _clock = clock;
        }

        public void Fire(IProjectileModel projectile)
        {
            _latest = projectile;
            _until = _clock() + OpeningSeconds;
            _milestone = 0;
        }

        public void Retire(IProjectileModel projectile)
        {
            if (projectile == _latest)
            {
                _latest = null;
            }
        }

        public bool IsOpening(IProjectileModel projectile)
        {
            return projectile != null && projectile == _latest && _clock() < _until;
        }

        public bool TryMarkStreak(IProjectileModel projectile, int streak)
        {
            if (projectile == null || projectile != _latest || streak <= _milestone
                || streak is not (4 or 8 or 16) || (streak == 4 && !IsOpening(projectile)))
            {
                return false;
            }

            _milestone = streak;
            return true;
        }
    }
}
