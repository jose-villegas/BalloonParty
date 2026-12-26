using BalloonParty.Configuration;
using BalloonParty.Game.Level;
using BalloonParty.Game.Score;
using BalloonParty.Shared;
using BalloonParty.Shared.Extensions;
using BalloonParty.Shared.Pool;
using BalloonParty.Shared.Messages;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using MessagePipe;
using UniRx;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using BalloonParty.Configuration.Palette;
using BalloonParty.Configuration.Cinematics;
using BalloonParty.Shared.TimeOfDay;

namespace BalloonParty.UI.Score
{
    public class ColorProgressBar : MonoBehaviour, ITrailEndpoint
    {
        private static readonly int CompletedParam = Animator.StringToHash("Completed");
        private static readonly int TrailHitTrigger = Animator.StringToHash("TrailHit");
#if UNITY_EDITOR
        private static GamePalette _cachedPalette;
#endif

        [Header("Configuration")] [PaletteColorName] [SerializeField]
        private string _colorName;

        [Tooltip("Toggled (not SetActive) when this color is gated out of the active level range.")]
        [SerializeField] private CanvasGroup _visibilityGroup;

        [Tooltip("Its flexibleWidth tweens 0↔1 so the bar grows in / shrinks out as its color is " +
                 "introduced or gated; the HorizontalLayoutGroup redistributes the rest. Excluded from " +
                 "layout only once fully hidden.")]
        [SerializeField] private LayoutElement _layoutElement;

        [Tooltip("Seconds for a bar to grow in / shrink out when its color is introduced or gated.")]
        [SerializeField] private float _visibilityTweenDuration = 0.4f;

        [Header("Visuals")] [SerializeField] private Graphic[] _graphicsToSetColor;

        [Header("Progress")] [SerializeField] private Slider _progressSlider;

        [Tooltip("Seconds the fill lerps over when points arrive. 0 = snap.")]
        [SerializeField] [Min(0f)] private float _fillLerpDuration = 0.25f;

        [Header("Feedback")] [SerializeField] private Animator _animator;

        [SerializeField] private ParticleSystem _completionParticleSystem;
        [SerializeField] private ProgressNotice _pointNoticePrefab;
        [SerializeField] private ProgressNotice _streakNoticePrefab;

        [Tooltip("The persistent '2x' badge shown while it's night. A single highlight ping-pongs across " +
                 "the colour bars: each badge's alpha and scale peak as the sweep reaches it, so brightness " +
                 "and breathe move together bar to bar. Supersedes any TweenOscillator on the badge itself.")]
        [SerializeField] private CanvasGroup _nightBonusBadge;

        [Tooltip("Full highlight sweeps across the whole row per second — normalized by bar count, so the " +
                 "tempo stays the same whether two bars are showing or five.")]
        [SerializeField] private float _nightBadgeSweepSpeed = 0.4f;

        [Tooltip("Highlight falloff width in bars. Larger blends neighbours together, so the sweep reads " +
                 "as a soft travelling wave rather than one bar lighting at a time.")]
        [SerializeField] private float _nightBadgeBlend = 1.6f;

        [Tooltip("Seconds to fade the whole badge in when night begins (and out when it ends), so they " +
                 "ease on rather than popping. 0 = instant.")]
        [SerializeField] private float _nightBadgeFadeDuration = 0.8f;

        [Tooltip("Extra CanvasGroups (e.g. a night background) that fade in/out with night mode alongside " +
                 "the badge but take no part in the sweep. For elements that must live outside the badge " +
                 "hierarchy — e.g. on a different sorting layer a child of the badge couldn't reach.")]
        [SerializeField] private CanvasGroup[] _nightFadeExtras;

        [Tooltip("Night badge alpha away from the highlight (x) and at it (y).")]
        [SerializeField] private Vector2 _nightBadgeAlphaRange = new(0.15f, 1f);

        [Tooltip("Night badge scale (breathe) away from the highlight (x) and at it (y).")]
        [SerializeField] private Vector2 _nightBadgeScaleRange = new(0.85f, 1.15f);

        [Tooltip("Night badge vertical bob amplitude in canvas units; 0 = no bob.")]
        [SerializeField] private float _nightBadgeBobAmplitude = 6f;

        [Tooltip("Night badge bob speed, in radians per second.")]
        [SerializeField] private float _nightBadgeBobSpeed = 3f;

