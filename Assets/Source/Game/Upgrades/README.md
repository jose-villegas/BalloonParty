# Game/Upgrades

Upgrade cards: the run's source of power. Every few level-ups a hand of cards is dealt and one card
is taken, which stays for the rest of the run. For now the level-up takes the hand's first card in play and
names it in the tooltip; the pick screen that lets the player choose is switched off because it
stopped play (see `UI/LevelUp/README.md`). Pressure grows with level (the
spawn clock, the level budget); power grows only with the player's picks. The ball cap in
particular never rises with level, only through a card.

## Components

| File | Responsibility |
|---|---|
| `IWeaponStats` | The run's weapon after its cards: `MaxBallsInFlight`, `ReloadSeconds` (the reload while another ball flies), `IdleReloadSeconds` (the near-instant one with nothing flying, which no card changes), `StartingShields`, `ExtraItemChance`, `SnipeChance`, `RewardBalloonOdds`. Each value is the configured base (`IProjectileFlightConfig`) plus every card held. Read these, not the flight config, wherever a card can change the value |
| `IUpgradeDraft` | The cards side: `Offer` (the hand of the level-up being presented, empty when none is pending or it deals none), `BonusCard` (the current attempt's bonus card, or null), `StacksOf(card)`, `LimitOf(card)` (its `MaxStacks` plus what held Raise the Bar cards add), and `Pick(slot)`, which stages a card of the hand as the level-up's pick |
| `RunUpgrades` | Implements both, plus `Game/Run`'s `IBonusCardSource`, `IFreeCardGrant`, `IRunResettable` and `IStartable` (it follows `ILevelProgress.Phase`). Its own `IHeldCards` is what the run save records. Holds the stack count per card and the bonus card, and recomputes the weapon when either changes |
| `IFreeCardGrant` | `GrantFreeCard(noCardLeft)`: a card won in play, the golden balloon's (`Balloon/Reward/README.md`). See "Free cards" below |

The deck and its rules are `IUpgradeSettings` (authored in `RunConfig` as `Upgrades`, and registered
on its own so `RunUpgrades` depends on the deck alone): `CardEveryLevels` (2), `CardsOffered` (3)
and `Cards`, each with a kind, title, description, a per-stack `Amount`, `MaxStacks` and a deal
`Weight`.

The run's first card is the deck's `DealtFirst` card, Sharpshooter, whatever deals it: the first
level-up's hand leads with it (in its first slot, the one the level-up takes), a golden balloon's free
card is it, and a bought retry's bonus card lends it. It goes by the cards the run holds, not by which
deal comes first: while the run holds none, every deal brings it, so a lent bonus card leaves the next
level-up to deal it again. Once the run holds a card, every deal is by weight. A fresh run starts over.

## The cards

| Kind | What one stack does | Read by |
|---|---|---|
| `BallCap` | +`Amount` balls in flight at once (rounded) | `ThrowerReload.HasFreeSlot`, and the projectile pool, which `ThrowerController` tops up on the next load |
| `FasterReload` | The reload while another ball flies × (1 − `Amount`); stacks multiply, and the total never drops below 10% of the base. The idle reload, with nothing flying, is already near-instant and stays as it is | `ThrowerReload.Restart` |
| `Shield` | +`Amount` starting shields on every ball (rounded) | `ThrowerController.LoadProjectile`, the shield-chain planner in `ItemAssigner`, and the shot solver (`ShotBoardGather.Gather`'s `startingShields`, passed by the Fire Best Shot cheat and the Shot Solver window) |
| `RaiseLimits` | +`Amount` to every other card's limit (rounded), so a card at its limit is dealt again. Dealt only once some card has reached its limit, and likelier the more have: its weight counts once for every card at its limit (`DealWeight`). Never the ad's bonus card (that lasts one attempt, with no room to grow into). Its own limit is its `MaxStacks`, except once every card is at its limit: then it is dealt past it, by a level-up's hand and by a golden balloon alike, so a full deck still deals, and each one makes room in every other card again (`RunUpgrades.HasRoom`; the pick screen reads it as one over what is held). Raise the Bar in the deck: +1 a stack, 2 stacks, half the others' weight | `RunUpgrades.LimitOf`, which the deal, the pick and the pick screen's `held/limit` label read |
| `ItemOdds` | On every item roll (the initial board fill included), each item the level holds gets a chance of `Amount` × its `ExtraItemShare` (`ItemConfiguration`) at an extra copy: 1 for the Shield, down to 0.25 for the Snipe, so strong items grow slower. The whole part always lands; the fraction is a chance; the level's caps still hold | `ILevelParameters.FillExtraItems`, placed by `ItemAssigner` |
| `SnipeChance` | +`Amount` chance that each ball the thrower loads starts armed as a Snipe lance; the total never passes 1. Sharpshooter in the deck: 1% a stack, 3 stacks, three times that on a purple level, raised by pity while the player is in trouble, and no roll for `SnipeCooldownSeconds` (8 s) after a hit. See "Sharpshooter" below | `ThrowerController.LoadProjectile`, through `SnipeChanceRoll` (`Item/Snipe/`) |
| `RewardOdds` | Every roll that brings a reward balloon (golden, heart, disco, nuke) has its chance × (1 + `Amount`), up to certain: the ordinary level's roll, the purple level's rolls, the heart's roll while hurt and the nuke's roll on each line. A sure one stays sure. Stacks add, so three stacks are × 1.75. Party Favors in the deck: 25% a stack, 3 stacks, its icon a gift box | `RewardBalloonService` (`Balloon/Reward/`), through `IWeaponStats.RewardBalloonOdds` |

Every card is read live, so a held card applies from the next ball loaded and the next item roll.

Wherever a card is named (the pick screen, the reveal's ribbon, the tooltips), its title starts with a
hand-drawn icon for its kind: `UpgradeCardText.Title` writes it as a TextMeshPro sprite from the `CardIcons`
sprite asset, tinted with the text, before the title in the player's language (`card.<UpgradeKind>.title`
in the string tables; the description is `.description`). The card's `Title` in `RunConfig` stays its
identity, which the run save records. The icons are drawn by `Tools/art/make_card_icons.py` and built into
the sprite asset by Tools > BalloonParty > Upgrades > Build Card Icons (`CardIconSpriteAssetBuilder`). A
new kind needs its icon drawn and named there too; an EditMode test fails until it is.

### Sharpshooter

The run's first golden balloon teaches it: once that balloon has turned away
`IAssistSettings.FirstGoldenSnipeAfterDeflects` (3) of the shot's hits, the next ball loaded is a Snipe
lance whatever the card's chance, with no cooldown in the way (`Item/Snipe/GoldenSnipeGift` calls
`ISnipeGuarantee.GuaranteeNext` on `SnipeChanceRoll`). The player sees the lance pop what bounced their
shots. It counts only that first golden balloon, comes once a run, and a retry keeps it given.

The run's first bonus level has a hard pity: once `IAssistSettings.FirstBonusSnipeAtCompletion` (0.8) of the
level is done, if the player hasn't popped a golden balloon or disco ball on it (only piercing pops either) and one
still stands, the next ball loaded is a Snipe lance the same way (`Item/Snipe/BonusSnipeGift`), so the level
doesn't end with them out of reach. Once that level; a retry plays it again and can give it again.

Winning the card shows it too: the first time the run gets Sharpshooter (a level-up's pick or a golden
balloon's free card, so an `UpgradeCardHeldMessage`), the next ball loaded is a Snipe lance the same way
(`Item/Snipe/SharpshooterSnipeGift`). The card an ad lends for one retry isn't won and doesn't count. Once a
run, and a retry keeps it given.

The roll happens once per ball, the moment the thrower loads it (`SnipeChanceRoll.TryArm`), which is also
when its reload starts. After a hit no load rolls for `IUpgradeSettings.SnipeCooldownSeconds` (8 s of game
time, on `RunConfig`'s upgrades block), so rapid fire can't chain lances; a miss starts no wait. The card's
chance is low on purpose: each ball loaded without a Snipe while the player is in trouble (low hearts or a
dangerous board) raises the next ball's chance (`IAssistSettings.SnipePity`, see `Game/Assist/README.md`), so
the lance comes when it's needed rather than when the player is already winning. On a purple (extra-colour)
level the card's chance is tripled (`IUpgradeSettings.PurpleLevelSnipeChanceScale`, 3): one stack rolls 3% a
ball, three stacks 9%, since that level's golden balloons are armoured and the lance is what cracks them. For
20 s of game time after a nuke goes off the chance is also times 1.5 (`NukeAftermathSnipeChanceScale`,
`NukeAftermathSnipeSeconds`; `Item/Snipe/NukeAftermath`), a slight lift while the board refills, on top of the
purple level's scale. A hit arms the ball the way a Snipe pickup arms the ball still in the thrower
(`ISnipeArmer`, implemented by `SnipeItemHandler`): it pierces, carries the Snipe's speed buff, and its
pencil line starts at the muzzle when it fires. So it plays, scores and discharges like any Snipe lance,
and the thrower's "ready" heads-up reads it as armed through `IsPiercing`. While it waits in the thrower it
doesn't count as piercing for `IActiveProjectilePierce` (`Projectile/Controller/`): the pierce loop and the
Pierce heads-up start when it fires, as they do for a ball armed in flight.

A hit also drops a white light from the sky onto the cannon, trailing white smoke and a wake through the
clouds, and where it lands a burst shoves the field aside and a whirlwind plays around the cannon (`Thrower/SnipeWhirlwindView`, see `Thrower/README.md`), while the ball slides out to the muzzle:
the roll has already landed, and they announce it before the ball can be fired. It plays on top of the ball's own Snipe look.

The roll comes before `ProjectileLoadedMessage`, so everything that reads the loaded ball sees the lance,
the bots included: the shot solver seeds a ball armed in the thrower as piercing (`ShotBoardGather.SeedFor`,
see `Solver/README.md`). A ball that already pierces is never rolled for. The draw is `Random.value`, not
seeded, like the reward balloons' rolls.

## A level-up's hand

The hand follows the level-up phase (`Game/Level/README.md`):

```mermaid
stateDiagram-v2
    [*] --> Closed
    Closed --> Open: Pending on a card level-up
    Open --> Staged: Pick a slot
    Staged --> Closed: Transitioning, the pick is held
    Open --> Closed: Playing, the level-up was aborted
    Staged --> Closed: Playing, the pick is dropped
    Open --> Closed: ResetRun
    Staged --> Closed: ResetRun
```

| Phase change | What happens to the hand |
|---|---|
| `→ Pending` | Opens: deals the hand for entering `Level + 1`, or nothing on a level-up that deals no cards |
| `Pick(slot)` | Stages that card. Rejected when no hand is open, a pick is already staged, or the slot is outside the hand |
| `→ Transitioning` | The level has advanced: the staged card is held, and the hand closes. A held card is announced with `UpgradeCardHeldMessage` (the card and its stacks now), which the card reveal queues (`Game/CardReveal/README.md`) |
| `→ Playing` | Reached from `Pending` only when the level-up is aborted (a loss became certain mid-beat): the hand and any pick are void |
| `ResetRun` | The hand and any pick are void |

So a card is held only once the level that dealt it is completed. That is what lets a retry keep
"the cards held when the level started" without a snapshot: the cards held at a loss are always the
ones held when the lost level began.

A level-up deals cards when `(newLevel − 1)` is a multiple of `CardEveryLevels`: with 2, entering
levels 3, 5, 7 and so on. For now every level-up passes in play, and a card level-up takes the hand's first card, already the
first draw by weight (see `UI/LevelUp/README.md`).
0 turns cards off.

The hand is drawn by weight (`WeightedPickExtensions.PickWeightedIndex`), without repeats, from the
cards not yet maxed and not zero-weight; fewer are dealt when fewer are left, and none once every
card is maxed. The draw is seeded from the level's seed (`ILevelPacingConfiguration.SeedForLevel`,
salted), so reaching the same level-up with the same cards held deals the same hand, including the
re-detected level-up after an abort.

## Run scope and retries

`ResetRun` drops every card on a fresh run and keeps them on a retry (`IRetryState.RetryLevel > 0`).
It runs at `RunResetOrder.Counters`, before `RetryTracker` consumes the staged retry level.

A run the app was killed in is saved at each level boundary (`Game/Run/README.md`), cards included.
`RecordHeld` (the `IHeldCards` side) writes the cards a replay of the level being played starts with:
each card by its title with its stacks, minus any free card won on that level (its retry gives those
back), the free cards dealt so far, and the attempt's bonus card while the attempt is live (a loss ends
the attempt it was for, so the game-over save leaves it out). On a resume (`IRetryState.Resuming`),
`ResetRun` holds the saved cards instead, silently, and the weapon is rebuilt from them. A card renamed
or dropped from the deck since the save is lost with a warning rather than mistaken for another.

A fresh run that a start-level cheat begins past level 1 (`CheatState.StartLevel`, in checked builds)
then takes the cards a run that played up to it would hold (`TakeCardsOnTheWayTo`): every card
level-up on the way deals its seeded hand and takes the first card, as the level-up does in play.
`Start` does the same for a session that opens at a start level. Without this, a jumped run plays a
deep level with the base weapon, which makes it both too slow to clear and unlike the real level.

## The bonus card

The game-over screen can offer a retry with a bonus card, bought with a rewarded ad
(`IFailureOffers.TryBonusRetryAsync`, see `Game/Run/README.md`). When that retry's reset runs
(`IRetryState.RetryWithBonusCard`), `ResetRun` deals one card by weight (`BonusDealWeight`: the deal weight
× (1 + `RetryDealBoost`), so Thick Skin comes twice as often) and publishes
`BonusCardDealtMessage` with the stacks the attempt plays with (held plus the bonus); the on-screen
tooltip names it once play resumes (see `UI/Tooltip/README.md`), or the card reveal shows it when its
view is attached (`Game/CardReveal/README.md`).

| Rule | Why |
|---|---|
| Never an Extra Pen | An ad never buys the ball cap (`Plans/PLAN-FastPaced.md` §8) |
| Never a maxed card, though the deal can land on one | A card at its limit stays in the deal. Landing on one publishes it as `Capped` (the reveal shows it breaking: title struck through, a "Capped" ribbon behind), then the deal goes again among the cards with room, so the player sees the limit and the ad still buys a card. The bonus never takes a card past its limit |
| Applied on top of the held cards, not counted in `StacksOf` | It isn't a pick: it doesn't fill a card's stacks or change the next hand |
| Dropped when the attempt ends: on `Transitioning` (the level is won) and on any reset | The advantage is per attempt, so repeated ads never stack power. An aborted level-up doesn't end the attempt, so it keeps the bonus |
| Seeded by the level and the retries used | Each bought retry of a level can deal a different card |
| Leans defensive (`RetryDealBoost`) | A retry follows a lost run, so the cards that keep the player alive come likelier. The weights change, not the seed, so the deal stays deterministic |

`CanDealBonus` (its `IBonusCardSource` side) is false once only Extra Pen and maxed cards are
left, and the screen then hides the bonus button.

## Free cards

Popping the golden balloon wins a card in play (`IFreeCardGrant.GrantFreeCard`). It is dealt from
the same deck as a level-up's hand (an Extra Pen can come, a maxed card can't), held at once, and
announced with `UpgradeCardHeldMessage`, so the card reveal plays it over the board. With every card
at its limit it deals Raise the Bar past its own limit. Only a deck that can deal nothing at all (no Raise
the Bar in it) calls the caller's `noCardLeft` instead, and the golden balloon gives a heart. That
holds for a card that waited for the pick too: if the pick took the last card, the fallback runs then.

| Rule | Why |
|---|---|
| Held at once, and kept once its level is won (`Transitioning`) | It's the reward for the shot, so it helps straight away |
| A retry of the level it was won on starts without it | A retry keeps the cards held when the level began, so a lost level can't be replayed to farm golden balloons |
| Won while the level-up hand is on screen (`Pending`), it waits for the pick to be held, then is kept | A card dealt under the hand could take the picked card to its limit, and the pick would give nothing. An aborted level-up deals it as the level's own |
| Won by a shot still in flight after the level's last claim (`Completing`), it is the level's own, and kept once the level-up goes through | The hand isn't dealt yet, so nothing on screen changes under it |
| Seeded by the level and the free cards dealt this run | A replay of the level deals the same card, and a second one isn't stuck repeating the first |

## Not built yet

- **A pick for the bonus card.** It's dealt at random and named in the tooltip; a quick pick screen
  (three cards, as at a level-up) is banked for later.
- **Stable card ids.** Held stacks are keyed by the card's settings object, which is enough while
  nothing persists or reports cards. Saving a run, per-card telemetry or staging a card across a
  reset will need an id on `IUpgradeCardSettings`.
