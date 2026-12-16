using System;
using BalloonParty.Configuration;
using BalloonParty.Display;
using BalloonParty.Shared;
using BalloonParty.Shared.Extensions;
using DG.Tweening;
using UnityEngine;
using BalloonParty.Configuration.Cinematics;

namespace BalloonParty.Game.Cinematics
{
    /// <summary>
    ///     The shared cinematic camera driver — all tweens run on the unscaled clock since segments warp Time.timeScale.
    /// </summary>
    internal class CinematicCameraRig : IDisposable
    {
        private const float FrustumPadding = 0.1f;

        private readonly Camera _camera;
        private readonly OrthogonalSizeCameraController _orthoController;

        private float _capturedOrthoSize;
        private Vector3 _basePosition;
        private bool _hasBaseState;
        private Tween _tween;

        public bool HasCamera => _camera != null;

        // The size that fits the screen as it is now, not as it was when a cinematic began: a foldable can open since.
        private float BaseOrthoSize => _orthoController != null ? _orthoController.FitSize : _capturedOrthoSize;

        public CinematicCameraRig(CinematicCameraView view, OrthogonalSizeCameraController orthoController)
        {
            _camera = view != null ? view.Camera : null;
            _orthoController = orthoController;
        }

        // An unscaled tween mid-flight at scope disposal (scene unload during a cinematic) would
        // otherwise outlive the camera and fire on its destroyed transform.
        public void Dispose()
        {
            KillTween();
        }

        public void PreparePanIn(CameraRigCinematicSettings segment)
        {
            if (_hasBaseState)
            {
                Restore();
            }

            KillTween();
            EnableOrtho(false);
            CaptureBaseState();

            if (_camera != null)
            {
                _tween = DOTween.To(
                        () => _camera.orthographicSize,
                        x => _camera.orthographicSize = x,
                        BaseOrthoSize - segment.ZoomAmount,
                        segment.TimeScaleCurve.Duration())
                    .SetEase(Ease.OutQuad)
                    .OnUnscaledClock();
            }
        }

        public void PrepareRestore(float duration)
        {
            if (_camera == null)
            {
                return;
            }

            var moveTween = _camera.transform.DOMove(_basePosition, duration)
                .SetEase(Ease.InOutQuad)
                .OnUnscaledClock();

            var sizeTween = DOTween.To(
                    () => _camera.orthographicSize,
                    x => _camera.orthographicSize = x,
                    BaseOrthoSize,
                    duration)
                .SetEase(Ease.InOutQuad)
                .OnUnscaledClock();

            _tween = DOTween.Sequence().OnUnscaledClock().Join(moveTween).Join(sizeTween);
        }

        /// <summary>
        ///     Standalone tweened return to base framing, owning its own completion unlike <see cref="PrepareRestore" />.
        /// </summary>
        public void RestoreTweened(float duration)
        {
            // No captured base state means nothing to un-zoom to — just leave the controller enabled.
            if (_camera == null || !_hasBaseState)
            {
                EnableOrtho(true);
                return;
            }

            KillTween();
            PrepareRestore(duration);
            _tween.OnComplete(() =>
            {
                Restore();
                _tween = null;
            });
        }

        /// <summary>
        ///     Box-in-box follow: moves the camera (inner box = frustum) toward <paramref name="target"/> while
        ///     keeping the frustum fully inside the outer bounds (walls + offset). Returns the clamped position.
        ///     When the inner box grows (zoom out), freedom to move shrinks; at full base size it may be locked.
        /// </summary>
        public Vector3 FollowClamped(Vector3 target, Rect outerBounds)
        {
            if (_camera == null)
            {
                return target;
            }

            var halfH = _camera.orthographicSize;
            var halfW = halfH * _camera.aspect;

            // Available slide room: outer - inner on each axis.
            var minX = outerBounds.xMin + halfW;
            var maxX = outerBounds.xMax - halfW;
            var minY = outerBounds.yMin + halfH;
            var maxY = outerBounds.yMax - halfH;

            var pos = target;
            pos.x = minX < maxX ? Mathf.Clamp(pos.x, minX, maxX) : (minX + maxX) * 0.5f;
            pos.y = minY < maxY ? Mathf.Clamp(pos.y, minY, maxY) : (minY + maxY) * 0.5f;
            pos.z = _basePosition.z;
            return pos;
        }

