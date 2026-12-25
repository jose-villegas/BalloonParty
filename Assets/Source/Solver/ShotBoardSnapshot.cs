using System.Collections.Generic;
using BalloonParty.Configuration.Items;
using BalloonParty.Configuration.Palette;
using BalloonParty.Nudge;
using BalloonParty.Slots.Actor;
using UnityEngine;

namespace BalloonParty.Solver
{
    /// <summary>Colour identity of a snapshot target — split out of the geometry/scoring core so
    /// rainbow/wildcard fields slot in without perturbing every other factory. The allowed-colour
    /// list a rainbow pays out is board-global (Phase D-core), not per-balloon — it lives on
    /// <see cref="ShotSolveContext" />/<see cref="ShotSimulator.Simulate" /> instead.
    /// <see cref="WashesProjectileColor" /> mirrors <c>IWashesProjectileColor</c> (the soap-bubble
    /// cluster) — only ever true on a colourless (Tough-shaped) target today. <see cref="PaysSourceColor" />
    /// is currently unused (no balloon type sets it to true); retained for future types that may need
    /// source-color streak continuation on a colourless target.</summary>
    internal readonly struct ColorProfile
    {
        public readonly string ColorId;
        public readonly bool IsRainbow;
        public readonly bool WashesProjectileColor;
        public readonly bool PaysSourceColor;

        public ColorProfile(string colorId, bool isRainbow, bool washesProjectileColor, bool paysSourceColor = false)
        {
            ColorId = colorId;
            IsRainbow = isRainbow;
            WashesProjectileColor = washesProjectileColor;
            PaysSourceColor = paysSourceColor;
        }
    }

    /// <summary>Balance-grid identity/behaviour for a snapshot target — absent (null on the owning
    /// <see cref="ShotBalloonSnapshot" />) for a target with no live dynamic stub (e.g. a Phase A
    /// interactive static). <see cref="Omnidirectional" />/<see cref="BiasKind" />/<see cref="BiasValue" />/
    /// <see cref="BiasTypeId" /> are gather-populated from the actor's <c>IBalanceInfluence</c>/
    /// <c>IBalanceBiasSource</c> (Phase B) so the sim's stub actors reproduce the live weight system.</summary>
    internal readonly struct BalanceProfile
    {
        public readonly Vector2Int SlotIndex;
        public readonly int BalancePriority;
        public readonly int MaxBalanceSteps;
        public readonly float MoveSpeed;
        public readonly bool DirectBalanceMotion;
        public readonly bool Omnidirectional;
        public readonly BalanceBiasKind BiasKind;
        public readonly float BiasValue;
        public readonly int BiasTypeId;

        // A formation member holds its slot: the sim's pulses must not move it either.
        public readonly bool Anchored;
        public readonly IReadOnlyList<NudgeOverride> NudgeOverrides;

        public BalanceProfile(
            Vector2Int slotIndex, int balancePriority, int maxBalanceSteps, float moveSpeed,
            bool directBalanceMotion, IReadOnlyList<NudgeOverride> nudgeOverrides,
            bool omnidirectional = false, BalanceBiasKind biasKind = BalanceBiasKind.None, float biasValue = 0f,
            int biasTypeId = 0, bool anchored = false)
        {
            SlotIndex = slotIndex;
            BalancePriority = balancePriority;
            MaxBalanceSteps = maxBalanceSteps;
            MoveSpeed = moveSpeed;
            DirectBalanceMotion = directBalanceMotion;
            NudgeOverrides = nudgeOverrides;
            Omnidirectional = omnidirectional;
            BiasKind = biasKind;
            BiasValue = biasValue;
            BiasTypeId = biasTypeId;
            Anchored = anchored;
        }
    }

