using System.Collections.Generic;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Balloons;
using BalloonParty.Shared.Extensions;
using BalloonParty.Slots.Grid;
using UnityEngine;

namespace BalloonParty.Balloon.Reward
{
    internal sealed class WrapOrbits
    {
        internal const int WispSamples = 17;

        private const float Tau = 2f * Mathf.PI;
        // A rounded hex edge spans a little less than 1 / sqrt(3) slot widths.
        private const float EdgeLength = 0.54f;

        private readonly SlotGrid _grid;
        private readonly ILuckyWrapSettings _settings;
        private readonly Cell[,] _cells;
        private readonly Vector2[] _offsets = new Vector2[HexCoordinates.Directions];
        private readonly List<Vector2Int> _members = new();
        private readonly List<Vector2Int> _wrapped = new();
        private readonly List<Vector3> _path = new();
        private readonly List<Sliver> _slivers = new();
        private readonly List<Sliver> _specks = new();
        private readonly List<Sliver> _wisps = new();
        private readonly List<Sliver> _creaseFoil = new();
        private readonly float _slotWidth;

        internal IReadOnlyList<Sliver> Specks => _specks;
        internal IReadOnlyList<Sliver> Wisps => _wisps;
        internal IReadOnlyList<Sliver> CreaseFoil => _creaseFoil;

