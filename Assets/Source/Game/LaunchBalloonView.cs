using System.Collections.Generic;
using BalloonParty.UI.ClothRibbon;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonParty.Game
{
    /// <summary>
    ///     A launch screen balloon drifting about the screen, carrying a ribbon that says what it does on a spring
    ///     line (<see cref="BalloonDrift" />). Scoreboard and Settings side by side at the top, the big balloon (Play
    ///     or Continue) and the small one (Start over) each have one. Alone, a balloon has the whole screen; while
    ///     others show they share it stacked by rank (<see cref="BalloonReach" />), a gap between everything of each
    ///     and everything of the one below, so no balloon nor its ribbon can cover another's ribbon wherever they
    ///     drift and however their ribbons swing. Balloons of one rank share their row side by side, each in its
    ///     column's share of the width, its ribbon streaming within it. Sits stretched over the launch canvas,
    ///     centred on it, so its own space is the canvas's and
    ///     the balloons share it; the line, ribbon and writing sit at its centre. The balloon it moves is a child
    ///     or a sibling: the big one's is the Play button itself, where the launch canvas has it. The ribbon's
    ///     shadow is a graphic of its own, just before the balloon among its siblings, so it falls under the
    ///     balloon as the balloon's own shadow does; it falls as far as the balloon's (<c>_shadowShift</c>) and
    ///     shows while this does.
    ///     <para>
    ///         More ribbons can hang from the same knot on longer lines, one below another
    ///         (<see cref="HangingRibbon" />): the Scoreboard balloon's, with the week's best players. The balloon's
    ///         room is made for them from the start, whether or not they have anything to say yet, so nothing moves
    ///         when they come. A balloon carrying them keeps to the left of its column, with room for the longest on
    ///         its right. On a screen too short to stack what is below under them (a tablet with a run saved), they hang
    ///         beside it instead: they keep as far left as on a phone, and the balloon below keeps to their right.
    ///     </para>
    /// </summary>
    public class LaunchBalloonView : MonoBehaviour
    {
        // How far past its hang a ribbon swings sideways as it turns round, in canvas units.
        private const float RibbonSwing = 5f;

        private static readonly int RotationPivotId = Shader.PropertyToID("_RotationPivot");
        private static readonly int OrbitDistanceId = Shader.PropertyToID("_OrbitDistance");
        private static readonly int ShadowReachId = Shader.PropertyToID("_ShadowReach");

        [Tooltip("The balloon this moves: a child, or a sibling under the same parent.")]
        [SerializeField] private RectTransform _balloon;

        [Tooltip("The launch screen's other balloons, which this one shares the screen with while they show.")]
        [SerializeField] private LaunchBalloonView[] _others = { };

        [Tooltip("Sharing the screen, the balloons that show are stacked one above another in the order of their " +
                 "ranks: 0 at the top.")]
        [SerializeField] [Min(0)] private int _rank;

        [Tooltip("Sharing a rank with others that show, the balloons stand side by side in the order of their " +
                 "columns, 0 at the left, each keeping to its share of the width.")]
        [SerializeField] [Min(0)] private int _column;

        [SerializeField] private SpringLineGraphic _line;
        [SerializeField] private ClothRibbonGraphic _ribbon;

        [Tooltip("The ribbon's shadow, drawing the same cloth before the balloon; where the ribbon is, in the same " +
                 "space.")]
        [SerializeField] private ClothRibbonGraphic _ribbonShadow;

        [SerializeField] private ClothRibbonWriting _writing;

        [Tooltip("More ribbons on the same knot, top first, each on a longer line. Optional.")]
        [SerializeField] private HangingRibbon[] _lower = { };

        [Tooltip("The longest a lower ribbon can be, in canvas units; less in a column too narrow for it.")]
        [SerializeField] [Min(1f)] private float _lowerLongest = 60f;

        [Tooltip("The room to drift sideways a balloon with lower ribbons keeps however narrow its column, in " +
                 "canvas units: a longer ribbon gives way to it.")]
        [SerializeField] [Min(0f)] private float _lowerTravel = 14f;

        [Tooltip("Where the line is tied on, in the balloon's own units from its centre.")]
        [SerializeField] private Vector2 _knot = new(0f, -56f);

        [Tooltip("The round body of the balloon art, shared by both balloons: its centre in the balloon's own units.")]
        [SerializeField] private Vector2 _bodyCentre = new(0f, 5f);

        [Tooltip("The body's radius, in the balloon's own units.")]
        [SerializeField] [Min(1f)] private float _bodyRadius = 53f;

        [Tooltip("Room kept from the screen's edges, in canvas units.")]
        [SerializeField] [Min(0f)] private float _clearance = 4f;

        [Tooltip("Sharing the screen, the room kept between the bottom of the upper balloon's ribbon and the top " +
                 "of the lower balloon, in canvas units, however far each has drifted. The largest of the sharing " +
                 "balloons' gaps is the one kept.")]
        [SerializeField] [Min(0f)] private float _gap = 16f;

        [Tooltip("How far the balloon's shadow sits down-light of it, in the balloon's own units. The shadow's own " +
                 "material places it (Sprite/LightDriven's Down-Light Offset), following the scene light as the " +
                 "game's balloons' shadows do; the material's offset is in world units, next to nothing on a " +
                 "canvas, so this replaces it.")]
        [SerializeField] [Min(0f)] private float _shadowShift = 24f;

        [Tooltip("How far from the body's centre the shadow art still darkens what is under it, before its shift, " +
                 "in the balloon's own units. Sharing the screen, a balloon drawn over the one above it keeps its " +
                 "shadow off that one's ribbon by this and the shift.")]
        [SerializeField] [Min(0f)] private float _shadowRadius = 85f;

        [Tooltip("Where the balloon starts, as shares of the room it drifts in: x from the left edge, y from the " +
                 "lowest it can hang.")]
        [SerializeField] private Vector2 _start = new(0.62f, 0.16f);

        [SerializeField] private BalloonWanderSettings _wander = new();
        [SerializeField] private RibbonClothSettings _cloth = new();

        private readonly List<LitMaterial> _lit = new();
        private readonly List<(HangingRibbon Ribbon, RibbonCloth Cloth)> _lowerHung = new();

        private BalloonDrift _drift;
        private Transform _canvas;
        private Rect _area;
        private int _sharing;
        private Vector2 _balloonAt;
        private float _shadowScale = -1f;
        private Material _ribbonMaterial;

        /// <summary>
        ///     The room this balloon takes up around its body's centre, in canvas units, its lower ribbons left out
        ///     (<see cref="ReachOn" />).
        /// </summary>
        internal BalloonReach Reach => ReachWith(false);

        /// <summary>From the body's centre to as far as the shadow darkens, shifted any way, in canvas units.</summary>
        internal float ShadowReach => (_shadowRadius + _shadowShift) * Scale;

        /// <summary>From the body's centre to where the line is tied on, in canvas units.</summary>
        internal Vector2 KnotFromCentre => (_knot - _bodyCentre) * Scale;

        /// <summary>The balloon this view moves, its art and its button.</summary>
        internal RectTransform Balloon => _balloon;

        /// <summary>More ribbons on this balloon's knot, top first.</summary>
        internal IReadOnlyList<HangingRibbon> Lower => _lower;

        /// <summary>The line on this balloon's ribbon.</summary>
        internal ClothRibbonWriting Writing => _writing;

        private float Scale => _balloon.localScale.x;

        private float Radius => _bodyRadius * Scale;

        // From the body's centre down to the bottom of the ribbon hanging below it. Swinging, the ribbon reaches no
        // lower than hanging still: the breeze and its wave lift it.
        private float Hang => (_bodyCentre.y - _knot.y) * Scale + _cloth.LineLength + _cloth.Height * 0.5f;

        private void Awake()
        {
            var canvas = GetComponentInParent<Canvas>(true);
            _canvas = canvas != null ? canvas.rootCanvas.transform : transform;
            CopyLitMaterials();
            CopyRibbonMaterial();
        }

        private void OnEnable()
        {
            ShowRibbonShadow(true);
            Begin();
        }

        private void Update()
        {
            // The room is the canvas's, which can take its size after this is enabled and change it later, less the
            // others' parts once more of them show: start over in the new room. A balloon that has given up part of
            // the screen keeps to its own after another goes.
            if (((RectTransform)transform).rect != _area || OthersShowing() > _sharing)
            {
                Begin();
            }

            Tick(Time.deltaTime);
        }

        private void OnDisable()
        {
            ShowRibbonShadow(false);
        }

        private void OnDestroy()
        {
            foreach (var lit in _lit)
            {
                Destroy(lit.Material);
            }

            if (_ribbonMaterial != null)
            {
                Destroy(_ribbonMaterial);
            }
        }

        /// <summary>
        ///     Writes <paramref name="line" /> on the ribbon, ending in the ad mark with <paramref name="ad" /> as its
        ///     word when one is given. The ribbon's length follows its writing, so a balloon already drifting starts
        ///     over with the new one.
        /// </summary>
        internal void Write(string line, string ad = null)
        {
            _writing.Write(line, ad);
            if (_drift != null)
            {
                Begin();
            }
        }

        /// <summary>
        ///     Writes the lower ribbons, top first; one without a line hides. A balloon already drifting goes on as it
        ///     was, and they fade in on its knot.
        /// </summary>
        internal void WriteLower(IReadOnlyList<string> lines)
        {
            var changed = false;
            for (var i = 0; i < _lower.Length; i++)
            {
                changed |= _lower[i].Write(i < lines.Count ? lines[i] : null);
            }

            if (changed && _drift != null)
            {
                HangLower(_drift, _area, true);
            }
        }

        /// <summary>
        ///     This balloon's drift on a screen of <paramref name="area" />, from its own settings and, if other
        ///     balloons show, the part of the screen that leaves it. What <see cref="Begin" /> starts; tests run the
        ///     launch screen's own numbers through it at any screen shape.
        /// </summary>
        internal BalloonDrift NewDrift(Rect area, int seed)
        {
            var berth = Place(area);
            var column = berth.Column;

            // With the width to itself the balloon drifts through the middle of it, where a ribbon longer than half
            // fits on neither side. Swinging round, it reaches a little past where it hangs.
            var longest = column == area ? area.width * 0.5f - _clearance - RibbonSwing : float.PositiveInfinity;
            var cloth = new RibbonCloth(_cloth, _writing.Layout(_cloth.Height, longest));
            cloth.SetRoom(column.xMin + _clearance, column.xMax - _clearance);
            return new BalloonDrift(_wander, cloth, berth.Room, StartIn(berth.Room), KnotFromCentre, seed);
        }

        /// <summary>
        ///     Hangs the lower ribbons that have a line from the knot of <paramref name="drift" />, on a screen of
        ///     <paramref name="area" /> with room for them, and hides the others. Returns their cloths, top first.
        /// </summary>
        internal IReadOnlyList<RibbonCloth> HangLower(BalloonDrift drift, Rect area, bool fade)
        {
            var cloths = new List<RibbonCloth>();
            _lowerHung.Clear();
            drift.LetGo();
            if (_lower.Length == 0)
            {
                return cloths;
            }

            var berth = Place(area);
            foreach (var ribbon in _lower)
            {
                var shown = berth.HasLower && ribbon.Written;
                ribbon.Show(shown, fade);
                if (!shown)
                {
                    continue;
                }

                var cloth = ribbon.NewCloth(
                    berth.LowerLongest, berth.Column.xMin + _clearance, berth.LowerRight);
                drift.Hang(cloth);
                cloths.Add(cloth);
                _lowerHung.Add((ribbon, cloth));
            }

            return cloths;
        }

        private void Begin()
        {
            _area = ((RectTransform)transform).rect;
            _sharing = OthersShowing();
            _drift = NewDrift(_area, Random.Range(int.MinValue, int.MaxValue));
            HangLower(_drift, _area, false);
            PlaceBalloon();
            Draw();
        }

        private void Tick(float deltaTime)
        {
            if (_drift == null)
            {
                return;
            }

            _drift.Step(deltaTime, KnotFromCentre);
            PlaceBalloon();
            Draw();
        }

        /// <summary>
        ///     Where the body's centre may be on a screen of <paramref name="area" />: on screen with room below for
        ///     what hangs from it, and in this balloon's part of the screen while others show.
        /// </summary>
        internal Rect RoomOn(Rect area)
        {
            return Place(area).Room;
        }

        /// <summary>
        ///     The room this balloon takes up on a screen of <paramref name="area" />: down to its lowest ribbon, when
        ///     the screen has room for the lower ones.
        /// </summary>
        internal BalloonReach ReachOn(Rect area)
        {
            return ReachWith(Place(area).HasLower);
        }

        /// <summary>
        ///     The share of a screen of <paramref name="area" />'s width this balloon keeps to: all of it, unless
        ///     others of its rank show beside it.
        /// </summary>
        internal Rect ColumnOn(Rect area)
        {
            return Place(area).Column;
        }

        private BalloonReach ReachWith(bool lower)
        {
            var hang = Hang;
            if (lower)
            {
                foreach (var ribbon in _lower)
                {
                    hang = Mathf.Max(hang, (_bodyCentre.y - _knot.y) * Scale + ribbon.Hang);
                }
            }

            return new BalloonReach(Radius, Radius + _wander.Bob, hang + _wander.Bob, ShadowReach + _wander.Bob);
        }

        // The rows of the stack, top first, each the balloons of one rank that show, left to right; where this one
        // stands in them; and from that its room, and its column's share of the width. Every balloon of the stack
        // comes to the same answer about the lower ribbons, as each counts them all: the rows stand clear of them
        // where the screen is tall enough, and otherwise as if they weren't there, the balloon below going beside them.
        private Berth Place(Rect area)
        {
            var stack = new List<LaunchBalloonView> { this };
            foreach (var other in _others)
            {
                if (Shows(other))
                {
                    stack.Add(other);
                }
            }

            if (stack.Count == 1)
            {
                var room = ReachWith(true).RoomAlone(area, _clearance);
                return room.height >= 0f
                    ? BerthIn(room, area, true)
                    : BerthIn(Reach.RoomAlone(area, _clearance), area, false);
            }

            stack.Sort((a, b) => a._rank != b._rank ? a._rank.CompareTo(b._rank) : a._column.CompareTo(b._column));
            var rows = new List<List<LaunchBalloonView>>();
            var clearance = 0f;
            var gap = 0f;
            foreach (var view in stack)
            {
                if (rows.Count == 0 || rows[rows.Count - 1][0]._rank != view._rank)
                {
                    rows.Add(new List<LaunchBalloonView>());
                }

                rows[rows.Count - 1].Add(view);
                clearance = Mathf.Max(clearance, view._clearance);
                gap = Mathf.Max(gap, view._gap);
            }

            var drawnOverAbove = new bool[rows.Count];
            var mine = 0;
            for (var i = 0; i < rows.Count; i++)
            {
                drawnOverAbove[i] = i > 0 && AnyDrawnOver(rows[i], rows[i - 1]);
                if (rows[i].Contains(this))
                {
                    mine = i;
                }
            }

            var reaches = ReachesOf(rows, true);
            var beside = BalloonReach.Spare(reaches, drawnOverAbove, area, clearance, gap) < 0f;
            if (beside)
            {
                reaches = ReachesOf(rows, false);
            }

            var height = BalloonReach.RoomInStack(reaches, drawnOverAbove, mine, area, clearance, gap);
            var berth = BerthInRow(rows[mine], height, area, clearance, beside);
            if (!beside || mine == 0)
            {
                return berth;
            }

            var kept = berth.Room;
            var apart = reaches[mine - 1].Down + gap + reaches[mine].Up;
            foreach (var above in rows[mine - 1])
            {
                var hung = above.BerthInRow(rows[mine - 1], height, area, clearance, true);
                if (hung.HasLower)
                {
                    var aside = Reach.Aside(apart - above.ReachWith(true).Down, clearance);
                    kept.xMin = Mathf.Clamp(hung.LowerRight + aside, kept.xMin, kept.xMax);
                }
            }

            return new Berth(kept, berth.Column, berth.HasLower, berth.LowerLongest, berth.LowerRight);
        }

        private Berth BerthInRow(List<LaunchBalloonView> row, Rect height, Rect area, float clearance, bool narrow)
        {
            var column = row.Count == 1 ? area : BalloonReach.Column(area, row.IndexOf(this), row.Count);
            return BerthIn(Reach.AcrossColumn(height, column, area, clearance), column, true, narrow);
        }

        // With lower ribbons, the room ends where the longest they can be still fits on the balloon's right. Narrow, the
        // balloon and they take no more of the column than that needs.
        private Berth BerthIn(Rect room, Rect column, bool hasLower, bool narrow = false)
        {
            if (!hasLower || _lower.Length == 0)
            {
                return new Berth(room, column, false, 0f, 0f);
            }

            var right = column.xMax - _clearance - RibbonSwing;
            if (narrow)
            {
                right = Mathf.Min(right, room.xMin + _lowerTravel + _lowerLongest);
            }

            var longest = Mathf.Clamp(right - room.xMin - _lowerTravel, 1f, _lowerLongest);
            room.xMax = Mathf.Min(room.xMax, right - longest);
            return new Berth(room, column, true, longest, right + RibbonSwing);
        }

        private static BalloonReach[] ReachesOf(IReadOnlyList<List<LaunchBalloonView>> rows, bool lower)
        {
            var reaches = new BalloonReach[rows.Count];
            for (var i = 0; i < rows.Count; i++)
            {
                var row = new BalloonReach[rows[i].Count];
                for (var j = 0; j < row.Length; j++)
                {
                    row[j] = rows[i][j].ReachWith(lower);
                }

                reaches[i] = BalloonReach.Widest(row);
            }

            return reaches;
        }

        // Whether any balloon of a row is drawn over any of the row above, whose ribbon its shadow could then darken.
        private static bool AnyDrawnOver(IReadOnlyList<LaunchBalloonView> row, IReadOnlyList<LaunchBalloonView> above)
        {
            foreach (var view in row)
            {
                foreach (var other in above)
                {
                    if (!DrawnBefore(view, other))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Read from the objects, not from their own callbacks, so it holds before another balloon has begun.
        private static bool Shows(LaunchBalloonView view)
        {
            return view != null && view.enabled && view.gameObject.activeInHierarchy;
        }

        // A canvas draws its children in order. Balloons under different parents count as drawn over each other,
        // which keeps the shadow's room either way.
        private static bool DrawnBefore(LaunchBalloonView view, LaunchBalloonView other)
        {
            return view.transform.parent == other.transform.parent
                && view.transform.GetSiblingIndex() < other.transform.GetSiblingIndex();
        }

        private int OthersShowing()
        {
            var showing = 0;
            foreach (var other in _others)
            {
                if (Shows(other))
                {
                    showing++;
                }
            }

            return showing;
        }

        private Vector2 StartIn(Rect room)
        {
            return new Vector2(
                Mathf.Lerp(room.xMin, room.xMax, _start.x), Mathf.Lerp(room.yMin, room.yMax, _start.y));
        }

        private void PlaceBalloon()
        {
            _balloonAt = _drift.Centre - _bodyCentre * Scale;
            _balloon.position = transform.TransformPoint(_balloonAt);
            foreach (var lit in _lit)
            {
                var pivot = _canvas.InverseTransformPoint(_balloon.TransformPoint(lit.Pivot));
                lit.Material.SetVector(RotationPivotId, new Vector4(pivot.x, pivot.y, 0f, 0f));
            }

            ShiftShadow();
        }

        // The shader lays a down-light sprite off by its material's distance times the scale of the space its
        // vertices are in, which for a canvas is the canvas's: the balloon's own scale isn't in it. So the shift is
        // given at the balloon's scale, again only when that changes (on a press, as it shrinks).
        private void ShiftShadow()
        {
            var scale = Scale;
            if (Mathf.Approximately(scale, _shadowScale))
            {
                return;
            }

            _shadowScale = scale;
            foreach (var lit in _lit)
            {
                if (lit.DownLight)
                {
                    lit.Material.SetFloat(OrbitDistanceId, _shadowShift * scale);
                }
            }

            // The ribbon's shadow moves in the canvas's space too, so it falls as far as the balloon's.
            if (_ribbonMaterial != null)
            {
                _ribbonMaterial.SetFloat(ShadowReachId, _shadowShift * scale);
            }
        }

        private void Draw()
        {
            _line.Draw(_drift.Cloth);
            _ribbon.Draw(_drift.Cloth);
            if (_ribbonShadow != null)
            {
                _ribbonShadow.Draw(_drift.Cloth);
            }

            _writing.Bend(_drift.Cloth);
            foreach (var (ribbon, cloth) in _lowerHung)
            {
                ribbon.Draw(cloth);
            }
        }

        // The ribbon and its shadow share a copy of their material, whose shadow distance is this balloon's.
        private void CopyRibbonMaterial()
        {
            if (_ribbonShadow == null)
            {
                return;
            }

            _ribbonMaterial = new Material(_ribbonShadow.material) { name = $"{_ribbonShadow.material.name} ({name})" };
            _ribbon.material = _ribbonMaterial;
            _ribbonShadow.material = _ribbonMaterial;
            foreach (var ribbon in _lower)
            {
                ribbon.ShadeWith(_ribbonMaterial);
            }
        }

        // The ribbon's shadow is not under this view when it falls under the big balloon, a sibling of the view: it
        // shows and hides with the view.
        private void ShowRibbonShadow(bool shown)
        {
            if (_ribbonShadow != null)
            {
                _ribbonShadow.enabled = shown;
            }
        }

        // The balloon art's light-driven materials turn their highlights about a pivot in the canvas's space, authored
        // for a balloon at the canvas's centre. This balloon moves, so it gets its own copies whose pivot follows it;
        // the authored pivot is kept as a point in the balloon's own units. The copy of one the shader places
        // down-light (the shadow's) also takes this balloon's shift.
        private void CopyLitMaterials()
        {
            foreach (var graphic in _balloon.GetComponentsInChildren<Graphic>(true))
            {
                var shared = graphic.material;
                if (shared == null || shared == graphic.defaultMaterial || !shared.HasProperty(RotationPivotId))
                {
                    continue;
                }

                var copy = new Material(shared) { name = $"{shared.name} ({name})" };
                graphic.material = copy;
                var downLight = shared.HasProperty(OrbitDistanceId) && shared.GetFloat(OrbitDistanceId) > 0f;
                _lit.Add(new LitMaterial(copy, shared.GetVector(RotationPivotId), downLight));
            }
        }

        // Where this balloon stands on a screen: the room its body's centre drifts in, its column of the width, and
        // whether its lower ribbons have room, up to how long and as far as where on the right.
        private readonly struct Berth
        {
            internal readonly Rect Room;
            internal readonly Rect Column;
            internal readonly bool HasLower;
            internal readonly float LowerLongest;
            internal readonly float LowerRight;

            internal Berth(Rect room, Rect column, bool hasLower, float lowerLongest, float lowerRight)
            {
                Room = room;
                Column = column;
                HasLower = hasLower;
                LowerLongest = lowerLongest;
                LowerRight = lowerRight;
            }
        }

        private readonly struct LitMaterial
        {
            internal readonly Material Material;
            internal readonly Vector2 Pivot;
            internal readonly bool DownLight;

            internal LitMaterial(Material material, Vector2 pivot, bool downLight)
            {
                Material = material;
                Pivot = pivot;
                DownLight = downLight;
            }
        }
    }
}