    /// <summary>A hosted item's data-only identity + spin state — rides only <see cref="ShotBalloonSnapshot.ForColorTarget" />/
    /// <see cref="ShotBalloonSnapshot.ForRainbowTarget" /> (only <c>BalloonModel</c> implements
    /// <c>IHasItemSlot</c>, and even then only a coloured/rainbow one is scoped to carry an item this
    /// phase — a tough/static target never does). <see cref="SpinDegrees" />/<see cref="SpinDegreesPerSecond" />
    /// are 0 for every item but a spinning Laser (see <c>ISpinningItemVisual</c>) — inert data until
    /// Phase C3 reads them.</summary>
    internal readonly struct ItemProfile
    {
        public readonly ItemType Type;
        public readonly float SpinDegrees;
        public readonly float SpinDegreesPerSecond;

        public ItemProfile(ItemType type, float spinDegrees, float spinDegreesPerSecond)
        {
            Type = type;
            SpinDegrees = spinDegrees;
            SpinDegreesPerSecond = spinDegreesPerSecond;
        }
    }

    /// <summary>How a contact resolves once the ray reaches it. <see cref="Poppable" /> covers both a
    /// plain scoring target and a durable static (Deflector/Gatekeeper) — durability, not this enum,
    /// decides whether a given hit deflects or pops (an int.MaxValue <see cref="ShotBalloonSnapshot.HitsRemaining" />
    /// deflects forever, exactly like the existing Unbreakable-target pattern). <see cref="Absorb" />
    /// (Phase A's Absorber) ends the flight outright instead. <see cref="PassThrough" /> (the bubble cluster) lets
    /// the shot fly on unbent through a hit it survives, and every hit on it scores the bubbles it held.</summary>
    internal enum ShotContactKind
    {
        Poppable,
        Absorb,
        PassThrough
    }

