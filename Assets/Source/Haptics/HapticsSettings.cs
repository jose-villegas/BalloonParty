using System;
using BalloonParty.Audio;
using Shared.Haptics;
using UnityEngine;

namespace BalloonParty.Haptics
{
    /// <summary>
    ///     The game's pulses: each sound cue listed plays its pulse whenever it is asked to sound, so an event vibrates
    ///     where it is heard, with an effect that feels like what it does. In play only events have one: what happens on
    ///     every shot (ordinary pops and bounces, the shot's end) has none, so a vibration always means something. A
    ///     press in the UI ticks, lighter than any of them. Each pulse's
    ///     length is its primitive's on a Pixel 9 Pro, the time a weaker pulse waits for it.
    /// </summary>
    [CreateAssetMenu(menuName = "Configuration/Haptics Settings", fileName = "HapticsSettings")]
    internal sealed class HapticsSettings : ScriptableObject, IHapticsSettings
    {
        [Tooltip("The sound cues that vibrate, each with its pulse. A cue listed twice plays its first.")]
        [SerializeField] private HapticCue[] _cues =
        {
            // A hard balloon breaks with a crack, heavier the harder it is.
            new(GameSoundId.BalloonPopTough, HapticPrimitive.Click, 0.6f, 30),
            new(GameSoundId.BalloonPopTougher, HapticPrimitive.Click, 0.85f, 30),
            new(GameSoundId.BalloonPopUnbreakable, HapticPrimitive.Thud, 0.7f, 300),

            // A gift gives: a swell, long and warm for a heart; the disco ball whirls. A rainbow is common, so it is
            // barely felt.
            new(GameSoundId.BalloonPopHeart, HapticPrimitive.SlowRise, 0.7f, 500),
            new(GameSoundId.BalloonPopGolden, HapticPrimitive.QuickRise, 0.9f, 150),
            new(GameSoundId.BalloonPopRainbow, HapticPrimitive.LowTick, 0.3f, 12),
            new(GameSoundId.BalloonPopDisco, HapticPrimitive.Spin, 1f, 133),

            // Their plates turn the ball away with a click, the mirrors' lighter than the gold's: each hit counts
            // toward the gift.
            new(GameSoundId.BalloonDeflectGolden, HapticPrimitive.Click, 0.5f, 30),
            new(GameSoundId.BalloonDeflectDisco, HapticPrimitive.Tick, 1f, 5),

            // A blast knocks, a bomb's fading away; the nuke's fuse clicks down to it.
            new(GameSoundId.NukeArmed, HapticPrimitive.Click, 1f, 30),
            new(GameSoundId.NukeCountdownBeep, HapticPrimitive.Click, 0.5f, 30),
            new(GameSoundId.BalloonPopNuke, HapticPrimitive.Thud, 1f, 300),
            new(GameSoundId.ItemBomb, HapticPrimitive.Blast, 0.9f, 500),

            // The other items: a beam surges, lightning cracks, paint splashes and dies away, a shield charges
            // up, barely felt. A lance's is as long as its flight (LanceStrength).
            new(GameSoundId.ItemLaser, HapticPrimitive.QuickRise, 1f, 150),
            new(GameSoundId.ItemLightning, HapticPrimitive.Click, 1f, 30),
            new(GameSoundId.ItemPaint, HapticPrimitive.QuickFall, 0.6f, 100),
            new(GameSoundId.ItemShield, HapticPrimitive.QuickRise, 0.2f, 150),

            // The run: its end knocks, the point that wins a level clicks. The level-up has none: the board is already
            // on its way up.
            new(GameSoundId.GameOver, HapticPrimitive.Thud, 1f, 300),
            new(GameSoundId.LevelCompletePop, HapticPrimitive.Click, 0.8f, 30),
            new(GameSoundId.BoardClear, HapticPrimitive.QuickRise, 1f, 150),

            // Every button's press sound.
            new(GameSoundId.UiConfirm, HapticPrimitive.Tick, 0.8f, 5)
        };

        [Tooltip("The pulse of the balloons a lightning chain pops, after the crack it opens with.")]
        [SerializeField] private HapticPulse _chainPop = new(HapticPrimitive.Click, 0.4f, 30);

        [Tooltip("The least time between two of a chain's pulses, in real seconds: its pops come faster than that, " +
                 "and a click on each would run together into a buzz.")]
        [SerializeField] [Min(0f)] private float _chainPopIntervalSeconds = 0.08f;

        [Tooltip("The pulse of a line that costs hearts, one however many hearts it takes or balloons it turns away.")]
        [SerializeField] private HapticPulse _heartLoss = new(HapticPrimitive.Thud, 0.5f, 300);

        [Tooltip("How strong a lance's swell is as it reaches its wall. It lasts as long as the lance flies.")]
        [SerializeField] [Range(0f, 1f)] private float _lanceStrength = 0.7f;

        [Tooltip("The pulse of a volume slider at each tenth it passes.")]
        [SerializeField] private HapticPulse _sliderNotch = new(HapticPrimitive.Tick, 0.4f, 5);

        [Tooltip("The pulse the vibration slider plays at its new strength as it moves.")]
        [SerializeField] private HapticPulse _preview = new(HapticPrimitive.Click, 1f, 30);

        [Tooltip("The least time between two of the slider's pulses, in real seconds.")]
        [SerializeField] [Min(0f)] private float _previewIntervalSeconds = 0.15f;

        [NonSerialized] private HapticPulse[] _pulseBySound;

        public HapticPulse ChainPop => _chainPop;

        public float ChainPopIntervalSeconds => _chainPopIntervalSeconds;

        public HapticPulse HeartLoss => _heartLoss;

        public float LanceStrength => _lanceStrength;

        public HapticPulse SliderNotch => _sliderNotch;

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
