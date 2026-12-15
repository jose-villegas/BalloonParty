using System;
using System.Collections.Generic;
using BalloonParty.Configuration.Palette;
using BalloonParty.Projectile;
using BalloonParty.Projectile.Buffs;
using BalloonParty.Projectile.Model;
using BalloonParty.Shared.Extensions;
using BalloonParty.Shared.Messages;
using Cysharp.Threading.Tasks;
using MessagePipe;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using BalloonParty.Configuration.Items;

namespace BalloonParty.Item.Snipe
{
    /// <summary>
    ///     Handles the Snipe item: arms the shot that popped the holder as a piercing lance — it plows through
    ///     balloons like a cruise-earned pierce, but without entering cruise (so it skips cruise's
    ///     per-shield speed tap) — and grants a single, non-stacking multiplicative
    ///     <see cref="ProjectileBuffId.Speed" /> buff. A rainbow-balloon host also arms the shared
    ///     <see cref="ProjectileBuffId.RainbowShield" /> buff. Both buffs ride the pierce and end together
    ///     when the shared pierce-discharge fires (the plow-then-shatter mechanic itself lives in the
    ///     projectile's hit/motion resolvers, not here). A pickup landing on an already-piercing shot is
    ///     banked whole and activates at that discharge instead — two pierces can't overlap, so the grant
    ///     is saved, not wasted. Non-damaging: no damage, no shield change.
    /// </summary>
    internal class SnipeItemHandler : IBalloonItem, ISnipeArmer, IStartable, IDisposable
    {
        private readonly IItemConfiguration _itemConfig;
        private readonly IGamePalette _palette;
        private readonly ItemEffectPlayer _effectPlayer;
        private readonly IProjectileBuffs _buffs;
        private readonly IProjectileRegistry _projectiles;
        private readonly ISubscriber<PierceDischargedMessage> _dischargedSubscriber;
        private readonly IReadOnlyList<ISnipeLanceArming> _lanceArmings;

        private IDisposable _dischargedSubscription;

        public ItemType Type => ItemType.Snipe;

        [Inject]
        internal SnipeItemHandler(
            IItemConfiguration itemConfig,
            IGamePalette palette,
            ItemEffectPlayer effectPlayer,
            IProjectileBuffs buffs,
            IProjectileRegistry projectiles,
            ISubscriber<PierceDischargedMessage> dischargedSubscriber,
            IReadOnlyList<ISnipeLanceArming> lanceArmings)
        {
            _itemConfig = itemConfig;
            _palette = palette;
            _effectPlayer = effectPlayer;
            _buffs = buffs;
            _projectiles = projectiles;
            _dischargedSubscriber = dischargedSubscriber;
            _lanceArmings = lanceArmings;
        }

        public void Start()
        {
            _dischargedSubscription = _dischargedSubscriber.Subscribe(TrySpendBankedCharge);
        }

        public void Dispose()
        {
            _dischargedSubscription?.Dispose();
        }

        public UniTask Activate(ItemActivationContext activation)
        {
            var settings = _itemConfig[ItemType.Snipe];
            var isRainbowHost = _palette.IsRainbow(activation.Balloon.GetColorId());

            // Activation runs a frame after the pop: if the ball that popped the holder is already gone,
            // the lance arms the current ball instead of being lost, as it always armed the next shot.
            var shot = (_projectiles.ShotOrCurrent(activation.DamageContext.Projectile)
                ?? _projectiles.ShotOrCurrent(null)) as IWriteableProjectileModel;
            if (shot != null && !TryBank(shot, isRainbowHost))
            {
                ArmFreshLance(shot, isRainbowHost);
            }

            _effectPlayer.Play(settings, activation.WorldPosition, activation.Balloon.GetColorId());
            return UniTask.CompletedTask;
        }

        // The Sharpshooter card's ball, armed as it loads: the same lance a pickup gives the ball still in the
        // thrower, so it plays, scores and draws its pencil line exactly as that one does.
        public void Arm(IWriteableProjectileModel shot)
        {
            ArmFreshLance(shot, isRainbowHost: false);
        }

        // A plain lance earned in flight with no pickup behind it (the meadow's mushroom chain): armed where the
        // ball is, its pencil line starting at the point it was earned. The chain only arms a ball that is not
        // piercing: a lance bounces off no mushroom.
        public void ArmAt(IWriteableProjectileModel shot, Vector3 at)
        {
            ArmLance(shot, _itemConfig[ItemType.Snipe].Snipe.SpeedBuffMultiplier, isRainbowHost: false);
            foreach (var arming in _lanceArmings)
            {
                arming.OnLanceArmedAt(shot, at);
            }
        }