        [Tooltip("Bob phase lag per bar (radians) — what makes the bob travel across the bars as a wave.")]
        [SerializeField] private float _nightBadgeBobPhase = 0.9f;

        [Inject] private IScoreTrailConfig _config;
        [Inject] private IGamePalette _palette;
        [Inject] private IActiveLevelParameters _levelParams;
        [Inject] private ILevelThresholds _thresholds;
        [Inject] private ISubscriber<StreakChangedMessage> _streakChangedSubscriber;
        [Inject] private ISubscriber<ScoreLevelUpMessage> _levelUpSubscriber;
        [Inject] private ISubscriber<ScoreTrailArrivedMessage> _trailArrivedSubscriber;
        [Inject] private ISubscriber<LevelUpFillTrailsMessage> _fillTrailsSubscriber;
        [Inject] private ISubscriber<LevelUpDismissedMessage> _dismissedSubscriber;
        [Inject] private ISubscriber<LevelTransitionCompletedMessage> _transitionCompletedSubscriber;
        [Inject] private ISubscriber<RunResetMessage> _resetSubscriber;
        [Inject] private PoolManager _poolManager;
        [Inject] private ILevelProgress _levelProgress;
        [Inject] private IColorStreak _streakTracker;
        [Inject] private ScoreTrailService _scoreTrailService;
        [Inject] private ITimeOfDayNight _timeOfDayNight;
        [Inject] private IPublisher<ProgressBarCompletedMessage> _progressBarCompletedPublisher;

        private ProgressNoticePresenter _notices;
        private PaletteEntry _colorConfig;
        private int _stashedMaxValue;
        private int _shownStreak;
        private bool _active;
        private int _barIndex;
        private int _barCount = 1;
        private float _nightIntro;
        private RectTransform _nightBadgeRect;
        private Vector2 _nightBadgeBasePos;
        private Tween _flexTween;
        private Tween _fillTween;
        private float _targetFill;

        public Vector3 Center => RectAnchorMath.Center((RectTransform)transform);

        // The level-up ceremony is running (popup + Ascent) until the FSM returns to Playing — during it
        // scoring is closed, so trail arrivals / score points shouldn't spawn notices or move the slider.
        private bool LevelUpInProgress => _levelProgress.Phase.Value == LevelUpPhase.Pending
                                          || _levelProgress.Phase.Value == LevelUpPhase.Transitioning;

        private void Awake()
        {
            // Self-heal prefabs predating these fields.
            if (_visibilityGroup == null)
            {
                _visibilityGroup = GetComponent<CanvasGroup>();
            }

            if (_visibilityGroup == null)
            {
                _visibilityGroup = gameObject.AddComponent<CanvasGroup>();
            }

            if (_layoutElement == null)
            {
                _layoutElement = GetComponent<LayoutElement>();
            }

            if (_layoutElement == null)
            {
                _layoutElement = gameObject.AddComponent<LayoutElement>();
            }
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(_colorName) || _graphicsToSetColor == null)
            {
                return;
            }

            var palette = FindPalette();
            if (palette == null)
            {
                return;
            }

            var entry = palette.GetEntry(_colorName);
            if (entry == null)
            {
                return;
            }

            foreach (var g in _graphicsToSetColor)
            {
                if (g != null)
                {
                    g.color = entry.Color.WithAlpha(g.color.a);
                }
            }
#endif
        }

