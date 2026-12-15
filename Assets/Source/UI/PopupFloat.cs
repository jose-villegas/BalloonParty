using System;
using UnityEngine;

namespace BalloonParty.UI
{
    /// <summary>
    ///     How a pop-up comes and goes: it floats up, like a balloon. It fades in rising to its place from a little
    ///     below, growing to its size, goes slightly past it and settles back; it leaves the same way, up from its
    ///     place, gathering speed as it fades. At rest it is still. The group fades the whole pop-up, its backdrop
    ///     too, and takes no taps on the way out. It runs on real time, as a pop-up may hold the game's.
    /// </summary>
    internal sealed class PopupFloat : MonoBehaviour
    {
        // The frame a pop-up first lays itself out on can be long; counted whole, it would swallow the rise.
        private const float LongestStep = 1f / 30f;

        // Over half a turn and under a whole one: past its place once, then settling onto it.
        private const float Swing = 1.2f * Mathf.PI;

        // The share of the way in it takes to show fully: well before it is in its place, so the rise is seen.
        private const float FadeIn = 0.22f;

        [SerializeField] private CanvasGroup _group;

        [Tooltip("What is moved: the layer round a panel whose own place is read to fit it to the " +
                 "screen (CardFit), else the panel itself.")]
        [SerializeField] private RectTransform _carrier;

        [Tooltip("What is scaled: the panel.")]
        [SerializeField] private RectTransform _panel;

        [SerializeField] private PopupFloatTuning _tuning;

        private Phase _phase;
        private float _elapsed;
        private float _letGoHeight;
        private float _letGoScale;
        private float _letGoAlpha;
        private Action _gone;

        private void Awake()
        {
            enabled = _phase != Phase.Rest;
        }

        private void Update()
        {
            Advance(Mathf.Min(Time.unscaledDeltaTime, LongestStep));
        }

        /// <summary>Shows a pop-up whose object is inactive while it is closed.</summary>
        internal void Open()
        {
            gameObject.SetActive(true);
            Enter();
        }

        /// <summary>Lets go of a pop-up <see cref="Open" /> showed; its object goes inactive once it has faded.</summary>
        internal void Close()
        {
            if (gameObject.activeSelf && _phase != Phase.Leaving)
            {
                Leave(() => gameObject.SetActive(false));
            }
        }

        /// <summary>Shows the pop-up, floating up into its place. A pop-up still on its way out comes back.</summary>
        internal void Enter()
        {
            _gone = null;
            _group.blocksRaycasts = true;
            Begin(Phase.Entering);
        }

        /// <summary>
        ///     Lets go of the pop-up where it is, in its place or still coming. <paramref name="gone" /> is called
        ///     once it has faded.
        /// </summary>
        internal void Leave(Action gone = null)
        {
            _gone = gone;
            _letGoHeight = _carrier.anchoredPosition.y;
            _letGoScale = _panel.localScale.x;
            _letGoAlpha = _group.alpha;
            _group.blocksRaycasts = false;
            Begin(Phase.Leaving);
        }

        internal void Advance(float seconds)
        {
            if (_phase == Phase.Rest)
            {
                return;
            }

            _elapsed += seconds;
            var length = _phase == Phase.Entering ? _tuning.InSeconds : _tuning.OutSeconds;
            if (_elapsed < length)
            {
                Apply(_elapsed / length);
                return;
            }

            Finish();
        }

        private void Begin(Phase phase)
        {
            _phase = phase;
            _elapsed = 0f;
            enabled = true;
            Apply(0f);
        }

        // Put back in its place either way, so what shows it next without the float finds it there.
        private void Finish()
        {
            var left = _phase == Phase.Leaving;
            _phase = Phase.Rest;
            enabled = false;
            Apply(0f, 1f, left ? 0f : 1f);
            var gone = _gone;
            _gone = null;
            gone?.Invoke();
        }

        private void Apply(float progress)
        {
            if (_phase == Phase.Entering)
            {
                var below = (1f - progress) * (1f - progress) * Mathf.Cos(Swing * progress);
                Apply(-_tuning.Drift * below, Mathf.LerpUnclamped(1f, _tuning.StartScale, below),
                    Mathf.SmoothStep(0f, 1f, progress / FadeIn));
                return;
            }

            var gone = progress * progress;
            Apply(_letGoHeight + _tuning.Drift * gone, _letGoScale, _letGoAlpha * (1f - gone));
        }

        private void Apply(float height, float scale, float alpha)
        {
            _group.alpha = alpha;
            _carrier.anchoredPosition = new Vector2(0f, height);
            _panel.localScale = new Vector3(scale, scale, 1f);
        }

        private enum Phase
        {
            Rest,
            Entering,
            Leaving
        }
    }
}
