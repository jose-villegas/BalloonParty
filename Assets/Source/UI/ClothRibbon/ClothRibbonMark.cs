using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonParty.UI.ClothRibbon
{
    /// <summary>
    ///     The ad mark's pill and play triangle at the end of a ribbon's line, on both faces of the cloth, as
    ///     <see cref="ClothRibbonWriting" /> writes the line: it rides the folds and shows on the face turned to the
    ///     screen. The writing measures it (<see cref="Lay" />), writes its word over it, and places this graphic
    ///     before its texts, in the cloth's space. Its edges fade out over <c>_feather</c>, since a canvas's own
    ///     shapes are not smoothed.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ClothRibbonMark : MaskableGraphic
    {
        private const int CapColumns = 7;
        private const int BodyColumns = 10;
        private const int Rows = 4;

        [Tooltip("The play triangle's colour; the graphic's own colour is the pill's.")]
        [SerializeField] private Color _playColor = Color.white;

        [Tooltip("The pill's height as a share of the ribbon's.")]
        [SerializeField] [Range(0.1f, 1f)] private float _height = 0.72f;

        [Tooltip("Room between the line and the pill, in canvas units.")]
        [SerializeField] [Min(0f)] private float _gap = 5f;

        [Tooltip("Room inside the pill left and right of what it holds, in canvas units.")]
        [SerializeField] [Min(0f)] private float _padding = 4.5f;

        [Tooltip("The play triangle's width and height, in canvas units.")]
        [SerializeField] private Vector2 _play = new(5.5f, 6.5f);

        [Tooltip("Room between the play triangle and the word, in canvas units.")]
        [SerializeField] [Min(0f)] private float _playGap = 2.5f;

        [Tooltip("How far the edges take to fade out, in canvas units.")]
        [SerializeField] [Min(0.01f)] private float _feather = 0.35f;

        // The pill laid out flat: each column's place along the line and half its height there.
        private readonly List<Vector2> _columns = new();

        private RibbonCloth _cloth;
        private float _length;
        private float _ribbonHeight;
        private float _fade;
        private float _playLeft;
        private float _scale = 1f;

        /// <summary>Room the line leaves before the mark's word: the gap, the pill's end and the play triangle.</summary>
        internal float Lead => _gap + _padding + _play.x + _playGap;

        /// <summary>Room after the word: the pill's other end.</summary>
        internal float Trail => _padding;

        /// <summary>
        ///     Lays the pill out flat around a word from <paramref name="left" /> to <paramref name="right" /> of the
        ///     line's middle, on a ribbon <paramref name="height" /> tall, drawn at
        ///     <paramref name="scale" /> of its size, as the line is written.
        /// </summary>
        internal void Lay(float left, float right, float height, float scale)
        {
            _ribbonHeight = height;
            _scale = scale;
            _playLeft = left - (_playGap + _play.x) * scale;
            _columns.Clear();
            var start = _playLeft - _padding * scale;
            var end = right + Trail * scale;
            var radius = height * _height * 0.5f * scale;
            for (var i = 0; i < CapColumns; i++)
            {
                var angle = Mathf.PI * 0.5f * i / CapColumns;
                _columns.Add(new Vector2(start + radius * (1f - Mathf.Cos(angle)), radius * Mathf.Sin(angle)));
            }

            for (var i = 0; i <= BodyColumns; i++)
            {
                _columns.Add(new Vector2(Mathf.Lerp(start + radius, end - radius, (float)i / BodyColumns), radius));
            }

            for (var i = CapColumns - 1; i >= 0; i--)
            {
                _columns.Add(new Vector2(end - (_columns[i].x - start), _columns[i].y));
            }
        }

        /// <summary>Carries the mark on <paramref name="cloth" /> as it is now.</summary>
        internal void Bend(RibbonCloth cloth, float length, float fade)
        {
            _cloth = cloth;
            _length = length;
            _fade = fade;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_cloth == null || _columns.Count == 0)
            {
                return;
            }

            foreach (var back in new[] { false, true })
            {
                AddPill(vh, back);
                AddPlay(vh, back);
            }
        }

        private void AddPill(VertexHelper vh, bool back)
        {
            var first = vh.currentVertCount;
            foreach (var column in _columns)
            {
                AddPoint(vh, new Vector2(column.x, column.y + _feather), color, 0f, back);
                AddPoint(vh, column, color, 1f, back);
                AddPoint(vh, new Vector2(column.x, -column.y), color, 1f, back);
                AddPoint(vh, new Vector2(column.x, -column.y - _feather), color, 0f, back);
            }

            for (var column = 0; column < _columns.Count - 1; column++)
            {
                for (var row = 0; row < Rows - 1; row++)
                {
                    var a = first + column * Rows + row;
                    vh.AddTriangle(a, a + Rows, a + Rows + 1);
                    vh.AddTriangle(a, a + Rows + 1, a + 1);
                }
            }
        }

        // The triangle, and the same one grown by the feather and faded out around it.
        private void AddPlay(VertexHelper vh, bool back)
        {
            var first = vh.currentVertCount;
            var half = _play.y * 0.5f * _scale;
            var tip = _playLeft + _play.x * _scale;
            AddPoint(vh, new Vector2(_playLeft, half), _playColor, 1f, back);
            AddPoint(vh, new Vector2(tip, 0f), _playColor, 1f, back);
            AddPoint(vh, new Vector2(_playLeft, -half), _playColor, 1f, back);
            AddPoint(vh, new Vector2(_playLeft - _feather, half + _feather * 2f), _playColor, 0f, back);
            AddPoint(vh, new Vector2(tip + _feather * 2f, 0f), _playColor, 0f, back);
            AddPoint(vh, new Vector2(_playLeft - _feather, -half - _feather * 2f), _playColor, 0f, back);
            vh.AddTriangle(first, first + 1, first + 2);
            for (var i = 0; i < 3; i++)
            {
                var next = (i + 1) % 3;
                vh.AddTriangle(first + i, first + i + 3, first + next + 3);
                vh.AddTriangle(first + i, first + next + 3, first + next);
            }
        }

        private void AddPoint(VertexHelper vh, Vector2 flat, Color tint, float alpha, bool back)
        {
            var along = ClothRibbonWriting.AlongFor(flat.x, _length, back);
            var point = _cloth.Surface(along, flat.y / (_ribbonHeight * 0.5f));
            tint.a *= alpha * ClothRibbonWriting.ShownFor(_cloth.Facing(along), back, _fade);
            vh.AddVert(new Vector3(point.x, point.y, 0f), tint, Vector2.zero);
        }
    }
}
