using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BalloonParty.UI
{
    /// <summary>
    ///     Settles a vertical <see cref="ScrollRect" />'s list with a row across the middle of its viewport, as a
    ///     carousel does: once a drag lets go and the list slows below <c>_settleSpeed</c>, the nearest row eases to
    ///     the middle. The rows are the content's active children; the content is anchored to the viewport's top with
    ///     its pivot there, and padded so its first and last rows can reach the middle (half the viewport less half a
    ///     row, top and bottom).
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    public class CarouselSnap : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        [SerializeField] private ScrollRect _scroll;

        [Tooltip("Below this speed, in canvas units a second, a list let go of eases to its nearest row.")]
        [SerializeField] private float _settleSpeed = 120f;

        [Tooltip("How long the nearest row takes to ease to the middle, in unscaled seconds.")]
        [SerializeField] private float _settleSeconds = 0.2f;

        private readonly List<float> _rowCentres = new();

        private Tween _settle;
        private bool _released;

        private float ViewportHeight => _scroll.viewport.rect.height;

        private void LateUpdate()
        {
            if (!_released || Mathf.Abs(_scroll.velocity.y) > _settleSpeed)
            {
                return;
            }

            _released = false;
            var centres = RowCentres();
            var nearest = Nearest(centres, _scroll.content.anchoredPosition.y, ViewportHeight);
            if (nearest < 0)
            {
                return;
            }

            var target = OffsetFor(centres[nearest], ViewportHeight, _scroll.content.rect.height);
            _scroll.StopMovement();
            _settle = _scroll.content.DOAnchorPosY(target, _settleSeconds).SetEase(Ease.OutCubic).SetUpdate(true)
                .SetLink(gameObject);
        }

        private void OnDisable()
        {
            _released = false;
            _settle?.Kill();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _released = false;
            _settle?.Kill();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _released = true;
        }

        /// <summary>Puts the row at once across the middle, as the list opens with the chosen row there.</summary>
        internal void Centre(int row)
        {
            _settle?.Kill();
            _released = false;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);
            var centres = RowCentres();
            if (centres.Count == 0)
            {
                return;
            }

            var position = _scroll.content.anchoredPosition;
            position.y = OffsetFor(centres[Mathf.Clamp(row, 0, centres.Count - 1)], ViewportHeight,
                _scroll.content.rect.height);
            _scroll.content.anchoredPosition = position;
            _scroll.StopMovement();
        }

        /// <summary>
        ///     How far the content is scrolled up to put a row's centre across the viewport's middle, within the
        ///     scroll's ends. A row's centre is measured down from the content's top, so it is zero or less.
        /// </summary>
        internal static float OffsetFor(float rowCentre, float viewportHeight, float contentHeight)
        {
            return Mathf.Clamp(-rowCentre - viewportHeight * 0.5f, 0f, Mathf.Max(0f, contentHeight - viewportHeight));
        }

        /// <summary>The row whose centre is nearest the viewport's middle at this scroll; -1 when there are none.</summary>
        internal static int Nearest(IReadOnlyList<float> rowCentres, float offset, float viewportHeight)
        {
            var nearest = -1;
            var nearestDistance = float.MaxValue;
            for (var i = 0; i < rowCentres.Count; i++)
            {
                var distance = Mathf.Abs(rowCentres[i] + offset + viewportHeight * 0.5f);
                if (distance < nearestDistance)
                {
                    nearest = i;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        // Each active row's centre, down from the content's top (its pivot).
        private List<float> RowCentres()
        {
            _rowCentres.Clear();
            foreach (Transform child in _scroll.content)
            {
                if (child.gameObject.activeSelf && child is RectTransform row)
                {
                    _rowCentres.Add(row.localPosition.y + (0.5f - row.pivot.y) * row.rect.height);
                }
            }

            return _rowCentres;
        }
    }
}
