using System.Collections.Generic;
using BalloonParty.Balloon.Reward;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Shared.Rendering;
using BalloonParty.Slots.Grid;
using UnityEngine;
using VContainer;

namespace BalloonParty.Balloon.View
{
    internal sealed class WrapOrbitView : MonoBehaviour
    {
        private static int BalloonLayer = -1;
        private static int EffectsLayer = -1;

        private WrapOrbits _orbits;
        private ILuckyWrapSettings _settings;
        private Batch _near;
        private Batch _far;

        private void LateUpdate()
        {
            if (_orbits == null)
            {
                return;
            }

            var slivers = _orbits.Sample(Time.timeAsDouble);
            AddWisps(_orbits.Wisps, true);
            AddWisps(_orbits.Wisps, false);
            Add(_orbits.Specks, _settings.SpeckSize);
            Add(_orbits.CreaseFoil, _settings.SliverSize * 0.55f);
            Add(slivers, _settings.SliverSize);
            _near.Draw();
            _far.Draw();
        }

        private void OnDestroy()
        {
            _near?.Release();
            _far?.Release();
        }

        [Inject]
        internal void Construct(SlotGrid grid, IBalloonsConfiguration balloons)
        {
            _settings = balloons.LuckyWrap;
            if (_settings.Slivers == null)
            {
                return;
            }

            if (EffectsLayer < 0)
            {
                BalloonLayer = LayerMask.NameToLayer("Balloons");
                EffectsLayer = LayerMask.NameToLayer("Effects");
            }

            _orbits = new WrapOrbits(grid, _settings);
            // Only the near pass goes through the flight lens. The far pass must stay
            // behind the balloon silhouettes even while the effects map is composited on top.
            var sorting = balloons.DiscoWave;
            _near = new Batch(transform, _settings.Slivers, EffectsLayer, sorting.SortingLayerName, short.MaxValue);
            _far = new Batch(transform, _settings.Slivers, BalloonLayer, sorting.SortingLayerName, sorting.SortingOrder);
        }

        private void AddWisps(IReadOnlyList<WrapOrbits.Sliver> points, bool shadow)
        {
            const int samples = WrapOrbits.WispSamples;
            // Draw every shadow first so intersecting strands never darken each other.
            var scale = _settings.WispWidth * (shadow ? 1.7f : 1f);
            var strength = _settings.WispOpacity * (shadow ? _settings.WispShadow : 1f);
            var offset = shadow ? new Vector2(0.25f, -0.42f) * _settings.WispWidth : Vector2.zero;
            if (strength <= 0f)
            {
                return;
            }

            for (var start = 0; start < points.Count; start += samples)
            {
                var crease = points[start].Lift > 0f;
                for (var i = 0; i < samples; i++)
                {
                    var point = points[start + i];
                    point.Center += offset;
                    var before = points[start + Mathf.Max(0, i - 1)].Center;
                    var after = points[start + Mathf.Min(samples - 1, i + 1)].Center;
                    var tangent = (after - before).normalized;
                    var width = scale * Mathf.Sqrt(point.Opacity);
                    var across = new Vector2(-tangent.y, tangent.x) * (width * 0.5f);
                    var opacity = point.Opacity * strength;
                    var near = Mathf.Clamp01(0.5f + 2.5f * point.Depth);
                    _near.AddWispPoint(point, across, opacity * near, i == 0, shadow);
                    if (!crease)
                    {
                        _far.AddWispPoint(point, across, opacity * (1f - near), i == 0, shadow);
                    }
                }
            }
        }

        private void Add(IReadOnlyList<WrapOrbits.Sliver> pieces, float scale)
        {
            for (var i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                var size = scale * (1f + 0.18f * piece.Depth);
                var near = Mathf.Clamp01(0.5f + 2.5f * piece.Depth);
                if (piece.Lift > 0f && piece.Variant != WrapOrbits.Sliver.PollenTile)
                {
                    // A small offset shadow separates a flying curl from the same metal wound onto the face.
                    size *= 1f + 0.2f * piece.Lift;
                    var shadow = piece;
                    shadow.Center += new Vector2(0.045f, -0.085f) * (size * piece.Lift);
                    _near.Add(shadow, size, near * piece.Lift * piece.Opacity * 0.45f, true);
                }

                _near.Add(piece, size, near * piece.Opacity);
                _far.Add(piece, size, (1f - near) * piece.Opacity);
            }
        }

