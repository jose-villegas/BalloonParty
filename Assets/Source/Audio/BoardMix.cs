using System;

namespace BalloonParty.Audio
{
    // Measure accepted onsets in real time. A busy first level and a quiet late board
    // should respond exactly like their counterparts at the other end of the run.
    internal sealed class BoardMix
    {
        private const float ReleaseSeconds = 0.16f;

        private readonly float[] _next = new float[(int)Family.Count];
        private float _last;
        private float _load;
        private bool _popNoteAvailable;
        private float _nextBackground;
        private float _nextBackgroundItem;
        private float _nextScore;
        private float _leadUntil;
        private float _accentUntil;
        private float _duckUntil;

        public static bool IsPop(GameSoundId id)
        {
            return FamilyOf(id) == Family.Pop;
        }

        public static bool IsMajor(GameSoundId id)
        {
            return id is GameSoundId.BalloonPopNuke or GameSoundId.LevelCompletePop
                or GameSoundId.BoardClear or GameSoundId.LevelUp or GameSoundId.GameOver;
        }

        public static bool IsBackingNote(GameSoundId id)
        {
            return FamilyOf(id) == Family.Pop || id is GameSoundId.StreakStep or GameSoundId.ScoreChime
                or GameSoundId.DiscoWaveGlissando or GameSoundId.DiscoWaveTick or GameSoundId.UiProgressComplete;
        }

        // Background impacts have their own spacing so an old ball can't spend the
        // new shot's cooldown, detune it, or turn down its first hit.
        public float BackgroundGain(GameSoundId id, float now, float cooldown, out bool materialOnly)
        {
            materialOnly = IsPop(id);
            var item = FamilyOf(id) == Family.Item;
            ref var next = ref (item ? ref _nextBackgroundItem : ref _nextBackground);
            if (now < next)
            {
                return 0f;
            }

            next = now + Math.Max(cooldown, item ? 0.24f : 0.16f);
            return (item ? 0.55f : 0.4f) * Math.Min(now < _accentUntil ? 0.5f : 1f, DuckGain(now));
        }

        public float Gain(GameSoundId id, float now, out bool materialOnly)
        {
            materialOnly = false;
            if (id == GameSoundId.ShotFired)
            {
                _popNoteAvailable = true;
                return 1f;
            }

            if (IsMajor(id))
            {
                _leadUntil = Math.Max(_leadUntil, now + 0.4f);
                _duckUntil = _leadUntil + ReleaseSeconds;
                return 1f;
            }

            // Let the sweep carry the tune across the board. The little paint ticks
            // still follow its pitch, but other pops only supply their skin.
            if (id == GameSoundId.DiscoWaveGlissando)
            {
                _leadUntil = Math.Max(_leadUntil, now + 0.16f);
                return DuckGain(now);
            }

            if (id == GameSoundId.StreakStep)
            {
                if (now < _leadUntil)
                {
                    return 0f;
                }

                _leadUntil = now + 0.18f;
                return 1f;
            }

            if (id == GameSoundId.ScoreChime && (now < _nextScore || now < _leadUntil))
            {
                return 0f;
            }

            var family = FamilyOf(id);
            if (family == Family.Other)
            {
                return 1f;
            }

            if (family == Family.Accent)
            {
                return AccentGain(id, now);
            }

            return ImpactGain(family, now, out materialOnly);
        }

        public void Reset()
        {
            Array.Clear(_next, 0, _next.Length);
            _last = 0f;
            _load = 0f;
            _popNoteAvailable = false;
            _nextBackground = 0f;
            _nextBackgroundItem = 0f;
            _nextScore = 0f;
            _leadUntil = 0f;
            _accentUntil = 0f;
            _duckUntil = 0f;
        }

        private float AccentGain(GameSoundId id, float now)
        {
            var hold = id switch
            {
                GameSoundId.BalloonPopLuckyWrap => 0.1f,
                GameSoundId.BalloonPopSilver or GameSoundId.UiProgressComplete => 0.16f,
                _ => 0.28f
            };
            _leadUntil = Math.Max(_leadUntil, now + hold);
            if (id != GameSoundId.BalloonPopLuckyWrap)
            {
                _accentUntil = Math.Max(_accentUntil, now + hold);
            }

            return Math.Max(0.55f, DuckGain(now));
        }

        private float ImpactGain(Family family, float now, out bool materialOnly)
        {
            materialOnly = false;
            if (now < _next[(int)family])
            {
                return 0f;
            }

            _load *= (float)Math.Exp(-(now - _last) / 0.23f);
            _last = now;
            _next[(int)family] = now + (family switch
            {
                Family.Pop => 0.058f + Math.Min(_load * 0.014f, 0.048f),
                Family.Contact => 0.058f,
                Family.Item => 0.076f,
                _ => 0.105f
            });

            if (family == Family.Pop)
            {
                // A reward on the first hit replaces the note. Don't defer it to a ricochet.
                _nextScore = now + 0.18f;
                materialOnly = !_popNoteAvailable || now < _leadUntil;
                _popNoteAvailable = false;
            }

            var weight = family == Family.Detail ? 0.6f : 1f;
            var gain = 1f / (float)Math.Sqrt(1f + _load * (family == Family.Detail ? 1f : 0.42f));
            _load += weight;
            return gain * Math.Min(now < _accentUntil ? 0.5f : 1f, DuckGain(now));
        }

        private float DuckGain(float now)
        {
            // Recover gradually so a volley spanning the end of a win doesn't jump in level.
            return 1f - 0.76f * Math.Clamp((_duckUntil - now) / ReleaseSeconds, 0f, 1f);
        }

        private static Family FamilyOf(GameSoundId id)
        {
            return id switch
            {
                GameSoundId.BalloonPop or GameSoundId.BalloonPopTough or GameSoundId.BalloonPopTougher
                    or GameSoundId.BalloonPopRainbow or GameSoundId.BalloonPopUnbreakable => Family.Pop,
                GameSoundId.WallHit or GameSoundId.MushroomBounce or GameSoundId.BalloonResist
                    or GameSoundId.BalloonDeflect or GameSoundId.BalloonDeflectTough or GameSoundId.BalloonDeflectTougher
                    or GameSoundId.BalloonDeflectUnbreakable or GameSoundId.BalloonDeflectGolden
                    or GameSoundId.BalloonDeflectDisco or GameSoundId.BalloonDeflectNuke => Family.Contact,
                GameSoundId.ItemBomb or GameSoundId.ItemLaser or GameSoundId.ItemLightning
                    or GameSoundId.ItemPaint or GameSoundId.ItemShield or GameSoundId.ItemSnipe => Family.Item,
                GameSoundId.ScoreChime or GameSoundId.DiscoWaveTick or GameSoundId.ShieldLost or GameSoundId.ShieldGained
                    or GameSoundId.Strikethrough or GameSoundId.SpeedTap or GameSoundId.PierceDischarge => Family.Detail,
                GameSoundId.BalloonPopHeart or GameSoundId.BalloonPopGolden or GameSoundId.BalloonPopDisco
                    or GameSoundId.BalloonPopLuckyWrap or GameSoundId.BalloonPopGold or GameSoundId.BalloonPopSilver
                    or GameSoundId.UiProgressComplete => Family.Accent,
                _ => Family.Other
            };
        }

        private enum Family
        {
            Pop,
            Contact,
            Item,
            Detail,
            Accent,
            Other,
            Count
        }
    }
}