    /// <summary>One board actor as the solver sees it — enough to reproduce pop/deflect/score rules
    /// without a live <c>IBalloonModel</c>. Grown by composition (@ref plan_shot_solver_accuracy §3):
    /// a geometry/scoring core, a <see cref="ColorProfile" />, an optional <see cref="BalanceProfile" />
    /// (null ⇒ no dynamic stub backs this entry — see <see cref="ShotBoardDynamics" />'s null-<c>Actor</c>
    /// gating), a <see cref="ShotContactKind" />, and an optional <see cref="ItemProfile" /> (data-only
    /// in this phase — the item layer reads it starting Phase C1). A plain balloon may wear foam
    /// (<see cref="Coat" />) and a bubble cluster may be <see cref="Ripe" />.
    /// Construct via the named factories, never the (private) field-order constructor directly — that is
    /// what keeps every caller's field mapping honest as the struct grows.</summary>
    internal readonly struct ShotBalloonSnapshot
    {
        public readonly Vector2 Position;
        public readonly float Radius;
        public readonly int ScoreValue;
        public readonly int HitsRemaining;
        public readonly ColorProfile Color;
        public readonly BalanceProfile? Balance;
        public readonly ShotContactKind ContactKind;
        public readonly ItemProfile? Item;

        /// <summary>The static archetype's own slot — set only by <see cref="ForStaticContact" />.
        /// A static never carries a <see cref="Balance" /> (statics never enter the balance grid as
        /// movers), so this is the sole source of slot identity for <see cref="ShotBalloonState.SlotIndex" />
        /// on a static entry; without it, every static would default to (0,0) and corrupt whatever
        /// legitimately occupies that slot on <c>RemoveFromGridAt</c>/<c>OnBalloonHitAt</c> (the 0b-review
        /// landmine).</summary>
        public readonly Vector2Int? StaticSlotIndex;

        /// <summary>Which reward balloon this is, if any: its pop pays no score and leaves the streak alone (no
        /// reward balloon is <c>IHasScoreColor</c>, so <c>ScoreController</c> skips it).</summary>
        public readonly ShotRewardKind Reward;

        /// <summary>Layers of foam on a plain balloon (<c>ICoatable.Coat</c>): each takes an ordinary hit of its own,
        /// which washes the shot and scores nothing.</summary>
        public readonly int Coat;

        /// <summary>A bubble cluster at the merge cap (<c>BubbleClusterModel.Ripe</c>): any damaging hit bursts it
        /// whole and ripples into every balloon within the ripple's radius.</summary>
        public readonly bool Ripe;

        /// <summary>The centre of the slot the target belongs to (<c>SlotGrid.IndexToWorldPosition</c>), which a
        /// ripe cluster's ripple is measured between: <see cref="Position" /> is where the balloon is drawn, which
        /// a balance tween or a nudge moves off it. A snapshot built without one (<see cref="AtSlotCenter" />)
        /// sits on its slot: this is its <see cref="Position" />.</summary>
        public readonly Vector2 SlotCenter;

        /// <summary>Passthrough so downstream reads stay tidy — null/empty means colourless, exactly as
        /// <see cref="ColorProfile.ColorId" /> does.</summary>
        public string ColorId => Color.ColorId;

        private ShotBalloonSnapshot(
            Vector2 position, float radius, int scoreValue, int hitsRemaining, ColorProfile color,
            BalanceProfile? balance, ShotContactKind contactKind, ItemProfile? item, Vector2Int? staticSlotIndex,
            ShotRewardKind reward = ShotRewardKind.None, int coat = 0, bool ripe = false, Vector2? slotCenter = null)
        {
            Position = position;
            Radius = radius;
            ScoreValue = scoreValue;
            HitsRemaining = hitsRemaining;
            Color = color;
            Balance = balance;
            ContactKind = contactKind;
            Item = item;
            StaticSlotIndex = staticSlotIndex;
            Reward = reward;
            Coat = coat;
            Ripe = ripe;
            SlotCenter = slotCenter ?? position;
        }

        /// <summary>This target with its slot's own centre, for a gather that reads the target's position off its
        /// view: the live board's balloons are rarely drawn exactly on their slots.</summary>
        public ShotBalloonSnapshot AtSlotCenter(Vector2 slotCenter)
        {
            return new ShotBalloonSnapshot(
                Position, Radius, ScoreValue, HitsRemaining, Color, Balance, ContactKind, Item, StaticSlotIndex,
                Reward, Coat, Ripe, slotCenter);
        }

        /// <summary>A poppable/deflectable colour-scoring target — mirrors a live balloon with
        /// <c>IHasColor</c> (streak + colour adoption rules apply).</summary>
        public static ShotBalloonSnapshot ForColorTarget(
            Vector2 position, float radius, string colorId, int scoreValue, int hitsRemaining,
            BalanceProfile? balance = null, ItemProfile? item = null, int coat = 0)
        {
            return new ShotBalloonSnapshot(
                position, radius, scoreValue, hitsRemaining, new ColorProfile(colorId, false, false), balance,
                ShotContactKind.Poppable, item, null, coat: coat);
        }

        /// <summary>A colourless target scored via the flat/streak-breaking tough rule — mirrors
        /// <c>ToughBalloonModel</c> (durable), an Unbreakable (<c>hitsRemaining == int.MaxValue</c>,
        /// forever-deflecting, <paramref name="paysSourceColor" /> true — see <see cref="ColorProfile.PaysSourceColor" />'s
        /// doc). A bubble cluster has its own factory, <see cref="ForBubbleClusterTarget" />. A plain balloon with no
        /// colour lands here too, so it carries its <paramref name="coat" /> as a coloured one does.</summary>
        public static ShotBalloonSnapshot ForToughTarget(
            Vector2 position, float radius, int scoreValue, int hitsRemaining, BalanceProfile? balance = null,
            bool washesProjectileColor = false, bool paysSourceColor = false, int coat = 0)
        {
            return new ShotBalloonSnapshot(
                position, radius, scoreValue, hitsRemaining,
                new ColorProfile(null, false, washesProjectileColor, paysSourceColor),
                balance, ShotContactKind.Poppable, null, null, coat: coat);
        }

        /// <summary>A bubble cluster: colourless, washes the shot's colour on any contact, loses a bubble to each ordinary
        /// hit while the shot flies on, and scores the bubbles it held on every hit, breaking the streak. A
        /// <paramref name="ripe" /> one bursts whole on any damaging hit and ripples into the balloons round it. Mirrors
        /// <c>BubbleClusterModel</c>.</summary>
        public static ShotBalloonSnapshot ForBubbleClusterTarget(
            Vector2 position, float radius, int bubbles, BalanceProfile? balance = null, bool ripe = false,
            int multiplier = 1)
        {
            return new ShotBalloonSnapshot(
                position, radius, bubbles * multiplier, bubbles, new ColorProfile(null, false, true), balance,
                ShotContactKind.PassThrough, null, null, ripe: ripe);
        }

        /// <summary>The golden reward balloon — see <see cref="ForPlatedTarget" />.</summary>
        public static ShotBalloonSnapshot ForGoldenTarget(Vector2 position, float radius, BalanceProfile? balance = null)
        {
            return ForPlatedTarget(position, radius, balance, ShotRewardKind.Golden);
        }

        /// <summary>The disco ball reward balloon — see <see cref="ForPlatedTarget" />.</summary>
        public static ShotBalloonSnapshot ForDiscoTarget(Vector2 position, float radius, BalanceProfile? balance = null)
        {
            return ForPlatedTarget(position, radius, balance, ShotRewardKind.Disco);
        }

        /// <summary>The nuke reward balloon: a plated balloon that dents. Only the shot's ordinary hit dents it: it
        /// deflects and costs a hit, and the last one arms it instead of popping it. A pierce plows it while it has
        /// more than one left and arms it, and a piercing item effect (a bomb's blast, a laser) arms it. Armed, it
        /// deflects every ball and stays on the board. Plain item damage never wears it
        /// (<c>ShotSimulator.ApplyEffectHits</c>). Mirrors <c>NukeBalloonModel</c>.</summary>
        public static ShotBalloonSnapshot ForNukeTarget(
            Vector2 position, float radius, int hitsRemaining, BalanceProfile? balance = null)
        {
            return new ShotBalloonSnapshot(
                position, radius, 0, hitsRemaining, new ColorProfile(null, false, false), balance,
                ShotContactKind.Poppable, null, null, ShotRewardKind.Nuke);
        }

        /// <summary>The heart reward balloon: colourless, scoreless, one hit pops it, the shot's or an item's —
        /// mirrors <c>HeartBalloonModel</c>.</summary>
        public static ShotBalloonSnapshot ForHeartTarget(Vector2 position, float radius, BalanceProfile? balance = null)
        {
            return new ShotBalloonSnapshot(
                position, radius, 0, 1, new ColorProfile(null, false, false), balance,
                ShotContactKind.Poppable, null, null, ShotRewardKind.Heart);
        }

        /// <summary>A poppable rainbow/wildcard target — mirrors a live balloon whose colour is the
        /// reserved <c>GamePalette.RainbowColorId</c> marker (<see cref="IGamePalette.IsRainbow" />).
        /// Scoring pays every board-allowed colour (see <see cref="ShotSimulator.Simulate" />'s
        /// <c>allowedColors</c>); the streak rule depends on the shot's own state (wildcard-buffed,
        /// colourless-deferred, or colour-anchored) — see <c>ShotSimulator.ResolvePopScore</c>.</summary>
        public static ShotBalloonSnapshot ForRainbowTarget(
            Vector2 position, float radius, string colorId, int scoreValue, int hitsRemaining,
            BalanceProfile? balance = null, ItemProfile? item = null, int coat = 0)
        {
            return new ShotBalloonSnapshot(
                position, radius, scoreValue, hitsRemaining, new ColorProfile(colorId, true, false), balance,
                ShotContactKind.Poppable, item, null, coat: coat);
        }

        /// <summary>A collision-only archetype with no score and no balance-grid presence — Phase A's
        /// interactive statics (Deflector/Gatekeeper/Absorber). Balance is always null: statics never
        /// enter the balance grid as movers, so no dynamic stub backs them (see the null-<c>Actor</c>
        /// gating in <see cref="ShotBoardDynamics" />/<see cref="ShotSimulator" />); <paramref name="slotIndex" />
        /// is the actor's REAL grid slot, carried via <see cref="StaticSlotIndex" /> so a pop/deflect can
        /// still address the right cell.</summary>
        public static ShotBalloonSnapshot ForStaticContact(
            Vector2Int slotIndex, Vector2 position, float radius, ShotContactKind kind, int hitsRemaining = 1)
        {
            return new ShotBalloonSnapshot(
                position, radius, 0, hitsRemaining, default, null, kind, null, slotIndex);
        }

        /// <summary>A plated reward balloon: colourless, deflecting every ordinary hit forever
        /// (<c>int.MaxValue</c>, so a pierce plows it and the discharge pops it), and scoreless. Item effects treat
        /// it as an unbreakable: a piercing one (a bomb's blast, a laser) pops it, plain damage never wears it
        /// down. Mirrors <c>PlatedBalloonModel</c>.</summary>
        internal static ShotBalloonSnapshot ForPlatedTarget(
            Vector2 position, float radius, BalanceProfile? balance, ShotRewardKind reward)
        {
            return new ShotBalloonSnapshot(
                position, radius, 0, int.MaxValue, new ColorProfile(null, false, false), balance,
                ShotContactKind.Poppable, null, null, reward);
        }
    }

