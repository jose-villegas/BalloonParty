using UnityEngine;
using UnityEngine.UI;

namespace BalloonParty.UI.ClothRibbon
{
    /// <summary>
    ///     Draws a <see cref="RibbonCloth" />'s ribbon: its three rows of points as a strip, notched at both ends,
    ///     seen from whichever side faces the screen. It feeds <c>BalloonParty/Sprite/CelRibbon</c> what
    ///     <c>RibbonGraphic</c> does (how far each fold turns, the row, and a copy of the strip for the drop shadow,
    ///     which carries in place of the turn how far each point is from the nearer end, in halves of the shadow's
    ///     own height, and in its row whether it is on the middle, for the shader to soften its edges; the copy can
    ///     reach past the ribbon, <c>_shadowSpread</c>), and which side of the ribbon's middle the row is on,
    ///     the turn read from the cloth's normal, or only one of the two (<see cref="ClothRibbonPart" />). The cloth
    ///     is simulated in this graphic's own local space, so a graphic drawing the same cloth's shadow sits where
    ///     this one does.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ClothRibbonGraphic : MaskableGraphic
    {
        private const int Rows = 3;

        [Tooltip("How strongly a fold's sideways lean shades it: the cloth's normal leans little for a deep fold.")]
        [SerializeField] [Min(0f)] private float _foldShading = 2.5f;

        [Tooltip("As a raycast target, how far past its long edges the ribbon still takes a tap, in canvas units. " +
                 "The rect must cover wherever the ribbon goes: the raycaster tests that first.")]
        [SerializeField] [Min(0f)] private float _tapMargin = 4f;

        [Tooltip("The ribbon with its shadow under it, the ribbon alone, or the shadow alone.")]
        [SerializeField] private ClothRibbonPart _part = ClothRibbonPart.RibbonAndShadow;

        [Tooltip("How far the shadow reaches past the ribbon's edges and ends, in halves of the ribbon's height, for " +
                 "a soft shadow (the material's Softness) to fade out past the ribbon as a blurred one does.")]
        [SerializeField] [Min(0f)] private float _shadowSpread;

        private RibbonCloth _cloth;
        private float[] _fromEnd = System.Array.Empty<float>();
        private float[] _span = System.Array.Empty<float>();

        public override bool Raycast(Vector2 sp, Camera eventCamera)
        {
            return _cloth != null
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, sp, eventCamera, out var local)
                && Covers(_cloth, local, _tapMargin)
                && base.Raycast(sp, eventCamera);
        }

        internal void Draw(RibbonCloth cloth)
        {
            _cloth = cloth;
            SetVerticesDirty();
        }

        /// <summary>
        ///     Whether <paramref name="point" />, in the cloth's space, lies on the ribbon as it hangs now, or within
        ///     <paramref name="margin" /> of its long edges.
        /// </summary>
        internal static bool Covers(RibbonCloth cloth, Vector2 point, float margin)
        {
            for (var column = 0; column < cloth.Columns - 1; column++)
            {
                Edges(cloth, column, margin, out var topA, out var bottomA);
                Edges(cloth, column + 1, margin, out var topB, out var bottomB);
                if (InTriangle(point, topA, topB, bottomB) || InTriangle(point, topA, bottomB, bottomA))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     The shading's turn for a fold with unit normal <paramref name="normal" />: its lean to the right as seen
        ///     from the side facing the screen, scaled by <paramref name="gain" /> and kept to -1..1.
        /// </summary>
        internal static float Turn(Vector3 normal, float gain)
        {
            var seen = normal.z < 0f ? -normal : normal;
            return Mathf.Clamp(seen.x * gain, -1f, 1f);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_cloth == null)
            {
                return;
            }

            // The shadow's copy first, so it draws under the ribbon; BalloonParty/Sprite/CelRibbon moves it.
            if (_part != ClothRibbonPart.Ribbon)
            {
                AddStrip(vh, true);
            }

            if (_part != ClothRibbonPart.Shadow)
            {
                AddStrip(vh, false);
            }
        }

        // A column's two edge points, flat on the screen, each pushed out across the ribbon by the margin.
        private static void Edges(RibbonCloth cloth, int column, float margin, out Vector2 top, out Vector2 bottom)
        {
            top = cloth.ClothPoint(column, 0);
            bottom = cloth.ClothPoint(column, Rows - 1);
            var across = (bottom - top).normalized * margin;
            top -= across;
            bottom += across;
        }

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            var ab = Cross(a, b, p);
            var bc = Cross(b, c, p);
            var ca = Cross(c, a, p);
            return (ab >= 0f && bc >= 0f && ca >= 0f) || (ab <= 0f && bc <= 0f && ca <= 0f);
        }

