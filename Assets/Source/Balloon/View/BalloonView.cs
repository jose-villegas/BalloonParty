using System;
using Baiyuandian.BounceLight;
using BalloonParty.Balloon.Controller;
using BalloonParty.Balloon.Model;
using BalloonParty.Balloon.Type;
using BalloonParty.Configuration;
using BalloonParty.Item;
using BalloonParty.Nudge;
using BalloonParty.Prediction;
using BalloonParty.Projectile;
using BalloonParty.Shared;
using BalloonParty.Shared.Animation;
using BalloonParty.Shared.Diagnostics;
using BalloonParty.Shared.Rendering;
using BalloonParty.Shared.Extensions;
using BalloonParty.Shared.Pool;
using BalloonParty.Slots.Capabilities;
using BalloonParty.Slots.Actor;
using DG.Tweening;
using UniRx;
using UnityEngine;
using VContainer;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Configuration.Palette;
using BalloonParty.Configuration.Items;

namespace BalloonParty.Balloon.View
{
    public class BalloonView : MonoBehaviour, IPoolable, ISlotActorView, IPaintReactive, INudgeable,
        IBalloonMotionView, IBalloonSwayView, IHostsSpinningItem
    {
        private static readonly int IsStableParam = Animator.StringToHash("IsStable");
        private static readonly int TimeOffsetId = Shader.PropertyToID("_TimeOffset");

        [Header("References")] [SerializeField]
        private ColorableRenderer[] _colorableRenderers;

        [SerializeField] private Animator _animator;
        [SerializeField] private Renderer[] _spriteLayerRenderers;
        [SerializeField] private Collider2D _collider;
        [SerializeField] private TweenTracker _tweenTracker;
        [SerializeField] private ItemDisplayService _itemService;

        [Tooltip("The colourable body sprite — the only renderer swapped to the rainbow material.")]
        [SerializeField] private SpriteRenderer _bodyRenderer;

        [Tooltip("Optional paint-splash drip overlay, played when the Paint item hits this balloon.")]
        [SerializeField] private PaintDripOverlay _paintDrip;

        [Tooltip("Renderers that must sort above a hosted item (e.g. a foreground overlay); ordered above " +
                 "the item when one is present, just above the body when not.")]
        [SerializeField] private Renderer[] _aboveItemRenderers;

        [Tooltip("Child the float-away tilts. Keep baked specular-fake sprites parented outside it so their " +
                 "light direction stays fixed when the body swings. Falls back to the root if unset.")]
        [SerializeField] private Transform _swayPivot;

        [Tooltip("Shared aim-sighting probe (e.g. on a child \"HitMarkers\" object) — Configure()'d with " +
                 "this balloon's IProjectileFacingSource so TraceHitMarker and any item SightReaction can " +
                 "read it instead of each re-tracing.")]
        [SerializeField] private PredictionSightProbe _sightProbe;

        [Tooltip("The knot under the body: where the tough snake's springs tie on. Only toughs show it.")]
        [SerializeField] private SpriteRenderer _knot;

        [Tooltip("The baked drop shadow: the tough snake's springs cast theirs with its material, so they fall " +
                 "the same way.")]
        [SerializeField] private SpriteRenderer _bakedShadow;

        [Header("Sorting")] [SerializeField] private int _baseSortingLayer;

        [Inject] private IBalloonsConfiguration _balloonsConfig;
        [Inject] private IGamePalette _palette;
        [Inject] private ISlotGridConfig _config;
        [Inject] private IItemConfiguration _itemConfig;
        [Inject] private PoolManager _poolManager;
        [Inject] private BalloonMotionTicker _motionTicker;
        [Inject] private BalloonSwayTicker _swayTicker;
        [Inject] private LightField _lightField;
        [Inject] private IProjectileFacingSource _projectileFacing;

        private readonly CompositeDisposable _bindDisposables = new();

        private IBalloonViewBinding[] _viewBindings;
        private IBalloonVariant _variant;
        private HitVfxOverride[] _hitVfxOverrides;
        private Material _originalBodyMaterial;
        private MaterialPropertyBlock _rainbowBlock;

        // Created the first time this view's balloon wears foam; most balloons never do.
        private FoamCoatOverlay _foamCoat;
        private LuckyWrapOverlay _wrap;

        // A first coat waits out of sight while the foam that brings it hops over (RipeBubbleBurstView).
        private bool _coatHeld;

        // The child the sway ticker turns, set once this prefab's Animator is found to play the controller the
        // ticker's sway was baked from. Null leaves the Animator in charge: a variant with a controller of its
        // own, which animates more than a sway (tough, unbreakable, golden, disco, nuke).
        private Transform _tickedSwayPivot;
        private bool _swayResolved;

        public IBalloonModel Model { get; private set; }
        public IBalloonVariant Variant => _variant;
        public TweenTracker TweenTracker => _tweenTracker;
        public SlotActorKind ActorKind => SlotActorKind.Dynamic;
        public Transform RotationPivot => _swayPivot != null ? _swayPivot : transform;

        // World-space contact radius for exact-contact deflection (uniform scale assumed, matching
        // the light-driven accessories' convention). Falls back to bounds for non-circle colliders.
        public float ContactRadius => _collider is CircleCollider2D circle
            ? circle.radius * transform.lossyScale.x
            : _collider != null ? _collider.bounds.extents.x : 0f;

        // Item effect boards (@ref plan_shot_solver_accuracy Phase C §2.3) must skip a balloon mid-
        // despawn — its collider is disabled before the view actually returns to the pool.
        public bool HasActiveCollider => _collider != null && _collider.enabled;

        // The deflection reflects off the collider, not the pivot. The balloon prefabs happen to
        // centre theirs today, which is exactly why this should be read rather than assumed — an
        // offset added later would otherwise bend every shot around a circle that is not there.
        public Vector3 ContactCenter =>
            _collider != null ? transform.TransformPoint(_collider.offset) : transform.position;

        Vector3 IBalloonMotionView.Position
        {
            get => transform.position;
            set => transform.position = value;
        }

        internal ITransformCapture TransformCapture => _itemService?.TransformCapture;
        internal SpriteRenderer Knot => _knot;
        internal SpriteRenderer BakedShadow => _bakedShadow;

        /// <summary>The sorting order the foam coat draws at: over everything the balloon owns.</summary>
        internal int CoatSortingOrder => Model != null ? CoatOrder(Model.SlotIndex.Value) : 0;

        // The same component TransformCapture exposes, narrowed to its non-destructive read-only face —
        // the aim telegraph must be able to read a Laser's angle without CaptureSnapshot stopping its spin.
        ISpinningItemVisual IHostsSpinningItem.SpinningItem => _itemService?.TransformCapture as ISpinningItemVisual;

        private void Awake()
        {
            _viewBindings = GetComponentsInChildren<IBalloonViewBinding>();
            _variant = GetComponentInParent<IBalloonVariant>();

            if (_bodyRenderer != null)
            {
                _originalBodyMaterial = _bodyRenderer.sharedMaterial;
            }

            // Not DI-injected (mirrors how ItemDisplayService hands the pooled item's own probe its
            // source) — wired here, once, since this balloon's IProjectileFacingSource never changes
            // across its pooled lifetime. TraceHitMarker and any item SightReaction on this balloon read
            // the probe's answer instead of each re-tracing.
            if (_sightProbe != null)
            {
                _sightProbe.Configure(_projectileFacing);
            }
        }

        private void OnDestroy()
        {
            // A view destroyed without being despawned must leave the ticker, or its next pass writes to a
            // destroyed transform.
            EndTickedSway();
        }

        void IBalloonSwayView.ApplySway(float degrees)
        {
            var half = degrees * (Mathf.Deg2Rad * 0.5f);
            _tickedSwayPivot.localRotation = new Quaternion(0f, 0f, Mathf.Sin(half), Mathf.Cos(half));
        }

        public void OnSpawned()
        {
            transform.localScale = Vector3.one;
            RotationPivot.localRotation = Quaternion.identity;
            transform.position = Vector3.one * -1000f;

            StartIdleSway();

            foreach (var r in _spriteLayerRenderers)
            {
                r.enabled = true;
            }

            if (_collider != null)
            {
                _collider.enabled = true;
            }
        }

        public void OnDespawned()
        {
            TweenTracker.Kill();
            transform.DOKill();
            _motionTicker?.CancelAll(this);
            EndTickedSway();
            _bindDisposables.Clear();
            _itemService?.Unbind();
            SetBodyMaterial(_originalBodyMaterial);
            _paintDrip?.Stop();
            _coatHeld = false;
            HideCoat();
            _wrap?.Hide();
            Model = null;
            _hitVfxOverrides = null;
        }

        // The Paint item plays this on both accepted and resisting balloons; the body underneath has
        // already committed the new colour (accept) or not (reject), so the same drip reads as paint
        // settling or sliding off. A no-op when the prefab has no overlay wired.
        public void PlayPaintDrip(Color paintColor, bool rainbow)
        {
            _paintDrip?.Play(paintColor, rainbow);
        }

        // The pool restores the authored scale on spawn, so scaling the spawned burst here never leaks.
        public void PlayRecolourBurst(Color oldColor, float scale)
        {
            var prefab = _balloonsConfig.DefaultPopVfxPrefab;
            if (prefab == null || scale <= 0f)
            {
                return;
            }

            _poolManager.PlayParticle(prefab, transform.position, oldColor).transform.localScale *= scale;
        }

        // Stops the idle sway so a board effect's tween owns the balloon's rotation without the sway
        // clobbering it each frame. OnSpawned starts it again for the next reuse.
        internal void SuspendAnimator()
        {
            if (_tickedSwayPivot != null)
            {
                EndTickedSway();
                return;
            }

            if (_animator != null)
            {
                _animator.enabled = false;
            }
        }

        // Kills reactive subscriptions while preserving the current visual state — outgoing balloons keep
        // their band colours frozen rather than reacting to the incoming level's allowed-colours change.
        internal void FreezeVisualState()
        {
            _bindDisposables.Clear();
        }

        public void Bind(IBalloonModel model)
        {
            _bindDisposables.Clear();
            Model = model;
            _wrap?.Hide();
            if (model is BalloonModelBase { Wrap: not WrapTier.None } wrapped)
            {
                ShowWrap(wrapped, Vector2.zero);
            }

            if (model is IHasColor colorable)
            {
                // Colour is the single source of truth: the rainbow wildcard id drives the material
                // swap, any other id drives the per-colour tint — so a mid-life Paint convert re-derives
                // correctly from one subscription.
                colorable.Color
                    .Subscribe(colorId => ApplyColorMode(colorId))
                    .AddTo(_bindDisposables);
            }

            model.SlotIndex
                .Subscribe(ApplySortingOrder)
                .AddTo(_bindDisposables);

            // A pooled view may last have shown a coated balloon, or held one back.
            _coatHeld = false;
            HideCoat();
            if (model is ICoatable coatable)
            {
                coatable.Coat
                    .Subscribe(ShowCoat)
                    .AddTo(_bindDisposables);
            }

            if (_animator != null)
            {
                model.IsStable
                    .Subscribe(SetSwayStable)
                    .AddTo(_bindDisposables);
            }

            foreach (var binding in _viewBindings)
            {
                binding.Bind(model, _bindDisposables);
            }

            if (_itemService != null && model is IHasItemSlot itemSlot)
            {
                _itemService.Bind(itemSlot.Item,
                    itemSlot.Color,
                    model.SlotIndex,
                    _config,
                    _itemConfig,
                    _palette,
                    _baseSortingLayer,
                    // Leave a slot under the item for flecks even if the wave arrives after the item.
                    _spriteLayerRenderers.Length + 1,
                    _poolManager,
                    _lightField,
                    _projectileFacing,
                    // The item's sorting footprint just changed (added/removed) — re-layer our
                    // above-item renderers (and the paint drip, which sits above them) over the item's
                    // new top order (or the body, if it's gone).
                    () => ApplyItemDependentSorting(Model.SlotIndex.Value));
            }
        }

        /// <summary>
        ///     Keeps the coat out of sight while the foam that brings it is on its way; <see cref="ReleaseCoat" /> shows
        ///     it as the foam lands. Binding another balloon or despawning lets go.
        /// </summary>
        internal void HoldCoat()
        {
            _coatHeld = true;
            HideCoat();
        }

        /// <summary>Shows the coat the balloon wears now, if it still wears one, after <see cref="HoldCoat" />.</summary>
        internal void ReleaseCoat()
        {
            if (!_coatHeld)
            {
                return;
            }

            _coatHeld = false;
            if (Model is ICoatable coatable)
            {
                ShowCoat(coatable.Coat.Value);
            }
        }

        /// <summary>
        ///     Lets a binding with a pop prelude (<see cref="IBalloonPopPrelude" />) play it on the balloon just popped,
        ///     calling <paramref name="onDone" /> when the pop should show. False when none has one. Its collider goes
        ///     at once, so nothing hits a balloon already out of play.
        /// </summary>
        internal bool TryPlayPopPrelude(Action onDone)
        {
            foreach (var binding in _viewBindings)
            {
                if (binding is IBalloonPopPrelude prelude && prelude.TryPlayPopPrelude(onDone))
                {
                    DisableContact();
                    return true;
                }
            }

            return false;
        }

        /// <summary>Turns the collider off while the balloon's look stays on screen: it has left play, and nothing
        /// should hit it. Spawning turns it back on.</summary>
        internal void DisableContact()
        {
            if (_collider != null)
            {
                _collider.enabled = false;
            }
        }

        /// <summary>Swells the popped balloon to the pulse's peak and shrinks it away, then calls
        /// <paramref name="onDone"/> to hand it back to the pool. Its collider goes at once, so nothing hits it.</summary>
        public void PlayPopPulse(PopPulse pulse, Action onDone)
        {
            DisableContact();

            // A pop that never went through the balloon's own hit (a cheat, the stage tool) can leave a coat on.
            HideCoat();
            _wrap?.Hide();
            _itemService?.Unbind();
            transform.DOKill();
            DOTween.Sequence()
                .SetTarget(transform)
                .SetLink(gameObject)
                .Append(transform.DOScale(transform.localScale * pulse.PeakScale, pulse.SwellSeconds).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(Vector3.zero, pulse.ShrinkSeconds).SetEase(Ease.InQuad))
                .OnComplete(() => onDone());
        }

        /// <summary>Hides all visuals and disables the collider immediately, before the balloon returns to pool.</summary>
        public void Hide()
        {
            foreach (var r in _spriteLayerRenderers)
            {
                r.enabled = false;
            }

            if (_collider != null)
            {
                _collider.enabled = false;
            }

            HideCoat();
            _wrap?.Hide();
            _itemService?.Unbind();
        }

        public void Nudge(Vector3 direction, float distance, float duration)
        {
            if (direction.sqrMagnitude < 1e-8f)
            {
                return;
            }

            _motionTicker.AddImpulse(this, direction.normalized * distance, duration);
        }

        public void RegisterDisposeOnDespawn(IDisposable disposable)
        {
            _bindDisposables.Add(disposable);
        }

        public void SetHitVfxOverrides(HitVfxOverride[] overrides)
        {
            _hitVfxOverrides = overrides;
        }

        // parent lets the VFX ride a moving transform (e.g. level transition) instead of firing in place.
        // hitDirection is the shot's heading, for an override authored to fly along it; zero leaves it upright.
        public void PlayHitVfxForOutcome(HitOutcome outcome, Transform parent = null, Vector3 hitDirection = default)
        {
            var hitOverride = FindHitVfxOverride(outcome);
            if (hitOverride != null && hitOverride.Prefab != null)
            {
                Reparent(PlayHitEffect(hitOverride, hitDirection), parent);
                return;
            }

            // Pop falls back to a palette-colored default VFX.
            if (outcome != HitOutcome.Pop)
            {
                return;
            }

            var defaultPrefab = _balloonsConfig.DefaultPopVfxPrefab;
            if (defaultPrefab == null)
            {
                Log.Warn("BalloonView",
                    "PlayHitVfxForOutcome: DefaultPopVfxPrefab is null in IBalloonsConfiguration.",
                    this);
                return;
            }

            if (Model is not IHasColor modelColor || string.IsNullOrEmpty(modelColor.Color.Value))
            {
                return;
            }

            Reparent(
                _poolManager.PlayParticle(defaultPrefab, transform.position,
                    _palette.GetColor(modelColor.Color.Value)),
                parent);
        }

        // Deferred to the first spawn: the pool injects after Awake.
        private void ResolveSwayDriver()
        {
            if (_swayResolved)
            {
                return;
            }

            _swayResolved = true;
            var sway = _balloonsConfig?.IdleSway;
            if (_animator == null || _swayTicker == null || sway == null || sway.Source == null
                || _animator.runtimeAnimatorController != sway.Source)
            {
                return;
            }

            // The clips' own target, so the ticker turns exactly the child the Animator turned.
            _tickedSwayPivot = _animator.transform.Find(sway.PivotPath);
        }

        // A reused balloon starts its sway over, level and on the unstable loop, whatever tilt its last life
        // left on the pivot: so did its Animator, whose state and parameters reset each time it was enabled.
        private void StartIdleSway()
        {
            ResolveSwayDriver();

            var swayOn = true;
#if UNITY_ENABLE_CHECKS || CHEATS_IN_RELEASE
            swayOn = (BalloonParty.Cheats.CheatState.PerfOff & BalloonParty.Cheats.PerfOff.Animators) == 0;
#endif

            if (_tickedSwayPivot != null)
            {
                _animator.enabled = false;
                if (swayOn)
                {
                    _swayTicker.Begin(this);
                }
                else
                {
                    _swayTicker.End(this);
                }

                return;
            }

            // Re-enable in case this balloon was graduated into a float-away, which suspends the idle bob.
            if (_animator != null)
            {
                _animator.enabled = swayOn;
            }
        }

        private void EndTickedSway()
        {
            // By reference: on the way out of a destroyed hierarchy the pivot already compares equal to null.
            if (!ReferenceEquals(_tickedSwayPivot, null))
            {
                _swayTicker.End(this);
            }
        }

        private void SetSwayStable(bool stable)
        {
            if (_tickedSwayPivot != null)
            {
                _swayTicker.SetStable(this, stable);
                return;
            }

            _animator.SetBool(IsStableParam, stable);
        }

        private HitVfxOverride FindHitVfxOverride(HitOutcome outcome)
        {
            if (_hitVfxOverrides == null)
            {
                return null;
            }

            foreach (var o in _hitVfxOverrides)
            {
                if (o.AppliesTo.HasFlag(outcome))
                {
                    return o;
                }
            }

            return null;
        }

        private PoolableParticle PlayHitEffect(HitVfxOverride hitOverride, Vector3 hitDirection)
        {
            var prefab = hitOverride.Prefab;
            var rotation = hitOverride.AlongHit ? hitDirection.UpAlongXY() : Quaternion.identity;
            if (Model is IHasColor c && !string.IsNullOrEmpty(c.Color.Value))
            {
                return _poolManager.PlayParticle(prefab, transform.position, rotation,
                    _palette.GetColor(c.Color.Value));
            }

            return _poolManager.PlayParticle(prefab, transform.position, rotation);
        }

        // worldPositionStays keeps the spawn point; the effect detaches back to its pool on its own.
        private static void Reparent(PoolableParticle effect, Transform parent)
        {
            if (parent != null)
            {
                effect.transform.SetParent(parent, worldPositionStays: true);
            }
        }

        internal void ShowWrap(BalloonModelBase model, Vector2 travel)
        {
            if (!ReferenceEquals(Model, model))
            {
                return;
            }

            if (_wrap == null)
            {
                _wrap = LuckyWrapOverlay.Create(RotationPivot, _collider, _balloonsConfig.LuckyWrap,
                    _spriteLayerRenderers[0].sortingLayerID);
            }

            _wrap.Show(model.Wrap, travel);
            ApplyWrapSorting(model.SlotIndex.Value);
            ApplyWrapColor(model.GetColorId());
        }

        private void ApplySortingOrder(Vector2Int slotIndex)
        {
            var baseOrder = SortingHelper.SlotBaseSortingOrder(slotIndex, _config.SlotsSize, _baseSortingLayer);
            SortingHelper.ApplySortingOrder(_spriteLayerRenderers, baseOrder);
            ApplyItemDependentSorting(slotIndex);
        }

        // Renderers whose order depends on the hosted item's footprint: the above-item layer and the
        // paint drip on top of it. Re-run on slot moves (here) and on item add/remove (via
        // ItemDisplayService's footprint callback) — the item service owns the item's slot count.
        private void ApplyItemDependentSorting(Vector2Int slotIndex)
        {
            ApplyAboveItemSorting(slotIndex);
            ApplyFoamCoatSorting(slotIndex);
            ApplyWrapSorting(slotIndex);
            ApplyPaintDripSorting(slotIndex);
        }

        private void ApplyWrapSorting(Vector2Int slotIndex)
        {
            if (_wrap != null)
            {
                var baseOrder = SortingHelper.SlotBaseSortingOrder(slotIndex, _config.SlotsSize, _baseSortingLayer);
                _wrap.Sort(baseOrder + _spriteLayerRenderers.Length + 1, CoatOrder(slotIndex) - 1);
            }
        }

        // Orders the above-item renderers over the hosted item's top slot (or just above the body when
        // no item is present).
        private void ApplyAboveItemSorting(Vector2Int slotIndex)
        {
            if (_aboveItemRenderers == null || _aboveItemRenderers.Length == 0)
            {
                return;
            }

            var baseOrder = SortingHelper.SlotBaseSortingOrder(slotIndex, _config.SlotsSize, _baseSortingLayer);
            var itemCount = _itemService != null ? _itemService.ActiveItemSortingCount : 0;
            SortingHelper.ApplySortingOrder(_aboveItemRenderers, baseOrder + _spriteLayerRenderers.Length + 1 + itemCount);
        }

        // The paint drip sits above everything the balloon owns — body, hosted item, the above-item layer and
        // a foam coat — so the splash always reads on top. Placed programmatically (not wired into
        // _aboveItemRenderers) so a prefab without a drip overlay simply skips it.
        private void ApplyPaintDripSorting(Vector2Int slotIndex)
        {
            if (_paintDrip == null)
            {
                return;
            }

            _paintDrip.ApplySortingOrder(CoatOrder(slotIndex) + 1);
        }

        // The coat wraps the whole balloon, item included, so it sorts over everything the balloon owns, one below
        // the paint drip.
        private void ApplyFoamCoatSorting(Vector2Int slotIndex)
        {
            if (_foamCoat == null)
            {
                return;
            }

            _foamCoat.ApplySortingOrder(CoatOrder(slotIndex));
        }

        private int CoatOrder(Vector2Int slotIndex)
        {
            var baseOrder = SortingHelper.SlotBaseSortingOrder(slotIndex, _config.SlotsSize, _baseSortingLayer);
            var itemCount = _itemService != null ? _itemService.ActiveItemSortingCount : 0;
            var aboveCount = _aboveItemRenderers?.Length ?? 0;
            return baseOrder + _spriteLayerRenderers.Length + itemCount + aboveCount + 3;
        }

        // A coat that drops while it shows was taken off by a hit, so it puffs away; bind, pop and despawn hide it
        // outright (HideCoat).
        private void ShowCoat(int layers)
        {
            if (layers <= 0)
            {
                if (_foamCoat != null)
                {
                    _foamCoat.PuffAndHide();
                }

                return;
            }

            if (_coatHeld)
            {
                return;
            }

            if (_foamCoat == null)
            {
                _foamCoat = FoamCoatOverlay.Create(transform, _bodyRenderer, _balloonsConfig.RipeBubble);
                ApplyFoamCoatSorting(Model.SlotIndex.Value);
            }

            _foamCoat.Show();
        }

        // An explicit check, not ?.: the overlay is a UnityEngine.Object, and ?. would skip Unity's destroyed check.
        private void HideCoat()
        {
            if (_foamCoat != null)
            {
                _foamCoat.Hide();
            }
        }

        // Rainbow mode replaces the normal per-colour tint with the banded material — the tint would
        // otherwise multiply into the shader's band colour (see RainbowBalloon.shader).
        private void ApplyColorMode(string colorId)
        {
            ApplyWrapColor(colorId);
            if (_palette.IsRainbow(colorId))
            {
                SetBodyMaterial(_balloonsConfig.RainbowMaterial);
                PushRainbowTimeOffset();

                foreach (var renderer in _colorableRenderers)
                {
                    renderer.SetColor(Color.white);
                }

                return;
            }

            SetBodyMaterial(_originalBodyMaterial);

            if (string.IsNullOrEmpty(colorId))
            {
                return;
            }

            var color = _palette.GetColor(colorId);
            foreach (var renderer in _colorableRenderers)
            {
                renderer.SetColor(color);
            }
        }

        private void ApplyWrapColor(string colorId)
        {
            if (_wrap != null)
            {
                _wrap.Tint(string.IsNullOrEmpty(colorId) || _palette.IsRainbow(colorId)
                    ? Color.white : _palette.GetColor(colorId));
            }
        }

        // The rainbow band colours + count are GLOBAL (set once per level by LevelDifficultyResolver), so
        // a paint-converted balloon only needs its own per-instance phase — a random _TimeOffset so its
        // bands don't scroll in lockstep with other rainbows. This is the only property still per-renderer.
        private void PushRainbowTimeOffset()
        {
            if (_bodyRenderer == null)
            {
                return;
            }

            _rainbowBlock ??= new MaterialPropertyBlock();

            _bodyRenderer.GetPropertyBlock(_rainbowBlock);
            _rainbowBlock.SetFloat(TimeOffsetId, UnityEngine.Random.Range(0f, 100f));
            _bodyRenderer.SetPropertyBlock(_rainbowBlock);
        }

        private void SetBodyMaterial(Material material)
        {
            if (_bodyRenderer != null && material != null)
            {
                _bodyRenderer.sharedMaterial = material;
            }
        }
    }
}