        private void Start()
        {
            CacheBarPosition();
            CacheNightBadgeBase();
            _colorConfig = _palette.GetEntry(_colorName);
            _notices = new ProgressNoticePresenter(
                _poolManager,
                _pointNoticePrefab,
                _streakNoticePrefab,
                transform,
                _colorConfig.Name,
                _colorConfig.Color);

            foreach (var g in _graphicsToSetColor)
            {
                g.color = _colorConfig.Color.WithAlpha(g.color.a);
            }

            var required = _levelProgress.GetRequiredPoints();
            _progressSlider.maxValue = required;
            _progressSlider.value = _levelProgress.GetProgress(_colorConfig.Name);
            _targetFill = _progressSlider.value;

            _scoreTrailService.RegisterTarget(_colorConfig.Name, this, _colorConfig.Color);
            ApplyVisibility(animate: false);

            // Amortized over frames (destroyCancellationToken ties it to this bar's lifetime) so a bar
            // built at level setup never spikes into a hitch.
            // Must run before the arrival subscriptions below: PrewarmAsync registers the notice pool
            // with the bar as its container synchronously at its top — a spawn racing ahead of it would
            // fall back to GetOrRegister's un-homed [Pool]-root channel and reintroduce per-spawn reparents.
            _notices.PrewarmAsync(
                _config.ProgressNoticePrewarmPerColor,
                _config.ProgressNoticePrewarmPerColor,
                destroyCancellationToken).Forget();

            _streakChangedSubscriber.Subscribe(_ => OnStreakChanged()).AddTo(this);
            _levelUpSubscriber.Subscribe(OnLevelUp).AddTo(this);
            _trailArrivedSubscriber.Subscribe(OnTrailArrived).AddTo(this);
            _fillTrailsSubscriber.Subscribe(OnFillTrails).AddTo(this);
            _dismissedSubscriber.Subscribe(_ => OnDismissed()).AddTo(this);
            _transitionCompletedSubscriber.Subscribe(_ => OnTransitionCompleted()).AddTo(this);
            _resetSubscriber.Subscribe(_ => OnRunReset()).AddTo(this);
        }

        private void Update()
        {
            var hasExtras = _nightFadeExtras != null && _nightFadeExtras.Length > 0;
            if (_nightBonusBadge == null && !hasExtras)
            {
                return;
            }

            // Ease everything in when night begins and out when it ends (unscaled), so it fades on rather
            // than popping. Elements stay inactive until the intro leaves 0 and after it returns.
            var target = _timeOfDayNight.IsNight ? 1f : 0f;
            var fadeStep = _nightBadgeFadeDuration > 0f ? Time.unscaledDeltaTime / _nightBadgeFadeDuration : 1f;
            _nightIntro = Mathf.MoveTowards(_nightIntro, target, fadeStep);

            // Extras (e.g. a night background) fade flat with the intro — no sweep — so they can sit on a
            // different sorting layer than the badge instead of inside its hierarchy.
            if (hasExtras)
            {
                for (var i = 0; i < _nightFadeExtras.Length; i++)
                {
                    ApplyNightFade(_nightFadeExtras[i], _nightIntro);
                }
            }

            if (_nightBonusBadge == null)
            {
                return;
            }

            if (_nightIntro <= 0f)
            {
                if (_nightBonusBadge.gameObject.activeSelf)
                {
                    _nightBonusBadge.gameObject.SetActive(false);
                }

                return;
            }

            if (!_nightBonusBadge.gameObject.activeSelf)
            {
                _nightBonusBadge.gameObject.SetActive(true);
            }

            // Unscaled so the sweep keeps moving through the level-up freeze, like the notices. A soft
            // highlight ping-pongs across the row (velocity scaled by the span so a full sweep takes the
            // same time at any bar count). The falloff is wide and smoothstepped, so adjacent bars share
            // the glow and it reads as a blended wave; alpha and scale ride the same value so brightness
            // and breathe move together. The intro factor fades the alpha up/down over the transition.
            var span = Mathf.Max(1, _barCount - 1);
            var position = Mathf.PingPong(Time.unscaledTime * _nightBadgeSweepSpeed * span * 2f, span);
            var reach = Mathf.Abs(_barIndex - position) / Mathf.Max(0.01f, _nightBadgeBlend);
            var closeness = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(reach));
            _nightBonusBadge.alpha = Mathf.Lerp(_nightBadgeAlphaRange.x, _nightBadgeAlphaRange.y, closeness) * _nightIntro;
            _nightBonusBadge.transform.localScale = Vector3.one * Mathf.Lerp(_nightBadgeScaleRange.x, _nightBadgeScaleRange.y, closeness);