        private sealed class Batch
        {
            private readonly Mesh _mesh;
            private readonly MeshRenderer _renderer;
            private readonly List<Vector3> _points = new();
            private readonly List<Vector2> _uv = new();
            private readonly List<Color32> _colors = new();
            private readonly List<int> _indices = new();

            internal Batch(Transform parent, Material material, int layer, string sortingLayer, int order)
            {
                var child = new GameObject(layer == BalloonLayer ? "FarFoil" : "NearFoil") { layer = layer };
                child.transform.SetParent(parent, false);
                _mesh = new Mesh { name = child.name };
                _mesh.MarkDynamic();
                child.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _renderer = child.AddComponent<MeshRenderer>();
                _renderer.sharedMaterial = material;
                _renderer.sortingLayerName = sortingLayer;
                _renderer.sortingOrder = order;
                _renderer.enabled = false;
                LayerPresence.Watch(_renderer);
            }

            internal void Release()
            {
                Destroy(_mesh);
            }

            internal void AddWispPoint(WrapOrbits.Sliver point, Vector2 across, float opacity, bool first, bool shadow)
            {
                // A vertical slice through the pollen tile gives the whole strip a soft edge.
                var u = point.Gold ? 0.625f : 0.875f;
                var tone = shadow ? (byte)0 : (byte)255;
                AddPair(point.Center, across, u, 0.75f, new Color32(tone, tone, tone, (byte)(255f * opacity)));
                if (!first)
                {
                    ConnectPairs();
                }
            }

            internal void Add(WrapOrbits.Sliver sliver, float size, float opacity, bool shadow = false)
            {
                if (opacity <= 0f)
                {
                    return;
                }

                var along = sliver.Direction * (size * 0.5f);
                var across = new Vector2(-along.y, along.x) * (0.66f + 0.34f * Mathf.Abs(sliver.Depth));
                // Both foil sheets alternate gold and silver columns in every row.
                var u = ((sliver.Variant & 1) * 2 + (sliver.Gold ? 0 : 1)) * 0.25f;
                var v = (sliver.Variant / 2) * 0.25f;
                var tone = shadow ? (byte)0 : (byte)255;
                var tint = new Color32(tone, tone, tone, (byte)(255f * opacity));
                var back = sliver.Center - along;
                if (sliver.Trail > 0f)
                {
                    // Stretch only the rear half of the same sprite. Its bright core stays
                    // on the sampled path, and the leading edge keeps its round silhouette.
                    var tail = back - sliver.Direction * sliver.Trail;
                    AddPair(tail, across * 0.35f, u, v, new Color32(255, 255, 255, 0));
                    AddPair(sliver.Center, across, u + 0.125f, v, tint);
                    ConnectPairs();
                }
                else
                {
                    AddPair(back, across, u, v, tint);
                }

                AddPair(sliver.Center + along, across, u + 0.25f, v, tint);
                ConnectPairs();
            }

            internal void Draw()
            {
                _renderer.enabled = _points.Count > 0;
                if (_points.Count == 0)
                {
                    return;
                }

                _mesh.Clear();
                _mesh.SetVertices(_points);
                _mesh.SetUVs(0, _uv);
                _mesh.SetColors(_colors);
                _mesh.SetTriangles(_indices, 0);
                _points.Clear();
                _uv.Clear();
                _colors.Clear();
                _indices.Clear();
            }

            private void AddPair(Vector2 center, Vector2 across, float u, float v, Color32 tint)
            {
                _points.Add(center - across);
                _points.Add(center + across);
                _uv.Add(new Vector2(u, v));
                _uv.Add(new Vector2(u, v + 0.25f));
                _colors.Add(tint);
                _colors.Add(tint);
            }

            private void ConnectPairs()
            {
                var first = _points.Count - 4;
                _indices.Add(first);
                _indices.Add(first + 1);
                _indices.Add(first + 3);
                _indices.Add(first);
                _indices.Add(first + 3);
                _indices.Add(first + 2);
            }
        }
    }
}