        // Two pierces can't overlap, so a grant landing on an already-armed shot is BANKED whole
        // — pierce, speed and rainbow together — and activates at the discharge that spends the
        // current pierce (TrySpendBankedCharge). Granting the speed buff here instead would
        // compound it onto the ramp the running pierce already earned. False, with nothing banked, for a
        // shot that is not piercing: that one is armed. The Snipe keeps no limit on banked charges.
        private static bool TryBank(IWriteableProjectileModel shot, bool isRainbowCharge)
        {
            if (!shot.IsPiercing.Value)
            {
                return false;
            }

            if (isRainbowCharge)
            {
                shot.Flight.BankedRainbowPierceCharges++;
            }
            else
            {
                shot.Flight.BankedPierceCharges++;
            }

            return true;
        }

        // The discharge spent the pierce but SpendPierce kept the shot armed for a banked charge (so the
        // level-up hold keyed off IsPiercing never releases mid-flight) — activate that saved pickup now.
        // A shot that died on the discharge wall has already overspent its shields: its charges die with
        // it, matching "piercing re-arms as long as the projectile still has shields".
        private void TrySpendBankedCharge(PierceDischargedMessage discharge)
        {
            if (discharge.Projectile is not IWriteableProjectileModel shot || shot.ShieldsRemaining.Value < 0
                || !shot.IsPiercing.Value)
            {
                return;
            }

            var flight = shot.Flight;
            var isRainbowCharge = flight.BankedRainbowPierceCharges > 0;
            if (isRainbowCharge)
            {
                flight.BankedRainbowPierceCharges--;
            }
            else if (flight.BankedPierceCharges > 0)
            {
                flight.BankedPierceCharges--;
            }
            else
            {
                return;
            }

            ArmLance(shot, _itemConfig[ItemType.Snipe].Snipe.SpeedBuffMultiplier, isRainbowCharge);
            foreach (var arming in _lanceArmings)
            {
                arming.OnLanceRearmed(shot, discharge.Position);
            }
        }

        private void ArmFreshLance(IWriteableProjectileModel shot, bool isRainbowHost)
        {
            ArmLance(shot, _itemConfig[ItemType.Snipe].Snipe.SpeedBuffMultiplier, isRainbowHost);
            foreach (var arming in _lanceArmings)
            {
                arming.OnLanceArmed(shot);
            }
        }

        // IsPiercing may already be true here — a banked charge re-arms a shot the discharge deliberately
        // left armed — and the write is idempotent either way (ReactiveProperty dedupes, so no subscriber
        // sees a spurious edge).
        private void ArmLance(IWriteableProjectileModel shot, float speedBuffMultiplier, bool isRainbowHost)
        {
            shot.IsPiercing.Value = true;

            // Non-stacking: while a speed buff is already riding the shot a second lance only re-arms the
            // (idempotent) pierce, it doesn't compound the speed. Once the pierce is spent the buff is
            // gone, so a later Snipe grants afresh.
            if (!shot.HasBuff(ProjectileBuffId.Speed))
            {
                _buffs.Apply(shot, new ProjectileBuff(
                    ProjectileBuffId.Speed, speedBuffMultiplier, BuffModifierOp.Multiplicative,
                    new PierceEndedEndCondition(shot.IsPiercing)));
            }

            // A rainbow host turns the lance iridescent: it scores colour-agnostically and rainbow-converts
            // popped balloons' neighbours as it pierces (the shared RainbowShield-buff path), and its
            // discharge blooms a colour conversion scaled by the toughs it plowed. Tied to the pierce, so
            // it ends with the discharge alongside the speed buff.
            // Applied unguarded, unlike the speed buff: RainbowShield is a flag (value 0), so a second
            // instance can't compound the way a multiplier would — while skipping it left the lance riding
            // whatever grant landed FIRST, and a rainbow Shield item's is ended by a plain wall bounce
            // (WallBounceEndCondition), clipping the iridescence long before the pierce it belongs to.
            // Redundant instances simply expire together. This also matches the solver, which tracks the
            // wall-ended and pierce-ended grants as two independent flags (ShotFlightState).
            if (isRainbowHost)
            {
                _buffs.Apply(shot, new ProjectileBuff(
                    ProjectileBuffId.RainbowShield, 0f, BuffModifierOp.Flat,
                    new PierceEndedEndCondition(shot.IsPiercing)));
            }
        }
    }
}