        // A point of the shadow's copy: the ribbon's, its edges pushed out from the middle and its ends along the
        // ribbon by the spread.
        private Vector3 ShadowPoint(int column, int row, int columns)
        {
            var middle = _cloth.ClothPoint(column, 1);
            var point = middle + (_cloth.ClothPoint(column, row) - middle) * (1f + _shadowSpread);
            return point + (Vector3)EndPush(column, columns);
        }

        // How far an end column of the shadow is pushed out past the ribbon's end: along the ribbon as drawn (the
        // cloth swings in depth), over two segments, since at a notched end the middle's last one is the notch.
        private Vector2 EndPush(int column, int columns)
        {
            if (column != 0 && column != columns - 1)
            {
                return Vector2.zero;
            }

            var inward = column == 0 ? Mathf.Min(2, columns - 1) : Mathf.Max(columns - 3, 0);
            var outward = ((Vector2)_cloth.ClothPoint(column, 1) - (Vector2)_cloth.ClothPoint(inward, 1)).normalized;
            return outward * (_shadowSpread * _cloth.Height * 0.5f);
        }

        // Each column's distance from the shadow's nearer end, in halves of the shadow's height, as drawn: a ribbon
        // swung edge-on is short on screen, and its shadow's ends fade over what is left of it. The lesser of the
        // distance along the ribbon and that across the shadow's span on screen, so where an end folds back over
        // the ribbon the fold, now the shadow's end, fades out too.
        private void MeasureFromEnds(int columns)
        {
            if (_fromEnd.Length != columns)
            {
                _fromEnd = new float[columns];
                _span = new float[columns];
            }

            var last = columns - 1;
            var axis = (Vector2)_cloth.ClothPoint(last, 1) + EndPush(last, columns) -
                ((Vector2)_cloth.ClothPoint(0, 1) + EndPush(0, columns));
            axis = axis.sqrMagnitude > 1e-6f ? axis.normalized : Vector2.right;
            var along = 0f;
            var low = float.MaxValue;
            var high = float.MinValue;
            for (var column = 0; column < columns; column++)
            {
                if (column > 0)
                {
                    along += Vector2.Distance(_cloth.ClothPoint(column - 1, 1), _cloth.ClothPoint(column, 1));
                }

                _fromEnd[column] = along;
                _span[column] = Vector2.Dot((Vector2)_cloth.ClothPoint(column, 1) + EndPush(column, columns), axis);
                low = Mathf.Min(low, _span[column]);
                high = Mathf.Max(high, _span[column]);
            }

            var halfHeight = Mathf.Max(_cloth.Height * 0.5f, 1e-3f);
            // The end columns are pushed out past the ribbon's ends by the spread, so they are the shadow's ends.
            var past = _shadowSpread * halfHeight;
            for (var column = 0; column < columns; column++)
            {
                var alongEnd = column == 0 || column == last
                    ? 0f
                    : Mathf.Min(_fromEnd[column], along - _fromEnd[column]) + past;
                var spanEnd = Mathf.Min(_span[column] - low, high - _span[column]);
                _fromEnd[column] = Mathf.Min(alongEnd, spanEnd) / (halfHeight + past);
            }
        }

        private static float Cross(Vector2 a, Vector2 b, Vector2 p)
        {
            return (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
        }

        private void AddStrip(VertexHelper vh, bool shadow)
        {
            var columns = _cloth.Columns;
            var first = vh.currentVertCount;
            Color32 tint = color;
            if (shadow)
            {
                MeasureFromEnds(columns);
            }

            for (var column = 0; column < columns; column++)
            {
                var turn = shadow ? _fromEnd[column] : Turn(_cloth.Normal((float)column / (columns - 1)), _foldShading);
                for (var row = 0; row < Rows; row++)
                {
                    var point = shadow ? ShadowPoint(column, row, columns) : _cloth.ClothPoint(column, row);
                    var shading = shadow ? row == 1 ? -2f : -1f : row == 1 ? 1f : 0f;
                    vh.AddVert(new Vector3(point.x, point.y, 0f), tint, new Vector4(turn, shading, 1f - row, 0f));
                }
            }

            for (var column = 0; column < columns - 1; column++)
            {
                var a = first + column * Rows;
                var b = a + Rows;
                vh.AddTriangle(a, b, b + 1);
                vh.AddTriangle(a, b + 1, a + 1);
                vh.AddTriangle(a + 1, b + 1, b + 2);
                vh.AddTriangle(a + 1, b + 2, a + 2);
            }
        }
    }
}