        /// <summary>
        ///     Curve-driven restore using the box-in-box model. The curve's X = real seconds, Y = blend factor
        ///     (0 = follows target clamped to outer bounds, 1 = original framing). The ortho size interpolates
        ///     from current toward base, progressively shrinking the inner box's freedom until it snaps home.
        /// </summary>
        public void RestoreCurveDriven(
            AnimationCurve zoomCurve,
            Func<Vector3> followTarget,
            float followSpeed,
            Rect outerBounds)
        {
            if (_camera == null || !_hasBaseState)
            {
                EnableOrtho(true);
                return;
            }

            KillTween();

            var duration = zoomCurve.Duration();
            var startSize = _camera.orthographicSize;
            var elapsed = 0f;

            _tween = DOTween.To(
                    () => elapsed,
                    x =>
                    {
                        elapsed = x;
                        var dt = UnscaledClock.DeltaTime;
                        var t = zoomCurve.Evaluate(x);

                        _camera.orthographicSize = Mathf.LerpUnclamped(startSize, BaseOrthoSize, t);

                        // Desired position: follow target clamped to outer bounds, blended toward base.
                        var target = followTarget();
                        target.z = _basePosition.z;
                        var clamped = FollowClamped(target, outerBounds);
                        var desired = Vector3.LerpUnclamped(clamped, _basePosition, t);

                        // Smooth toward desired — never jump, even at bounds corners.
                        _camera.transform.position = Vector3.Lerp(
                            _camera.transform.position, desired, followSpeed * dt);
                    },
                    duration,
                    duration)
                .SetEase(Ease.Linear)
                .OnUnscaledClock()
                .OnComplete(() =>
                {
                    Restore();
                    _tween = null;
                });
        }

        /// <summary>
        ///     Pans toward the focus, keeping it in frustum; a single-point focus is hard-clamped after easing, a spread before.
        /// </summary>
        public void Frame(ICinematicFocus focus, CameraRigCinematicSettings segment, float dt)
        {
            if (_camera == null || !focus.TryGetFocus(out var center, out var min, out var max))
            {
                return;
            }

            var panTarget = Vector3.Lerp(_basePosition, center, segment.PanWeight);
            panTarget.z = _basePosition.z;

            var halfH = _camera.orthographicSize;
            var halfW = halfH * _camera.aspect;
            var isSpread = (max - min).sqrMagnitude > Mathf.Epsilon;

            if (isSpread)
            {
                panTarget.x = VectorMathExtensions.ClampToWindow(panTarget.x, min.x, max.x, halfW, FrustumPadding, center.x);
                panTarget.y = VectorMathExtensions.ClampToWindow(panTarget.y, min.y, max.y, halfH, FrustumPadding, center.y);
                _camera.transform.position = Vector3.Lerp(_camera.transform.position, panTarget, segment.FollowSpeed * dt);
                return;
            }

            var camPos = Vector3.Lerp(_camera.transform.position, panTarget, segment.FollowSpeed * dt);
            camPos.x = VectorMathExtensions.ClampToWindow(camPos.x, min.x, max.x, halfW, FrustumPadding, center.x);
            camPos.y = VectorMathExtensions.ClampToWindow(camPos.y, min.y, max.y, halfH, FrustumPadding, center.y);
            _camera.transform.position = camPos;
        }

        public void Restore()
        {
            if (_camera != null)
            {
                _camera.transform.position = _basePosition;
                _camera.orthographicSize = BaseOrthoSize;
            }

            EnableOrtho(true);
        }

        public void KillTween()
        {
            LifecycleHelper.KillAndClear(ref _tween);
        }

        public void EnableOrtho(bool enabled)
        {
            if (_orthoController != null)
            {
                _orthoController.enabled = enabled;
            }
        }

        private void CaptureBaseState()
        {
            if (_camera != null)
            {
                _capturedOrthoSize = _camera.orthographicSize;
                _basePosition = _camera.transform.position;
                _hasBaseState = true;
            }
        }
    }
}
