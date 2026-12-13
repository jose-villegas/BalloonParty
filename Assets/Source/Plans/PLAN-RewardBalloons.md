@page plan_reward_balloons Reward Balloons

# Reward Balloons

> Two rare balloons that pay the player instead of pressuring them. The **golden balloon** comes to a
> purple level, from 15% done, up to three a level: plated in gold, it shrugs off every normal hit and item,
> and only a piercing shot pops it, for a free upgrade card. The **heart balloon** is a heart wrapped in
> bandages that gives a heart back; it comes to purple levels from their start, up to five (an extra heart
> at full health), and to a player who is losing hearts.
>
> **No changes until this plan is actioned.**

---

## Goals

1. **Golden balloon.**
   - On purple (extra-colour) levels, placed when the level is about half done (75% at first; moved to 50% after playtests).
     Added after playtests: every fifth level that isn't purple rolls once (40%) for a single golden balloon,
     at the same completion, whose pop rolls for no other. Since 2026-11-16 (the owner: too rare off bonus
     levels) every such level rolls, at 10% easing off over the run, plus 4% for each level since the last
     one: on average one every 5 levels; later that day (the owner: still harsh) 15% plus 11% a level, about
     one every 3.4. Level 5 always gets that single one, with no
     roll and at 10% completion rather than half: every player sees a golden balloon early, with the
     level still ahead of them. On a purple level its pop used to roll once for another (25%, then 10%);
     since 2026-11-15 (the owner) a purple level rolls for it every 6 lines from 15% done instead, 35%, then
     20%, then 10%: three a level at most, each rarer. Never more than one on the board.
   - Normal hits do nothing: the shot bounces off it as off an unbreakable. Lightning and paint do
     nothing either. A bomb's blast beside it pops it, as it pops an unbreakable (since 2026-11-15, the
     owner; it first did nothing, so a bomb couldn't hand out the card).
   - A piercing shot pops it: a cruise-earned pierce or a Snipe lance. It is plowed and shatters at
     the shot's next wall bounce, as an unbreakable is.
   - A laser beam pops it too (added after playtests): the beam's damage carries `DamageFlags.Beam`.
   - Popped, it gives a **free upgrade card**, kept for the run, shown with the card reveal.
   - It still looks like a balloon (body and knot, unlike the unbreakable's sphere), plated in metallic
     gold: plates wrapping it, each catching the light on its own, with glitter where the speculars land.
2. **Heart balloon.**
   - A heart-shaped balloon with cloth ribbons wrapped over it like bandages.
   - Any pop gives back one heart, up to the maximum. It pops like a plain balloon (any hit, items too).
   - On a purple level it rolls every 6 lines from the level's start, at full hearts too: 40%, then 30%,
     20%, 12% and 6%, so five at most, each rarer (2026-11-15, the owner; it was a schedule of three at 30%,
     60% and 90% done). Popped there,
     it gives an extra heart past the maximum, with no design cap; a level-up refill keeps extras, a retry starts
     the hearts over. The roll while hurt is off there.
   - On any other level it comes while the player is missing hearts: the fewer left, the likelier. Never
     at full hearts.
3. Both are colourless: they never count toward a colour's goal, and never break or feed the streak.

## How it fits

| Piece | Where | What |
|---|---|---|
| `BalloonType.Golden`, `BalloonType.Heart` | `Balloon/Type/BalloonType.cs` | Appended at the end: the names are a telemetry wire contract, the values must stay dense. `SimpleGold` already names the gold-band plain balloon, hence `Golden` |
| `GoldenBalloonModel` | `Balloon/Model/` | A `BalloonModelBase` of its own, not an `UnbreakableBalloonModel` (that would pull it into formations and roaming). `EvaluateHit`: a laser's `Beam` pops; a hit with `Piercing` and `DirectHit` pops; any other projectile hit deflects; an item hit is `HitOutcome.None`. `IDeflectsShots`, `IResistsPaint`, colourless |
| `HeartBalloonModel` | `Balloon/Model/` | A colourless one-hit balloon, `IResistsPaint` |
| `IsTough` | `Shared/Extensions/BalloonModelExtensions.cs` | Covers the golden balloon, so a piercing shot plows it and the projectile's telegraph and sweep see it |
| `RewardBalloonService` | `Balloon/Reward/` | Plain C#. Asked once per clock line, it reads the level's completion and the hearts and says which balloon is due, if any. It tracks which one is on the board through the leave callback, rolls for another golden balloon on its pop (read from `ActorHitMessage`), starts the golden balloons over on each new level, `IRunResettable`. It only offers a type the catalogue has an entry for |
| `IRewardBalloonRequests` | `Balloon/Reward/` | `TryTakeDue(out type)` and `Placed(type)`, which returns the callback for when the balloon leaves the board. `BalloonSpawner` asks before the reinforcements, so the balloon takes one of the line's places, outside the level's caps and counts, its own entry found with `FindEntry` and prewarmed to one. It deals first, so a crowded line drops something else; one that still had no room leaves the balloon due for the next line |
| `LevelCompletion` | `Game/Level/` | A 0–1 fraction computed from `ILevelProgress` when asked: each colour's confirmed points, capped at the requirement, over the requirement times the colours |
| `IPlayerHealth.Max` | `Game/Health/` | The heart cap, so the missing hearts and the heal agree on it |
| `BalloonTypeExtensions.IsReward` | `Shared/Extensions/` | Golden and Heart. The level's pick list skips them, so no level mix brings one |
| `IFreeCardGrant` | `Game/Upgrades/RunUpgrades.cs` | `GrantFreeCard(noCardLeft)`: deals one dealable card on the level's seed, holds it, and publishes `UpgradeCardHeldMessage`, so the card reveal plays it. A retry of the level it was won on gives it back; won while the level-up hand is up, it waits for the pick. With every card at its limit it deals Raise the Bar past its own limit; only when nothing at all can be dealt, then or once the pick is held, does it call `noCardLeft`, and the golden balloon gives a heart instead |
| `RewardBalloonPayout` | `Balloon/Reward/` | Reads the reward balloons' pops from `ActorHitMessage` and pays them: the golden one's card (or heart), the heart balloon's heart |
| `IPlayerHealing` | `Game/Health/` | `Heal(amount)` on `PlayerHealthController`, up to `IPlayerHealth.Max` without trimming extras, and `HealPastMax(amount)` for a purple level's heart |
| `IRewardBalloonSettings` | `Configuration/Balloons/` | The tuning below, a block on `BalloonsConfiguration` |
| Shot solver | `Solver/` | `ShotBoardGather` builds a target for both (today it would see neither); the golden one deflects unless pierced, and a piercing item effect (a bomb's blast, the laser) pops it as it pops an unbreakable |

```mermaid
sequenceDiagram
    participant Lvl as LevelController
    participant Rwd as RewardBalloonService
    participant Spw as BalloonSpawner
    participant Hit as ProjectileHitResolver
    participant Pay as RewardBalloonPayout
    participant Up as RunUpgrades
    Spw->>Rwd: a clock line asks what is due
    Rwd->>Lvl: reads the completion, 0.15 on a purple level
    Rwd-->>Spw: the golden balloon
    Spw->>Rwd: placed, with a callback for when it leaves
    Hit->>Hit: a piercing shot plows it, shatters it at the wall
    Hit->>Pay: golden balloon popped
    Pay->>Up: grant a free card
    Up->>Up: deal and hold it, the reveal plays it
    Spw->>Rwd: every 6 lines once it has left, a roll for the next, 20% then 10%
    Rwd-->>Spw: a won one
```

## Tuning (`IRewardBalloonSettings`)

| Setting | Start at | Meaning |
|---|---|---|
| `GoldenAtCompletion` | 0.5 | The completion an ordinary level's won golden balloon comes at |
| `PurpleRollEveryLines` | 6 | Lines between a purple level's reward rolls, each kind on its own count |
| `PurpleGoldenAtCompletion` | 0.15 | The completion from which a purple level rolls for golden balloons |
| `PurpleGoldenChances` | 0.35, 0.2, 0.1 | Each roll's chance at the next golden balloon on a purple level; the count caps it |
| `PurpleHeartChances` | 0.3, 0.15, 0.06 | The same for heart balloons, from the level's start |
| `OrdinaryGoldenEveryLevels` | 1 | Off a purple level, every this many levels rolls for a single golden balloon (0 is off) |
| `OrdinaryGoldenChance` | 0.15 | That roll's chance at the sure level |
| `OrdinaryChanceHalvedAfterLevels` | 20 | How the ordinary chance eases off: halved this many levels past the sure level, a third at twice that (shared with the disco ball) |
| `OrdinaryChanceGrowthPerLevel` | 0.11 | Soft pity: each level since the last golden balloon adds this to the roll (shared with the disco ball) |
| `SureGoldenLevel` | 5 | A level that always brings a single golden balloon, with no roll (0 for none) |
| `SureGoldenAtCompletion` | 0.1 | The completion that level's golden balloon comes at |
| `HeartChanceMissingOne` | 0.0053 | Chance per second of play of a heart balloon while one heart is missing, rolled on each line for the seconds since the one before |
| `HeartChanceMissingTwo` | 0.016 | The same with two missing (one heart left) |
| `DiscoPityEveryCompletion` | 0.15 | An ordinary level that lost its disco roll rolls again each time this much more of it is done |
| `DiscoPityChancePerStep` | 0.02 | The chance of the first of those rolls; the second has twice it, the third three times |
| `HeartCooldownSeconds` | 17 | Seconds of play after a heart balloon before another can come |
| `HeartChanceHalvedAfterLevels` | 12 | Every heart roll, a purple level's too, eases off over the run: halved this many levels in, a third at twice that |
| At most one of each on the board | | A second one waits until the first is gone |

Off a purple level, full hearts never roll one, so the heart balloon is help, not loot. A purple level
rolls for them regardless, as part of that level's reward. A level ends with it unpopped and it's gone
with the board, like any balloon.

## The looks

- **Golden:** a balloon, built from the tough balloon's prefab (body, knot, the baked shadow; its shine
  sprites switched off, see "The highlight is the body's own"), so it reads as one of the balloons and not as an unbreakable. Its body is
  `Balloon/GoldenBalloon.shader`: the tough balloon's sphere projection and scene light, plated in
  gold. The plates are even hexagons over the sphere, crowding toward the rim like tiles on a ball.
  They are even on purpose: irregular Voronoi plates read like the tough balloon's cracks. The plates
  are thick and stand apart: toward the rim each shows its side wall, each casts a shadow into the
  gaps, and the balloon's orange rubber shows at the bottom of the gaps, lit as one smooth sphere with its
  own gloss, so it reads as a balloon wearing the plates. Each plate is bevelled at its edges and held
  by two domed bolts, at its top and bottom corners, which gives it relief. Each is also tilted a little and wobbles slowly, so it shades, reflects the horizon and
  glints on its own as the light moves, and the glitter (`Include/Glitter.cginc`) is
  gated by the glint, so it sparkles only where the light catches. The knot is dark gold. Checked
  in the Editor at noon and at night.
- **Heart:** a heart-shaped balloon body, drawn by `Tools/art/make_heart_balloon.py` and lit like the
  others (`SpriteDiffuse`), red. Its volume is baked in: the heart is inflated from a height map, so
  each lobe rounds off and the cleft and the tip fall into shade. Two cream cloth strips wrap across
  it below the lobes, slightly frayed, tied in a knot on the right lobe; they are children of the
  sway pivot, so they sway with the balloon. Its highlight is its own: the round balloons' shine is an
  arc drawn for a circle and swung round the balloon's centre, which a heart's outline doesn't follow,
  so `Balloon/HeartShine.shader` lights the highlight from the heart's normals (baked from the same
  height map) toward the scene light. It lands on each lobe at noon and follows the light round,
  with the round shine's night response. Checked in the Editor at noon and at night.