            // Vertical bob, phase-lagged by bar index so the row bobs as a travelling wave; eased by the
            // intro so it settles to rest as the badge fades out.
            if (_nightBadgeRect != null)
            {
                var bob = Mathf.Sin(Time.unscaledTime * _nightBadgeBobSpeed + _barIndex * _nightBadgeBobPhase)
                    * _nightBadgeBobAmplitude * _nightIntro;
                _nightBadgeRect.anchoredPosition = _nightBadgeBasePos + new Vector2(0f, bob);
            }
        }

        // Fades a flat night element to the intro factor and drops it out of the canvas once fully faded,
        // so it eases in/out with night mode without taking part in the badge sweep.
        private static void ApplyNightFade(CanvasGroup group, float intro)
        {
            if (group == null)
            {
                return;
            }

            var showing = intro > 0f;
            if (group.gameObject.activeSelf != showing)
            {
                group.gameObject.SetActive(showing);
            }

            if (showing)
            {
                group.alpha = intro;
            }
        }

        // Captures the badge's resting anchored position once, so the per-frame bob offsets from it rather
        // than drifting. Null rect (a non-UI badge) simply disables the bob.
        private void CacheNightBadgeBase()
        {
            _nightBadgeRect = _nightBonusBadge != null ? _nightBonusBadge.transform as RectTransform : null;
            if (_nightBadgeRect != null)
            {
                _nightBadgeBasePos = _nightBadgeRect.anchoredPosition;
            }
        }

        // This bar's position among its ColorProgressBar siblings, and their total — so the highlight can
        // ping-pong across the row even if non-bar siblings sit between the bars.
        private void CacheBarPosition()
        {
            var parent = transform.parent;
            if (parent == null)
            {
                return;
            }

            var count = 0;
            for (var i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child == transform)
                {
                    _barIndex = count;
                }

                if (child.GetComponent<ColorProgressBar>() != null)
                {
                    count++;
                }
            }

            _barCount = Mathf.Max(1, count);
        }