    /// <summary>Mutable per-simulation copy of a <see cref="ShotBalloonSnapshot" /> — <see cref="HitsRemaining" />
    /// decrements on a deflect; a popped entry is swap-removed from the caller's active count.
    /// <see cref="SlotIndex" /> is copied up front so identity survives both the swap-remove (which
    /// scrambles working-set order) and a null <see cref="Actor" /> (statics have no actor backref to
    /// read it from). <see cref="Actor" /> is null unless the snapshot carries a <see cref="ShotBalloonSnapshot.Balance" />
    /// AND the sim was given a <see cref="ShotBoardDynamics" /> — in which case it is the persistent stub
    /// backing this entry's position/nudge state.</summary>
    internal struct ShotBalloonState
    {
        public Vector2 Position;
        public float Radius;
        public string ColorId;
        public int ScoreValue;
        public int BubbleMultiplier;
        public int HitsRemaining;
        public Vector2Int SlotIndex;
        public ShotContactKind ContactKind;
        public ItemType Item;
        public float ItemSpinDegrees;
        public float ItemSpinRate;
        public bool IsRainbow;
        public bool IsStatic;
        public bool WashesProjectileColor;
        public bool PaysSourceColor;
        public ShotRewardKind Reward;
        // Painted rainbow by this shot's own disco ball pop: mirrors ShotPaintLedger, for the one shot simulated.
        public bool OwnPaint;
        public int Coat;
        public bool Ripe;
        public Vector2 SlotCenter;
        public ShotSimDynamicActor Actor;