## The highlight is the body's own

The owner, playing on his phone: "the numbers on the nuke are impossible to read when the highlight is coming from
below", and then: "an issue i have right now with the highlights over the gift balloons (except heart) is that it
makes the shapes seem smooth so we lose the relief and bumps we added to the balloon texture".

The golden balloon, the disco ball and the nuke are variants of the plain balloon's prefab, which lays two smooth
shine sprites over the body (`ShinePivot/Shine` and `Shine (1)`, `Sprite/LightDriven`, sorted above the body and
swung round it by the light). Over a body whose shader draws plates, mirrors and dents they flattened it into a
smooth ball, and with the light from below (dusk and night: the light's direction is the time of day) they lay over
the nuke's counter. On these three prefabs the two sprites are now off (their GameObjects inactive) and out of
`BalloonView`'s sprite layer list, so nothing enables, hides or sorts them; only that list ever touched them. The
heart keeps its own shine (`HeartShine`), and the plain, tough and unbreakable balloons keep theirs.

The highlight is each body shader's own sheen and glint, which already followed the light (its direction sampled
once at the balloon's centre, in the vertex stage) and broke along the relief. They were tuned as an accent under
the sprite; they now carry the whole highlight, so they are broader and stronger. No shader code changed, only
numbers, so the cost is two sprites fewer a gift balloon and nothing more a pixel.

| Body | Was | Is |
| --- | --- | --- |
| Golden | sheen 0.5 at power 5, glint 2.4 at power 24 | sheen 1.3 at power 4.5, glint 4.5 at power 12 |
| Disco | sheen 0.6 at power 6, flash 2.5 at power 40 | sheen 1.25 at power 4, flash 3.6 at power 28 |
| Nuke | sheen 0.35 at power 5, glint 0.9 at power 10 | sheen 0.8 at power 4, glint 1.8 at power 9 |

Measured on stills of each at four light directions (the mean of a pixel's brightest channel over the half of the
face toward the light; in brackets the share of the face within a tenth of white):

| Body | With the sprites | Sprites off, old numbers | Now |
| --- | --- | --- | --- |
| Golden | 0.80 to 0.87 (0.26 to 0.38) | 0.57 to 0.75 (0.14 to 0.24) | 0.66 to 0.77 (0.29 to 0.37) |
| Disco | 0.80 to 0.86 (0.23 to 0.30) | 0.56 to 0.75 (0.08 to 0.20) | 0.72 to 0.80 (0.22 to 0.32) |
| Nuke | 0.75 to 0.80 (0.24 to 0.30) | 0.39 to 0.55 (0.10 to 0.19) | 0.49 to 0.64 (0.18 to 0.27) |

The bright share of the face is back where it was on the golden balloon and the disco ball; the mean stays a little
under, because the gaps and the grout between the plates now show dark where the sprite laid a haze over them. The
nuke is left further under on purpose: its old highlight was mostly its own green rays' light on the sprite (the
sprite does not leave the balloon's own light out; the body does), and lead pushed that bright reads as chrome.

Left as it is: a body leaves its own rays' light out by asking the light field which light is strongest at its
centre. While that is its own, which it is unless a stronger light stands as near, the body falls back to the
board's light, so a weaker neighbour's light (another gift balloon's rays beside it) neither tints it nor turns its
highlight: in the stills another gift balloon stood over and under each, and the highlight stayed with the board's
light. The sprite did answer those. Giving the body that back needs the field to say more than one light a place.

## Phases

1. **Reward hook.** `LevelCompletion`, `RewardBalloonService`, `IRewardBalloonRequests`,
   the spawner's consumption and prewarm, the settings. Tests for completion, the 75% trigger once
   per level and only on purple, the heart chance by missing hearts and the cooldown.
2. **Golden balloon.** Type, model, `IsTough`, item immunity, a placeholder prefab (a gold retint
   of the unbreakable, replaced in phase 3), `IFreeCardGrant` and the reveal, sound and pop colour, solver parity.
   `BalloonModelFactory` must map `Golden` before its catalogue entry goes in: it throws for an
   unmapped type, after `Placed`, which would leave the balloon counted on the board for the rest of
   the run. The spawn-balloon cheat lists every type, so it needs to route reward types through the
   service or leave them out. The card grant goes on the pop, never on the leave callback, which a
   board clear and a level change fire too. Tests
   for every hit path (projectile, pierce, bomb, laser, lightning, paint) and the grant.
3. **Golden look.** The gold-plate shader with glint-gated glitter, its material, and the prefab
   rebuilt as a balloon from the tough balloon's.
   In-editor check at noon and night, frames sent for sign-off.
4. **Heart balloon.** Type, model, the heal, the heart sprite and bandage strips, prefab, sound.
   Tests for the heal cap and that only a missing heart brings it.
5. **Docs and measure.** READMEs (Balloon, Type, Spawner, Upgrades, Health), the bots on a forced
   purple level and on a low-heart run, a device build.

Each phase follows the per-phase review: implement, architect, test-everything and reviewer, then
fixes, then sign-off.

## Measured

The playtest bot's average player (`Tools/playtest/`, `--purple` and `--hearts`), in the Editor. It is
a model of a player, not a person, so these numbers are for comparing tunings.

| Session | Golden placed / popped | Heart placed / popped | How it went |
|---|---|---|---|
| The seed's first purple level (15), 3 hearts | 1 / 0 | 3 / 2 | Level 15 won in 102 s with 2 hearts lost, game over 18 s into level 16 |
| Its first purple level (13), 2 hearts | 1 / 0 | 2 / 1 | Game over on level 13 after 83 s |
| One heart from level 1, 7 minutes | 0 / 0 | 0 / 0 | The level-up refills had all 3 hearts back by level 3; no heart lost up to level 10 |

What it says:
- The heart balloon comes where it's meant to, on a hard level after mid-level losses, and the average
  player catches most of them (3 of 5).
- Early on, the level-up refill heals faster than a heart balloon arrives, so a low-heart start barely
  sees one. That's fine: by then the help isn't needed.
- The golden balloon arrives on time, but the average player never broke it: only a piercing shot does,
  and this player doesn't seek one out. Whether that's too hard for a casual player is open (below).

## Open

- Whether the golden balloon should be easier to break for a player who doesn't hunt pierces. The
  average bot left it standing on both purple levels it played. Since then a laser beam breaks it too,
  it comes at half done, and the bots aim for it.

- Whether the card reveal should say where the card came from ("golden balloon!") in a heads-up.
- Whether a heart balloon should also drift, to make catching it a small skill test; it sits still
  in this plan.
- Before a third reward balloon: give the reward prefabs their own empty `RewardBalloonVariant` (the golden
  one borrows the tough variant and the heart the simple one, both doing nothing there), and let
  `RewardBalloonPayout` keep one map of the balloons it has paid instead of a field per type.
