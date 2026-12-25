using System.Collections.Generic;
using BalloonParty.Configuration.Palette;
using BalloonParty.Nudge;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Capabilities;
using UniRx;
using UnityEngine;

namespace BalloonParty.Balloon.Model
{
    internal class UnbreakableBalloonModel : BalloonModelBase, IHasDeflectStamp, IHasScore, IHasScoreColor,
        IResistsPaint, IDeflectsShots, IWriteableFormationMember
    {
        private readonly ColorSource _colorSource;
        private readonly FormationMembership _membership = new();

        public float DeflectStampScale { get; }
        public int ScoreValue { get; }
        public override IReadOnlyList<NudgeOverride> NudgeOverrides { get; }

        public override PressureResponse PushResponse => PressureResponse.RelocateFarthest;

        // A formation member hovers where its formation put it until the formation changes or breaks.
        public override bool IsAnchored => base.IsAnchored || _membership.InFormation.Value;
        public IReadOnlyReactiveProperty<bool> InFormation => _membership.InFormation;
        public Vector2 FormationHeading => _membership.Heading;
        public int FormationId => _membership.FormationId;
        public int OutlineId => _membership.OutlineId;
        public bool Walking => _membership.Walking;

        // Always: EvaluateHit returns Deflect for every non-piercing hit, and there is no durability to
        // spend down.
        public bool DeflectsOrdinaryHit => true;

        internal UnbreakableBalloonModel(
            BalloonModelConfig config, IGamePalette palette = null, IReadOnlyList<string> allowedColors = null)
            : base(config)
        {
            _colorSource = new ColorSource(palette, allowedColors);
            DeflectStampScale = config.DeflectStampScale;
            ScoreValue = config.ScoreValue;
            NudgeOverrides = config.NudgeOverrides;
        }

        public void SetInFormation(bool inFormation)
        {
            _membership.SetInFormation(inFormation);
        }

        public void SetWalking(bool walking)
        {
            _membership.SetWalking(walking);
        }

        public void SetFormationHeading(Vector2 heading)
        {
            _membership.SetHeading(heading);
        }

        public void SetFormationId(int id)
        {
            _membership.SetFormationId(id);
        }

        public void SetOutlineId(int id)
        {
            _membership.SetOutlineId(id);
        }

        public void ResolveScoreAttribution(
            in DamageContext context, IReadOnlyList<string> incompleteColors, IList<ScoreAttribution> results)
        {
            ScoreAttributions.AddRandomPerColor(
                results, _colorSource.Resolve(), incompleteColors, ScoreValue, breaksStreak: true);
        }

        public override HitOutcome EvaluateHit(DamageContext context)
        {
            // Deliberately does not mutate HitsRemaining — no durability state to track.
            if (context.Flags.HasFlag(DamageFlags.Piercing))
            {
                return HitOutcome.Pop;
            }

            return HitOutcome.Deflect;
        }
    }
}
