using System;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace BalloonParty.UI
{
    /// <summary>
    ///     On click, tweens a target's scale toward <see cref="_targetScale" /> and only then fires
    ///     <see cref="_onScaleComplete" /> — so a button's real actions run after the press animation,
    ///     not the instant it's clicked. Move the deferred actions off the Button's own On Click and
    ///     onto this component's On Scale Complete.
    /// </summary>
    [DisallowMultipleComponent]
    internal class ScaleDownButton : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _targetScale = new(0.9f, 0.9f, 1f);
        [SerializeField] private float _duration = 0.1f;
        [SerializeField] private Ease _ease = Ease.OutQuad;

        // Launch/menu screens can run at a ramped or zero timescale, so drive the press off unscaled time.
        [SerializeField] private bool _useUnscaledTime = true;

        [Tooltip("Scale back to where it was once the actions have run: for a button that stays on screen after a " +
                 "press.")]
        [SerializeField] private bool _springBack;

        [SerializeField] private UnityEvent _onScaleComplete;

        private Tween _tween;
        private bool _playing;
        private Vector3 _restScale;

        /// <summary>A press starts: the button takes it and its animation begins, however it came (a tap here, a
        /// <see cref="TapRelay" />'s).</summary>
        internal event Action Pressed;

        /// <summary>
        ///     Asked on a press, before the animation and the actions: false, and the button stays as it was. Null to
        ///     go straight on.
        /// </summary>
        internal Func<UniTask<bool>> AskFirst { get; set; }

        // Read by autoplay to find the button that does a thing, so it can tap that button as a player would.
        internal UnityEventBase OnScaleComplete => _onScaleComplete;

        private void Awake()
        {
            if (_target == null)
            {
                _target = transform;
            }

            _restScale = _target.localScale;
        }

        private void OnDisable()
        {
            _tween?.Kill();
            _tween = null;
            _playing = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Play();
        }

        // Public so it can equally be wired to a Button's On Click; the guard makes a double entry
        // (both the click handler and an On Click call) a no-op rather than a stacked tween.
        public void Play()
        {
            if (_playing)
            {
                return;
            }

            _playing = true;
            Pressed?.Invoke();
            if (AskFirst != null)
            {
                AskThenPlayAsync().Forget();
                return;
            }

            Shrink();
        }

        // Disabled while it waited, the press is over (OnDisable clears _playing): nothing is left to animate.
        private async UniTaskVoid AskThenPlayAsync()
        {
            var goOn = await AskFirst();
            if (this == null || !_playing)
            {
                return;
            }

            if (goOn)
            {
                Shrink();
                return;
            }

            _playing = false;
        }

        private void Shrink()
        {
            _tween?.Kill();
            _tween = _target.DOScale(_targetScale, _duration)
                .SetEase(_ease)
                .SetUpdate(_useUnscaledTime)
                .SetLink(gameObject)
                .OnComplete(CompletePress);
        }

        private void CompletePress()
        {
            _playing = false;
            _onScaleComplete?.Invoke();
            if (_springBack)
            {
                _tween = _target.DOScale(_restScale, _duration)
                    .SetEase(_ease)
                    .SetUpdate(_useUnscaledTime)
                    .SetLink(gameObject);
            }
        }
    }
}