#if UNITY_EDITOR
        private static GamePalette FindPalette()
        {
            if (_cachedPalette == null)
            {
                var guids = UnityEditor.AssetDatabase.FindAssets("t:GamePalette");
                if (guids.Length > 0)
                {
                    _cachedPalette = UnityEditor.AssetDatabase.LoadAssetAtPath<GamePalette>(
                        UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }

            return _cachedPalette;
        }
#endif

        // Driven by the streak signal (any colour), so we also catch this colour's streak being lost when a
        // different colour is popped — not just its own pops. The notice persists until the streak grows
        // into a new value (re-pop) or drops out of multiplier range (dismiss).
        private void OnStreakChanged()
        {
            if (LevelUpInProgress)
            {
                return;
            }

            var streak = _streakTracker.GetStreak(_colorConfig.Name);
            if (streak == _shownStreak)
            {
                return;
            }

            _shownStreak = streak;
            if (streak > 1)
            {
                _notices.ShowStreak(streak);
            }
            else
            {
                _notices.DismissStreak();
            }
        }

        private void OnLevelUp(ScoreLevelUpMessage msg)
        {
            _stashedMaxValue = _thresholds.PointsRequiredForLevel(msg.NewLevel);

            // The watermark only fires this once every colour has confirmed its requirement, but the slider
            // sums points as trails LAND — the ones still in flight are frozen behind the popup, so the bar
            // can read low. Snap it full (maxValue is still this level's requirement) so the popup shows the
            // score that was actually reached, and the drain starts from a completed bar.
            _progressSlider.value = _progressSlider.maxValue;
            _targetFill = _progressSlider.maxValue;
            _fillTween?.Kill();

            ClearCompletionVfx();
            // Animate existing notices out (not a hard snap) as the popup takes over. New ones stay
            // suppressed for the rest of the ceremony via the level FSM phase (see OnTrailArrived) — score
            // trails still in flight keep arriving and would otherwise spawn notices behind the popup.
            _notices.DismissAllAnimated();
            _shownStreak = 0;
        }

        // Not called from OnLevelUp — subscriber order is unenforced, so this runs only at
        // Start/OnRunReset (snap) and OnTransitionCompleted (animated, when a level change alters the
        // colour set — deferred to when the board has settled and the player can fire again).
        private void ApplyVisibility(bool animate)
        {
            var active = IsColorActive();
            if (animate && active == _active)
            {
                return;
            }

            _active = active;
            _visibilityGroup.interactable = active;
            _visibilityGroup.blocksRaycasts = active;

            var targetFlex = active ? 1f : 0f;
            var targetAlpha = active ? 1f : 0f;

            _flexTween?.Kill();
            _fillTween?.Kill();
            _visibilityGroup.DOKill();

            if (!animate)
            {
                _layoutElement.ignoreLayout = !active;
                _layoutElement.flexibleWidth = targetFlex;
                _visibilityGroup.alpha = targetAlpha;
                return;
            }

            // Tween flexibleWidth so the HorizontalLayoutGroup redistributes across the other bars each
            // frame (they adapt without their own tween). Stay in layout for the whole tween; only drop
            // out once fully hidden so a shrunk-away bar leaves no gap. Unscaled so it plays at a steady
            // rate through the level-up time ramp.
            _layoutElement.ignoreLayout = false;
            _flexTween = DOTween
                .To(() => _layoutElement.flexibleWidth, v => _layoutElement.flexibleWidth = v, targetFlex,
                    _visibilityTweenDuration)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() => _layoutElement.ignoreLayout = !active);
            _visibilityGroup.DOFade(targetAlpha, _visibilityTweenDuration).SetUpdate(true).SetLink(gameObject);
        }

        private bool IsColorActive()
        {
            var allowed = _levelParams.Current.AllowedColors;
            for (var i = 0; i < allowed.Count; i++)
            {
                if (allowed[i] == _colorConfig.Name)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnRunReset()
        {
            _fillTween?.Kill();
            _progressSlider.maxValue = _levelProgress.GetRequiredPoints();
            _progressSlider.value = _levelProgress.GetProgress(_colorConfig.Name);
            _targetFill = _progressSlider.value;
            ClearCompletionVfx();
            _notices.DismissAllNotices();
            _shownStreak = 0;
            ApplyVisibility(animate: false);
        }

        private void ClearCompletionVfx()
        {
            _completionParticleSystem.Stop();
            _completionParticleSystem.gameObject.SetActive(false);
            _animator.SetBool(CompletedParam, false);
        }

        private void OnFillTrails(LevelUpFillTrailsMessage msg)
        {
            DrainSliderAsync(msg.TrailsPerBar, msg.StaggerDelay).Forget();
        }

        private void OnDismissed()
        {
            _fillTween?.Kill();
            _progressSlider.maxValue = _stashedMaxValue;
            _progressSlider.value = 0;
            _targetFill = 0f;
            ClearCompletionVfx();
        }

        // The reveal/hide tween waits for the transition to finish (board settled, thrower resumed) so
        // the new colour bar slides in exactly when the player regains control, not at popup dismissal.
        private void OnTransitionCompleted()
        {
            ApplyVisibility(animate: true);
        }

        private async UniTaskVoid DrainSliderAsync(int steps, float staggerDelay)
        {
            _fillTween?.Kill();
            _targetFill = _progressSlider.value;

            var staggerMs = Mathf.RoundToInt(staggerDelay * 1000f);
            var drainPerStep = _targetFill / steps;

            for (var i = 0; i < steps; i++)
            {
                _targetFill = Mathf.Max(0f, _targetFill - drainPerStep);
                LerpFillTo(_targetFill);

                if (i < steps - 1)
                {
                    await UniTask.Delay(staggerMs, true,
                        cancellationToken: destroyCancellationToken);
                }
            }

            _targetFill = 0f;
            LerpFillTo(0f);
        }

        private void OnTrailArrived(ScoreTrailArrivedMessage msg)
        {
            // Trails still in flight when the level-up began keep arriving; ignore them for the ceremony
            // so no notices/slider changes land behind the popup.
            if (LevelUpInProgress || msg.ColorName != _colorConfig.Name)
            {
                return;
            }

            _animator.SetTrigger(TrailHitTrigger);
            var anchored = RectAnchorMath.WorldToAnchoredPosition((RectTransform)transform, msg.WorldPosition);
            _notices.SpawnPointNotice(anchored, msg.Points);

            // Extra points still get a notice, but only the crossing completes the bar.
            if (_targetFill >= _progressSlider.maxValue)
            {
                return;
            }

            _targetFill = Mathf.Min(_targetFill + msg.Points, _progressSlider.maxValue);
            LerpFillTo(_targetFill);

            if (_targetFill >= _progressSlider.maxValue)
            {
                _completionParticleSystem.gameObject.SetActive(true);
                _completionParticleSystem.Play();
                _animator.SetBool(CompletedParam, true);
                _progressBarCompletedPublisher.Publish(new ProgressBarCompletedMessage(_colorConfig.Name));
            }
        }

        public Vector3 RandomPosition()
        {
            return RectAnchorMath.RandomPosition((RectTransform)transform);
        }

        private void LerpFillTo(float target)
        {
            _fillTween?.Kill();
            if (_fillLerpDuration <= 0f)
            {
                _progressSlider.value = target;
                return;
            }

            _fillTween = DOTween.To(() => _progressSlider.value, x => _progressSlider.value = x, target,
                _fillLerpDuration).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
        }
    }
}