        public bool Scoreless => Reward != ShotRewardKind.None;

        /// <summary>Mirrors <c>BalloonModelExtensions.HitsToPop</c> under the coat: a ripe cluster bursts in one.</summary>
        public int HitsUnderCoat => Ripe ? 1 : HitsRemaining;

        public ShotBalloonState(in ShotBalloonSnapshot snapshot)
        {
            Position = snapshot.Position;
            Radius = snapshot.Radius;
            ColorId = snapshot.ColorId;
            ScoreValue = snapshot.ScoreValue;
            BubbleMultiplier = snapshot.ContactKind == ShotContactKind.PassThrough && snapshot.HitsRemaining > 0
                ? System.Math.Max(1, snapshot.ScoreValue / snapshot.HitsRemaining) : 1;
            HitsRemaining = snapshot.HitsRemaining;
            SlotIndex = snapshot.Balance?.SlotIndex ?? snapshot.StaticSlotIndex ?? default;
            ContactKind = snapshot.ContactKind;
            Item = snapshot.Item?.Type ?? ItemType.None;
            ItemSpinDegrees = snapshot.Item?.SpinDegrees ?? 0f;
            ItemSpinRate = snapshot.Item?.SpinDegreesPerSecond ?? 0f;
            WashesProjectileColor = snapshot.Color.WashesProjectileColor;
            PaysSourceColor = snapshot.Color.PaysSourceColor;
            IsRainbow = snapshot.Color.IsRainbow;
            IsStatic = snapshot.StaticSlotIndex.HasValue;
            Reward = snapshot.Reward;
            OwnPaint = false;
            Coat = snapshot.Coat;
            Ripe = snapshot.Ripe;
            SlotCenter = snapshot.SlotCenter;
            Actor = null;
        }
    }
}
