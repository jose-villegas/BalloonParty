using System;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace BalloonParty.UI.ClothRibbon
{
    /// <summary>
    ///     Writes a line on both faces of a <see cref="RibbonCloth" />'s ribbon, each glyph corner carried on the cloth
    ///     where it sits, so the writing rides the folds. The back face's copy is laid along the ribbon mirrored: seen
    ///     from behind, once the ribbon has swung round, it reads the right way. Each glyph shows on the face turned to
    ///     the screen where it sits and fades out as that part of the ribbon turns edge on. Both texts are laid out flat
    ///     first (<see cref="Layout" />), centred on this object; the cloth is simulated in their local space. The line
    ///     can start with an icon, a TextMeshPro sprite, and end in an ad mark (<see cref="ClothRibbonMark" />), whose
    ///     word is written with it. The line is written as it is given, never read as tags: it can be a player's name.
    /// </summary>
    public class ClothRibbonWriting : MonoBehaviour
    {
        private const string Ellipsis = "...";

        [SerializeField] private TMP_Text _front;

        [Tooltip("The same line as the front, written on the ribbon's back.")]
        [SerializeField] private TMP_Text _back;

        [Tooltip("Room left and right of the writing, inside the notches, in canvas units.")]
        [SerializeField] [Min(0f)] private float _padding = 6f;

        [Tooltip("How far a face must turn toward the screen before its writing shows in full, as the share of its " +
                 "normal pointing out of the screen.")]
        [SerializeField] [Range(0.01f, 1f)] private float _fade = 0.25f;

        [Tooltip("The ad mark the line can end in. Optional: a ribbon without one never carries it.")]
        [SerializeField] private ClothRibbonMark _mark;

        [Tooltip("The mark's word: its colour, and its size as a share of the line's.")]
        [SerializeField] private Color _markInk = Color.white;

        [SerializeField] [Range(0.1f, 1f)] private float _markSize = 0.72f;

        [Tooltip("Room between the icon a line starts with and the line, in canvas units.")]
        [SerializeField] [Min(0f)] private float _iconGap = 1.5f;

        [Tooltip("A line too long for its ribbon is written smaller, down to this share of its size; one still too " +
                 "long is cut short.")]
        [SerializeField] [Range(0.1f, 1f)] private float _smallest = 0.1f;

        private readonly Face _frontFace = new(false);
        private readonly Face _backFace = new(true);

        private float _length;
        private float _height;
        private string _line;
        private string _shown;
        private string _ad = string.Empty;
        private string _icon = string.Empty;
        private float _scale = 1f;

        /// <summary>The ad mark this ribbon can carry, if any.</summary>
        internal ClothRibbonMark Mark => _mark;

        /// <summary>
        ///     The line written on both faces, ending in the ad mark with <paramref name="ad" /> as its word when one
        ///     is given, and starting with <paramref name="icon" />, a sprite's whole tag, when one is; laid out again
        ///     at the next <see cref="Layout" />.
        /// </summary>
        internal void Write(string line, string ad = null, string icon = null)
        {
            _line = line;
            _shown = line;
            _icon = icon ?? string.Empty;
            _ad = _mark != null && ad != null ? ad : string.Empty;
            if (_mark != null)
            {
                _mark.gameObject.SetActive(_ad.Length > 0);
            }

            Compose(1f);
        }

        /// <summary>
        ///     Lays both copies of the line out flat on a ribbon <paramref name="height" /> tall and returns the length
        ///     the ribbon needs to carry it. A line that would need more than <paramref name="longest" /> is written
        ///     smaller, so the ribbon is that long, and past <c>_smallest</c> cut short.
        /// </summary>
        internal float Layout(float height, float longest = float.PositiveInfinity)
        {
            _height = height;
            var ends = 2f * _padding + height;
            _shown = _line;
            Compose(1f);
            var written = MeasureLine();
            var room = Mathf.Max(longest - ends, 1f);
            if (written > room)
            {
                written = CutTo(room / _smallest, written);
                Compose(Mathf.Min(room / written, 1f));
                written = MeasureLine();
            }

            _back.SetText(_front.text);
            var trail = _ad.Length > 0 ? _mark.Trail * _scale : 0f;
            _length = written + ends;
            foreach (var text in new[] { _front, _back })
            {
                var rect = text.rectTransform;
                rect.sizeDelta = new Vector2(_length, height);
                rect.anchoredPosition = Vector2.zero;
                text.ForceMeshUpdate();
            }

            // The texts are centred; what the mark adds after its word moves the line off by half of it.
            _frontFace.Capture(_front, -trail * 0.5f);
            _backFace.Capture(_back, -trail * 0.5f);
            if (_ad.Length > 0)
            {
                LayMark(-trail * 0.5f);
            }

            return _length;
        }

        /// <summary>Carries both copies of the line on <paramref name="cloth" /> as it is now.</summary>
        internal void Bend(RibbonCloth cloth)
        {
            _frontFace.Bend(_front, cloth, _length, _height, _fade);
            _backFace.Bend(_back, cloth, _length, _height, _fade);
            if (_ad.Length > 0)
            {
                _mark.Bend(cloth, _length, _fade);
            }
        }

        /// <summary>
        ///     Where a point <paramref name="x" /> from the middle of the flat writing lands along a ribbon
        ///     <paramref name="length" /> long, 0 head to 1 tail; the back's copy runs the other way.
        /// </summary>
        internal static float AlongFor(float x, float length, bool back)
        {
            var along = length > 0f ? x / length + 0.5f : 0.5f;
            return back ? 1f - along : along;
        }

        /// <summary>How much of a glyph shows where the cloth's front faces the screen by <paramref name="facing" />.</summary>
        internal static float ShownFor(float facing, bool back, float fade)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((back ? -facing : facing) / fade));
        }

        // The sizes are shares of the text's own, so nested ones are multiplied here. A line the prefab came with, never
        // written, stays as it is.
        private void Compose(float scale)
        {
            _line ??= _front.text;
            _shown ??= _line;
            _scale = scale;
            var text = scale < 1f
                ? string.Format(CultureInfo.InvariantCulture, "<size={0:0.#}%>", scale * 100f)
                : string.Empty;
            if (_icon.Length > 0)
            {
                text += string.Format(CultureInfo.InvariantCulture, "{0}<space={1:0.##}>", _icon, _iconGap * scale);
            }

            text += AsWritten(_shown);
            if (_ad.Length > 0)
            {
                text += string.Format(CultureInfo.InvariantCulture, "<space={0:0.##}><size={1:0.#}%><color=#{2}>{3}",
                    _mark.Lead * scale, _markSize * scale * 100f, ColorUtility.ToHtmlStringRGB(_markInk), _ad);
            }

            _front.SetText(text);
        }

        // A name can hold what would read as a tag: each opening bracket is written as itself.
        private static string AsWritten(string line)
        {
            return line.Replace("<", "<noparse><</noparse>");
        }

        // Takes letters off the line's end until, at full size, it is at most this long.
        private float CutTo(float room, float written)
        {
            var kept = _line.Length;
            while (written > room && kept > 0)
            {
                kept--;

                // Never half of a letter written as two.
                if (kept > 0 && char.IsHighSurrogate(_line[kept - 1]))
                {
                    kept--;
                }

                _shown = _line.Substring(0, kept).TrimEnd() + Ellipsis;
                Compose(1f);
                written = MeasureLine();
            }

            return written;
        }

        private float MeasureLine()
        {
            _front.ForceMeshUpdate();
            return _front.preferredWidth + (_ad.Length > 0 ? _mark.Trail * _scale : 0f);
        }

        // The pill goes round the mark's word, the line's last letters, set on the ribbon's middle.
        private void LayMark(float shift)
        {
            var info = _front.textInfo;
            var last = info.characterCount - 1;
            var first = Mathf.Max(last - _ad.Length + 1, 0);
            if (last < 0)
            {
                return;
            }

            ref var start = ref info.characterInfo[first];
            ref var end = ref info.characterInfo[last];
            _mark.Lay(start.bottomLeft.x + shift, end.topRight.x + shift, _height, _scale);
            var middle = (start.topLeft.y + start.bottomLeft.y) * 0.5f;
            _frontFace.Raise(_front, first, -middle);
            _backFace.Raise(_back, first, -middle);
        }

        // One face's writing: its glyphs as laid out flat, carried onto the cloth each frame.
        private sealed class Face
        {
            private readonly bool _back;

            private Vector3[][] _vertices = Array.Empty<Vector3[]>();
            private Color32[][] _colors = Array.Empty<Color32[]>();

            internal Face(bool back)
            {
                _back = back;
            }

            internal void Capture(TMP_Text text, float shift)
            {
                var meshes = text.textInfo.meshInfo;
                _vertices = new Vector3[meshes.Length][];
                _colors = new Color32[meshes.Length][];
                for (var m = 0; m < meshes.Length; m++)
                {
                    _vertices[m] = (Vector3[])(meshes[m].vertices?.Clone() ?? Array.Empty<Vector3>());
                    _colors[m] = (Color32[])(meshes[m].colors32?.Clone() ?? Array.Empty<Color32>());
                    for (var v = 0; v < _vertices[m].Length; v++)
                    {
                        _vertices[m][v].x += shift;
                    }
                }
            }

            /// <summary>Moves the letters from <paramref name="first" /> on up the ribbon by <paramref name="by" />.</summary>
            internal void Raise(TMP_Text text, int first, float by)
            {
                var info = text.textInfo;
                for (var i = first; i < info.characterCount; i++)
                {
                    ref var character = ref info.characterInfo[i];
                    var vertices = _vertices[character.materialReferenceIndex];
                    for (var corner = 0; character.isVisible && corner < 4; corner++)
                    {
                        vertices[character.vertexIndex + corner].y += by;
                    }
                }
            }

            internal void Bend(TMP_Text text, RibbonCloth cloth, float length, float height, float fade)
            {
                var info = text.textInfo;
                var half = height * 0.5f;
                for (var i = 0; i < info.characterCount; i++)
                {
                    ref var character = ref info.characterInfo[i];
                    var mesh = character.materialReferenceIndex;
                    var first = character.vertexIndex;
                    if (!character.isVisible || mesh >= _vertices.Length || first + 3 >= _vertices[mesh].Length)
                    {
                        continue;
                    }

                    var source = _vertices[mesh];
                    var middle = (source[first].x + source[first + 2].x) * 0.5f;
                    var shown = ShownFor(cloth.Facing(AlongFor(middle, length, _back)), _back, fade);
                    var vertices = info.meshInfo[mesh].vertices;
                    var colors = info.meshInfo[mesh].colors32;
                    for (var corner = 0; corner < 4; corner++)
                    {
                        var index = first + corner;
                        var flat = source[index];
                        var point = cloth.Surface(AlongFor(flat.x, length, _back), half > 0f ? flat.y / half : 0f);
                        vertices[index] = new Vector3(point.x, point.y, 0f);
                        if (index < _colors[mesh].Length && index < colors.Length)
                        {
                            var tint = _colors[mesh][index];
                            tint.a = (byte)(tint.a * shown);
                            colors[index] = tint;
                        }
                    }
                }

                text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
            }
        }
    }
}
