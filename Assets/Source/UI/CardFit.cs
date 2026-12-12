using UnityEngine;

namespace BalloonParty.UI
{
    /// <summary>
    ///     Shrinks a pop-up's card to fit the screen. It sits between the pop-up and its card, stretched over the
    ///     pop-up, and scales itself so that the card, with whatever reaches past its edges (the title plaque, the
    ///     shadow), stays inside its own rect less a margin: a card authored for a 9:16 screen fits a 16:9 one and
    ///     the shorter area a phone leaves around a camera cutout. It never grows the card. The card is measured in
    ///     its own space, so the card can animate its own scale (the game-over screen's entrance) on top.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    internal sealed class CardFit : MonoBehaviour
    {
        [Tooltip("The card this fits. A child of this object.")]
        [SerializeField] private RectTransform _card;

        [Tooltip("The room kept clear between the card and the screen's edges, sideways and up and down, in " +
                 "canvas units.")]
        [SerializeField] private Vector2 _margin = new(0f, 6f);

        private readonly Vector3[] _corners = new Vector3[4];
        private Vector2 _fittedCard;
        private Vector2 _fittedArea;

        private void OnEnable()
        {
            _fittedCard = _fittedArea = Vector2.zero;
            Canvas.willRenderCanvases += Fit;
        }

        private void OnDisable()
        {
            Canvas.willRenderCanvases -= Fit;
        }

        // After the canvases' layout, so the card's height is this frame's (a language change resizes it); only
        // when the card or the screen changed size.
        internal void Fit()
        {
            if (_card == null)
            {
                return;
            }

            var area = ((RectTransform)transform).rect;
            var cardSize = _card.rect.size;
            if (cardSize == _fittedCard && area.size == _fittedArea)
            {
                return;
            }

            _fittedCard = cardSize;
            _fittedArea = area.size;
            var scale = FitScale(CardBounds(), area, _margin);
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>
        ///     The scale, at most 1, that keeps <paramref name="bounds" /> inside <paramref name="area" /> less
        ///     <paramref name="margin" /> on each side, scaling about the area's origin.
        /// </summary>
        internal static float FitScale(Rect bounds, Rect area, Vector2 margin)
        {
            var scale = 1f;
            scale = Mathf.Min(scale, Room(area.xMax - margin.x, bounds.xMax));
            scale = Mathf.Min(scale, Room(-area.xMin - margin.x, -bounds.xMin));
            scale = Mathf.Min(scale, Room(area.yMax - margin.y, bounds.yMax));
            scale = Mathf.Min(scale, Room(-area.yMin - margin.y, -bounds.yMin));
            return scale;
        }

        // How far an extent can be scaled before it passes the room on its side.
        private static float Room(float room, float extent)
        {
            return extent > 0f ? Mathf.Max(room, 0f) / extent : 1f;
        }

        // The card and its children's rects in this object's space, the card's own scale left out.
        private Rect CardBounds()
        {
            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            Include(_card, ref min, ref max);
            foreach (Transform child in _card)
            {
                if (child.gameObject.activeSelf)
                {
                    Include((RectTransform)child, ref min, ref max);
                }
            }

            Vector2 offset = _card.localPosition;
            return Rect.MinMaxRect(min.x + offset.x, min.y + offset.y, max.x + offset.x, max.y + offset.y);
        }

        private void Include(RectTransform rect, ref Vector2 min, ref Vector2 max)
        {
            rect.GetWorldCorners(_corners);
            foreach (var corner in _corners)
            {
                Vector2 local = _card.InverseTransformPoint(corner);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
        }
    }
}
