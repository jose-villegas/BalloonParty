using System;
using BalloonParty.Audio;
using Shared.Haptics;
using UnityEngine;

namespace BalloonParty.Haptics
{
    /// <summary>
    ///     The game's pulses: each sound cue listed plays its pulse whenever it is asked to sound, so an event vibrates
    ///     where it is heard. Streams of sound (shots, wall bounces, loops) have none.
    /// </summary>
    [CreateAssetMenu(menuName = "Configuration/Haptics Settings", fileName = "HapticsSettings")]
    internal sealed class HapticsSettings : ScriptableObject, IHapticsSettings
    {
        [Tooltip("The sound cues that vibrate, each with its pulse. A cue listed twice plays its first.")]
        [SerializeField] private HapticCue[] _cues =
        {
            new(GameSoundId.BalloonPop, HapticPrimitive.Tick, 0.4f, 15),
            new(GameSoundId.BalloonPopTough, HapticPrimitive.Tick, 0.4f, 15),
            new(GameSoundId.BalloonPopTougher, HapticPrimitive.Tick, 0.4f, 15),
            new(GameSoundId.BalloonPopRainbow, HapticPrimitive.Tick, 0.4f, 15),
            new(GameSoundId.BalloonPopSilver, HapticPrimitive.Tick, 0.4f, 15),
            new(GameSoundId.BalloonPopGold, HapticPrimitive.Tick, 0.4f, 15),
            new(GameSoundId.MushroomBounce, HapticPrimitive.Tick, 0.4f, 15),
            new(GameSoundId.BalloonDeflect, HapticPrimitive.LowTick, 0.5f, 20),
            new(GameSoundId.BalloonDeflectTough, HapticPrimitive.LowTick, 0.5f, 20),
            new(GameSoundId.BalloonDeflectTougher, HapticPrimitive.LowTick, 0.5f, 20),
            new(GameSoundId.BalloonDeflectUnbreakable, HapticPrimitive.LowTick, 0.6f, 20),
            new(GameSoundId.BalloonDeflectGolden, HapticPrimitive.LowTick, 0.5f, 20),
            new(GameSoundId.BalloonDeflectDisco, HapticPrimitive.LowTick, 0.5f, 20),
            new(GameSoundId.BalloonDeflectNuke, HapticPrimitive.LowTick, 0.6f, 20),
            new(GameSoundId.BalloonPopUnbreakable, HapticPrimitive.Thud, 0.8f, 60),
            new(GameSoundId.BalloonPopHeart, HapticPrimitive.QuickRise, 0.8f, 80),
            new(GameSoundId.BalloonPopGolden, HapticPrimitive.QuickRise, 0.8f, 80),
            new(GameSoundId.BalloonPopDisco, HapticPrimitive.QuickRise, 0.8f, 80),
            new(GameSoundId.BalloonPopNuke, HapticPrimitive.Thud, 1f, 400),
            new(GameSoundId.NukeArmed, HapticPrimitive.Click, 1f, 40),
            new(GameSoundId.NukeCountdownBeep, HapticPrimitive.Tick, 0.6f, 20),
            new(GameSoundId.ItemBomb, HapticPrimitive.Thud, 1f, 120),
            new(GameSoundId.ItemLaser, HapticPrimitive.QuickRise, 0.8f, 100),
            new(GameSoundId.ItemLightning, HapticPrimitive.Click, 0.8f, 50),
            new(GameSoundId.ItemPaint, HapticPrimitive.QuickRise, 0.5f, 60),
            new(GameSoundId.ItemSnipe, HapticPrimitive.Click, 0.6f, 30),
            new(GameSoundId.ItemShield, HapticPrimitive.Click, 0.6f, 30),
            new(GameSoundId.ShieldLost, HapticPrimitive.Click, 0.7f, 40),
            new(GameSoundId.ProjectileDeath, HapticPrimitive.QuickFall, 0.7f, 80),
            new(GameSoundId.Strikethrough, HapticPrimitive.LowTick, 0.6f, 40),
            new(GameSoundId.OverflowThud, HapticPrimitive.Thud, 1f, 150),
            new(GameSoundId.HeartDrain, HapticPrimitive.Thud, 1f, 200),
            new(GameSoundId.GameOver, HapticPrimitive.Thud, 1f, 300),
            new(GameSoundId.LevelCompletePop, HapticPrimitive.Click, 0.8f, 40),
            new(GameSoundId.LevelUp, HapticPrimitive.SlowRise, 0.8f, 300),
            new(GameSoundId.BoardClear, HapticPrimitive.QuickRise, 0.8f, 120),
            new(GameSoundId.UiConfirm, HapticPrimitive.Tick, 0.7f, 20)
        };

        [Tooltip("The pulse the vibration slider plays at its new strength as it moves.")]
        [SerializeField] private HapticPulse _preview = new(HapticPrimitive.Click, 1f, 30);

        [Tooltip("The least time between two of the slider's pulses, in real seconds.")]
        [SerializeField] [Min(0f)] private float _previewIntervalSeconds = 0.15f;

        [NonSerialized] private HapticPulse[] _pulseBySound;

        public HapticPulse Preview => _preview;

        public float PreviewIntervalSeconds => _previewIntervalSeconds;

        private void OnValidate()
        {
            _pulseBySound = null;
        }

        public bool TryGetCue(GameSoundId sound, out HapticPulse pulse)
        {
            _pulseBySound ??= IndexBySound(_cues);
            var index = (int)sound;
            pulse = index >= 0 && index < _pulseBySound.Length ? _pulseBySound[index] : default;
            return pulse.Strength > 0f && pulse.Milliseconds > 0;
        }

        // A lookup by the sound's ordinal, so a cue costs an index rather than a search on every sound played.
        private static HapticPulse[] IndexBySound(HapticCue[] cues)
        {
            var bySound = new HapticPulse[Enum.GetValues(typeof(GameSoundId)).Length];
            for (var i = cues.Length - 1; i >= 0; i--)
            {
                var index = (int)cues[i].Sound;
                if (index >= 0 && index < bySound.Length)
                {
                    bySound[index] = cues[i].Pulse;
                }
            }

            return bySound;
        }
    }
}