        internal WrapOrbits(SlotGrid grid, ILuckyWrapSettings settings)
        {
            _grid = grid;
            _settings = settings;
            _cells = new Cell[grid.Columns, grid.Rows];
            _slotWidth = (grid.IndexToWorldPosition(Vector2Int.right) - grid.IndexToWorldPosition(Vector2Int.zero)).x;
            for (var i = 0; i < _offsets.Length; i++)
            {
                var angle = -Tau * i / _offsets.Length;
                _offsets[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (_slotWidth * 0.6f);
            }
        }

        internal IReadOnlyList<Sliver> Sample(double seconds)
        {
            _slivers.Clear();
            _specks.Clear();
            _wisps.Clear();
            _creaseFoil.Clear();
            ReadBoard();
            if (_wrapped.Count < 2)
            {
                return _slivers;
            }

            // Row first: the first member's west edge is always on the outside, even round a hole.
            for (var y = 0; y < _grid.Rows; y++)
            {
                for (var x = 0; x < _grid.Columns; x++)
                {
                    ref var cell = ref _cells[x, y];
                    if (!cell.Settled || cell.Visited)
                    {
                        continue;
                    }

                    var start = new Vector2Int(x, y);
                    var gold = Collect(start, cell.Color);
                    if (_members.Count > 1)
                    {
                        var seed = x + y * _grid.Columns;
                        var crossing = Trace(start, cell.Color, seed);
                        Scatter(seconds, gold, seed, crossing);
                    }
                }
            }

            SweepCreases(seconds);
            return _slivers;
        }

        private void ReadBoard()
        {
            // Paint and a new wrap can change the groups without changing grid occupancy.
            _wrapped.Clear();
            for (var y = 0; y < _grid.Rows; y++)
            {
                for (var x = 0; x < _grid.Columns; x++)
                {
                    var slot = new Vector2Int(x, y);
                    _cells[x, y] = ReadCell(slot);
                    if (_cells[x, y].Color != null)
                    {
                        _wrapped.Add(slot);
                    }
                }
            }
        }

        private Cell ReadCell(Vector2Int slot)
        {
            if (_grid.At(slot) is not BalloonModelBase model || model.Wrap == WrapTier.None)
            {
                return default;
            }

            var color = model.GetColorId();
            var view = _grid.ViewAt(slot);
            if (string.IsNullOrEmpty(color) || view is { HasActiveCollider: false }
                || (!model.IsStable.Value && view == null))
            {
                return default;
            }

            // The contact circles have a gap even at rest. Inflate only the visual
            // shells so adjacent balloons share a groove without altering collisions.
            var radius = view?.ContactRadius ?? _slotWidth * 0.42f;
            if (radius <= 0f)
            {
                return default;
            }

            return new Cell
            {
                Color = color,
                Gold = model.Wrap == WrapTier.Gold,
                Settled = model.IsStable.Value,
                Radius = radius + _settings.ShellPadding * _slotWidth,
                Center = view?.ContactCenter ?? _grid.IndexToWorldPosition(slot)
            };
        }

        private int Collect(Vector2Int start, string color)
        {
            _members.Clear();
            _members.Add(start);
            _cells[start.x, start.y].Visited = true;
            var gold = 0;
            for (var i = 0; i < _members.Count; i++)
            {
                var slot = _members[i];
                gold += _cells[slot.x, slot.y].Gold ? 1 : 0;
                for (var side = 0; side < HexCoordinates.Directions; side++)
                {
                    var next = HexCoordinates.Step(slot, side);
                    if (Matches(next, color) && !_cells[next.x, next.y].Visited)
                    {
                        _members.Add(next);
                        _cells[next.x, next.y].Visited = true;
                    }
                }
            }

            return gold;
        }

        private bool Matches(Vector2Int slot, string color)
        {
            return _grid.InBounds(slot) && _cells[slot.x, slot.y].Settled && _cells[slot.x, slot.y].Color == color;
        }

        private Route Trace(Vector2Int start, string color, int seed)
        {
            _path.Clear();
            Walk(start, color);
            var firstCrown = _path.Count;
            CrossFaces(start, 0, seed % 2 == 0 ? 1 : -1);
            return new Route(firstCrown, _path.Count - firstCrown);
        }

        private void CrossFaces(Vector2Int slot, int heading, int turn)
        {
            // Walk each branch out and back. Only step between wrapped neighbours, so a
            // curl can reach every crown without cutting across a hole or a different colour.
            ref var cell = ref _cells[slot.x, slot.y];
            cell.Crossed = true;
            var crown = new Vector3(cell.Center.x, cell.Center.y, 1f);
            _path.Add(crown);
            var branches = 0;
            var departure = 0;
            for (var i = 0; i < HexCoordinates.Directions; i++)
            {
                // Prefer a long sweep, then try the smallest turns to either side.
                var bend = i % 2 == 0 ? -i / 2 : (i + 1) / 2;
                var side = HexCoordinates.Turn(heading, bend * turn);
                var next = HexCoordinates.Step(slot, side);
                if (!Matches(next, cell.Color) || _cells[next.x, next.y].Crossed)
                {
                    continue;
                }

                var delta = _cells[next.x, next.y].Center - cell.Center;
                var saddle = crown + (Vector3)(delta * 0.5f);
                var offset = new Vector3(-delta.y, delta.x) * (0.1f * turn);
                _path.Add(saddle + offset);
                CrossFaces(next, side, turn);
                _path.Add(saddle - offset);
                _path.Add(crown);
                departure = side;
                branches++;
            }

            // Round the tip of a branch before heading back over the opposite side.
            if (branches == 0)
            {
                RoundTip(slot, heading, turn);
                _path.Add(crown);
            }
            else if (slot == _members[0])
            {
                if (branches == 1)
                {
                    RoundTip(slot, HexCoordinates.Opposite(departure), turn);
                }
                else
                {
                    // The loop already starts at this crown.
                    _path.RemoveAt(_path.Count - 1);
                }
            }
        }

        private void RoundTip(Vector2Int slot, int heading, int turn)
        {
            for (var i = -1; i <= 1; i++)
            {
                AddFace(slot, HexCoordinates.Turn(heading, i * turn));
            }
        }

        private void AddFace(Vector2Int slot, int side)
        {
            ref var cell = ref _cells[slot.x, slot.y];
            var across = HexCoordinates.Step(slot, side);
            var crease = Matches(across, cell.Color);
            var point = crease
                ? (cell.Center + _cells[across.x, across.y].Center) * 0.5f
                : cell.Center + _offsets[side];
            _path.Add(new Vector3(point.x, point.y, crease ? 1f : 0f));
        }

        private void Walk(Vector2Int start, string color)
        {
            var slot = start;
            var side = 3;
            do
            {
                AddFace(slot, side);
                var next = HexCoordinates.Step(slot, side + 1);
                if (Matches(next, color))
                {
                    slot = next;
                    side = HexCoordinates.Turn(side, -1);
                }
                else
                {
                    side = HexCoordinates.Turn(side, 1);
                }
            } while (slot != start || side != 3);
        }

        private void Scatter(double seconds, int gold, int seed, Route crossing)
        {
            var rim = new Route(0, crossing.Start);

            var borderCount = Mathf.Max(2, Mathf.RoundToInt(rim.Count * EdgeLength / _settings.SliverSpacing));
            var faceCount = Mathf.Max(2, Mathf.RoundToInt(_members.Count / _settings.BalloonsPerSliver));
            var count = borderCount + faceCount;
            var goldCount = GoldShare(count, gold);
            if (_settings.WispLength > 0f && _settings.WispOpacity > 0f && _settings.WispWidth > 0f)
            {
                var travel = seconds * _settings.WispSpeed / EdgeLength;
                SweepRim(rim, travel, seed, borderCount, GoldShare(borderCount, gold));
            }

            for (var i = 0; i < count; i++)
            {
                var phase = Mathf.Repeat(seed * 0.381966f + i * 0.618034f, 1f);
                var front = i >= borderCount;
                var route = front ? crossing : rim;
                var spacing = route.Count / (float)(front ? faceCount : borderCount);
                var drift = Tau * ((float)(seconds % 1.0) + phase);
                // Keep the front passes staggered even after a long idle. Independent constant
                // speeds would eventually bunch them up and leave the whole surface quiet.
                var speed = _settings.SliverSpeed * (front ? 1f : 0.92f + 0.16f * phase);
                var travel = seconds * speed;
                var offset = front
                    ? (i - borderCount + 0.12f * Mathf.Sin(drift)) * spacing
                    : (i + phase * 0.38f) * route.Count / borderCount;
                var edge = (float)(travel / EdgeLength % route.Count) + offset;
                var angle = Tau * ((float)(travel / _settings.OrbitPitch % 1.0) + phase);
                var sliver = At(route, edge, angle);
                sliver.Gold = (i + 1) * goldCount / count != i * goldCount / count;
                sliver.Variant = (seed + i * 5) % Sliver.PollenTile;
                _slivers.Add(sliver);

                var edgeRate = speed / EdgeLength + (front ? 0.12f * Tau * Mathf.Cos(drift) * spacing : 0f);
                ScatterPollen(route, edge, angle, spacing, drift, sliver.Gold, edgeRate);
            }
        }

        private int GoldShare(int count, int gold)
        {
            var share = Mathf.RoundToInt(count * gold / (float)_members.Count);
            return gold > 0 && gold < _members.Count ? Mathf.Clamp(share, 1, count - 1) : share;
        }

        private void SweepRim(Route rim, double travel, int seed, int count, int goldCount)
        {
            var gap = rim.Count / (float)count;
            var length = Mathf.Min(_settings.WispLength / EdgeLength, 0.88f * gap);
            var edge = (float)(travel % rim.Count);
            // Whole turns make one continuous line, even where the window wraps past edge zero.
            var turns = Mathf.Max(1, Mathf.RoundToInt(rim.Count * EdgeLength / (_settings.OrbitPitch * 1.6f)));
            var angle = Tau * Mathf.Repeat(seed * 0.381966f, 1f);
            for (var i = 0; i < count; i++)
            {
                var middle = edge + (i + Mathf.Repeat(seed * 0.618034f, 1f)) * gap;
                var gold = (i + 1) * goldCount / count != i * goldCount / count;
                TraceWisp(rim, middle, angle, turns, length, gold, 1f);
                TraceWisp(rim, middle, angle + 0.95f, turns, length * 0.68f, gold, 0.55f);
            }
        }

        private void TraceWisp(Route rim, float middle, float angle, int turns, float length, bool gold, float strength)
        {
            for (var i = 0; i < WispSamples; i++)
            {
                var t = i / (WispSamples - 1f) - 0.5f;
                var edge = middle + length * t;
                var point = At(rim, edge, angle + Tau * turns * edge / rim.Count);
                point.Opacity = strength * WispFade(t);
                point.Gold = gold;
                _wisps.Add(point);
            }
        }

        private void SweepCreases(double seconds)
        {
            // The grid already holds a moving balloon's destination. Only live shell
            // intersections determine which creases it actually passes through on the way.
            for (var i = 0; i < _wrapped.Count; i++)
            {
                var from = _wrapped[i];
                ref var a = ref _cells[from.x, from.y];
                for (var j = i + 1; j < _wrapped.Count; j++)
                {
                    var to = _wrapped[j];
                    ref var b = ref _cells[to.x, to.y];
                    if (a.Color != b.Color || !WrapIntersection.TryCreate(a.Center, a.Radius, b.Center, b.Radius, out var ring))
                    {
                        continue;
                    }

                    ClipBuriedArcs(ref ring, i, j, a.Color);
                    if (ring.Visible)
                    {
                        var seed = (from.x + from.y * _grid.Columns) * _cells.Length + to.x + to.y * _grid.Columns;
                        var distance = Vector2.Distance(a.Center, b.Center);
                        var size = Mathf.Min(ring.Radius, distance);
                        var fade = Mathf.SmoothStep(0f, 1f, size / (_slotWidth * 0.18f));
                        // The wider shells reach the rim at rest. Don't bridge open space
                        // when a moving pair is already more than one slot apart.
                        fade *= 1f - Mathf.SmoothStep(0f, 1f, (distance / _slotWidth - 1f) / 0.12f);
                        if (fade <= 0f)
                        {
                            continue;
                        }

                        SweepIntersection(ring, seconds, seed, fade, a.Gold, b.Gold);
                    }
                }
            }
        }

        private void ClipBuriedArcs(ref WrapIntersection ring, int i, int j, string color)
        {
            for (var k = 0; k < _wrapped.Count && ring.Visible; k++)
            {
                var slot = _wrapped[k];
                ref var other = ref _cells[slot.x, slot.y];
                if (k != i && k != j && other.Color == color)
                {
                    ring.Clip(other.Center, other.Radius);
                }
            }
        }

        private void SweepIntersection(WrapIntersection ring, double seconds, int seed, float fade, bool goldA, bool goldB)
        {
            // Keep phase independent of radius: recomputing a lap count from a changing
            // circumference would jump every time two balloons moved closer together.
            var phase = Mathf.Repeat(seed * 0.381966f, 1f);
            var lap = (float)(seconds * _settings.SliverSpeed / _settings.OrbitPitch % 6.0) + phase * 6f;
            // A curl passes every third turn, leaving the finer lines visible between passes.
            var angle = Tau * Mathf.Repeat(lap, 3f);
            if (angle < Mathf.PI)
            {
                var piece = OnIntersection(ring, angle, lap % 6f >= 3f ? goldB : goldA, fade);
                piece.Direction = ring.Tangent(angle);
                piece.Variant = seed % Sliver.PollenTile;
                _creaseFoil.Add(piece);
            }

            if (_settings.WispLength <= 0f || _settings.WispOpacity <= 0f || _settings.WispWidth <= 0f)
            {
                return;
            }

            var cycle = (float)(seconds * _settings.WispSpeed / _settings.OrbitPitch % 2.0) + phase * 2f + 0.25f;
            var middle = Tau * Mathf.Repeat(cycle, 1f) - 0.5f * Mathf.PI;
            var span = Mathf.Min(Mathf.PI, _settings.WispLength * _slotWidth / ring.Radius);
            if (middle < -span * 0.5f || middle > Mathf.PI + span * 0.5f)
            {
                return;
            }

            var gold = Mathf.Repeat(cycle, 2f) >= 1f ? goldB : goldA;
            for (var i = 0; i < WispSamples; i++)
            {
                var t = i / (WispSamples - 1f) - 0.5f;
                var point = OnIntersection(ring, middle + span * t, gold, fade * WispFade(t));
                _wisps.Add(point);
            }
        }

        private static Sliver OnIntersection(WrapIntersection ring, float angle, bool gold, float opacity)
        {
            var position = ring.Point(angle);
            return new Sliver
            {
                Center = ring.Project(position),
                Depth = position.z / ring.Radius,
                Lift = 1f,
                Opacity = opacity * ring.Coverage(angle),
                Gold = gold
            };
        }

        private static float WispFade(float t)
        {
            return Mathf.SmoothStep(0f, 1f, (0.5f - Mathf.Abs(t)) * 3.2f);
        }

        private void ScatterPollen(Route route, float edge, float angle, float spacing, float drift, bool gold, float edgeRate)
        {
            // Twinkle out of phase like the night score bar, but drift along the actual bends.
            for (var j = 0; j < _settings.SpecksPerGap; j++)
            {
                var flutter = drift + Tau * j * 0.618034f;
                var gap = 0.72f * spacing / _settings.SpecksPerGap;
                var lag = 0.14f * spacing + gap * (j + 0.5f + 0.34f * Mathf.Cos(flutter));
                var rate = edgeRate + gap * 0.34f * Tau * Mathf.Sin(flutter);
                var turn = angle - Tau * lag * EdgeLength / _settings.OrbitPitch;
                var grain = At(route, edge - lag, turn + 0.8f * Mathf.Sin(flutter), rate);
                var shine = 0.5f + 0.5f * Mathf.Sin(flutter + j);
                grain.Opacity = 0.26f + 0.74f * shine * shine;
                grain.Gold = gold;
                grain.Variant = Sliver.PollenTile;
                _specks.Add(grain);
            }
        }

        private Vector3 CurveAt(Route route, float distance, out Vector2 velocity)
        {
            var edge = Mathf.Repeat(distance, route.Count);
            var index = (int)edge % route.Count;
            var t = edge - (int)edge;
            // Quadratic spline through the midpoints keeps the tangent continuous at the seam.
            var b = _path[route.Start + index];
            var a = (_path[route.Start + (index + route.Count - 1) % route.Count] + b) * 0.5f;
            var c = (_path[route.Start + (index + 1) % route.Count] + b) * 0.5f;
            var left = Vector3.Lerp(a, b, t);
            var right = Vector3.Lerp(b, c, t);
            // The projected derivative shortens in tight turns. Use its actual length for
            // the speck stretch so a grain easing round a fold doesn't streak across it.
            velocity = (Vector2)(right - left) * 2f;
            return Vector3.Lerp(left, right, t);
        }

        private Sliver At(Route route, float distance, float angle, float edgeRate = 0f)
        {
            var point = CurveAt(route, distance, out var velocity);
            var tangent = velocity.normalized;
            var normal = new Vector2(-tangent.y, tangent.x);
            var depth = Mathf.Sin(angle);
            var radius = _settings.OrbitRadius;
            var slope = Tau * radius / (_slotWidth * _settings.OrbitPitch);
            var center = (Vector2)point + normal * (Mathf.Cos(angle) * radius);
            if (point.z > 0f)
            {
                depth = Mathf.Lerp(depth, SurfaceHeight(center), Mathf.SmoothStep(0f, 1f, point.z * 1.8f));
            }

            var direction = (tangent - normal * (Mathf.Sin(angle) * slope)).normalized;
            return new Sliver
            {
                Center = center,
                Direction = edgeRate < 0f ? -direction : direction,
                Trail = edgeRate == 0f ? 0f : Mathf.Min(velocity.magnitude * Mathf.Abs(edgeRate) * _settings.SpeckTrailLength,
                    _settings.SpeckTrailMax),
                Depth = depth,
                Lift = point.z,
                Opacity = 1f
            };
        }

        // Front height of the joined spheres. A smooth maximum rounds the valley at a contact.
        private float SurfaceHeight(Vector2 center)
        {
            const float blend = 0.09f;
            var heightSquared = 0f;
            var radius = 0f;
            foreach (var slot in _members)
            {
                ref var cell = ref _cells[slot.x, slot.y];
                var delta = (center - cell.Center) / _slotWidth;
                var shell = cell.Radius / _slotWidth;
                radius = Mathf.Max(radius, shell);
                var sphere = shell * shell - delta.sqrMagnitude;
                var overlap = Mathf.Max(0f, blend - Mathf.Abs(heightSquared - sphere));
                heightSquared = Mathf.Max(heightSquared, sphere) + overlap * overlap / (4f * blend);
            }

            return Mathf.Sqrt(heightSquared) / radius;
        }

        private readonly struct Route
        {
            internal readonly int Start;
            internal readonly int Count;

            internal Route(int start, int count)
            {
                Start = start;
                Count = count;
            }
        }

        internal struct Sliver
        {
            internal const int PollenTile = 7;

            internal Vector2 Center;
            internal Vector2 Direction;
            internal float Depth;
            internal float Lift;
            internal float Trail;
            internal float Opacity;
            internal bool Gold;
            internal int Variant;
        }

        private struct Cell
        {
            internal string Color;
            internal Vector2 Center;
            internal float Radius;
            internal bool Settled;
            internal bool Crossed;
            internal bool Gold;
            internal bool Visited;
        }
    }
}
