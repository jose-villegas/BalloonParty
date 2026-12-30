# Balloon/Reward

The spawn clock places four rewards and a rescue (the nuke) independently of a level's balloon mix.
On a purple level all four rewards
are rolled every few lines, each further one rarer: the **heart balloon** from the level's start, up to three,
even at full hearts, where its pop gives an extra heart past the maximum; the **golden balloon** from 15% done,
up to three; the **disco ball** and **Lucky Wrap** from 25% done, the first of each sure, up to three each.
The ordinary sure levels are 5 for golden, 7 for Lucky Wrap and 8 for Disco. Later ordinary levels roll for
each separately: a little likelier early in the run, and likelier the longer
since the last. Off a purple level the heart comes to a player who is missing hearts, more often the more are
missing. The Party Favors card raises every one of these rolls' chances by 25% a stack (`IWeaponStats.RewardBalloonOdds`,
`Game/Upgrades/README.md`), the nuke's too. At most one of each is on the board. The plans are
`Plans/PLAN-RewardBalloons.md` and `Plans/PLAN-DiscoBalloon.md`; the nuke's is `Plans/PLAN-NukeBalloon.md`. The disco
ball's pop paints the board rainbow (see The disco ball's wave).

## Contents

| File | What it does |
|---|---|
| `IRewardBalloonRequests` | What `BalloonSpawner` asks. `TryTakeDue` once per clock line: whether this line brings one, and which. `Placed` once it is on the board: returns the callback to call when it leaves |
| `RewardBalloonService` | The rules behind the answer. Registered as `IRewardBalloonRequests`, `IPlatedRewardsOnBoard` and `IRunResettable` |
| `IPlatedRewardsOnBoard` | Whether a golden balloon, disco ball or Lucky Wrap stands on the board (`AnyOnBoard`, from each `PlatedRewardSchedule`'s `OnBoard`). `Item/Snipe/BonusSnipeGift` reads it |
| `NukeSchedule` | When the nuke is due, and whether one is on the board: its gates (`FromLevel`, `PerLevel`, `CooldownLines`), the sure level (`SureLevel`) and the roll against `INukeOdds.Chance`. The service asks it first on a line |
| `INukeOdds`, `NukeOdds` | The nuke's chance on a line: a tiny base raised by the trouble the player is in (board fill, spawn-clock pressure, low hearts, hearts lost in succession, read from `WaveDamageMessage` and fading each line). Registered as an entry point and `IRunResettable` |
| `NukeFuse` | The armed nuke's fuse: a second while the counter's heart flashes (`HeartSeconds`), then the three-second countdown. Publishes `NukeArmedMessage` at the arming hit and a `NukeCountdownMessage` each second of the count, pulls the nearby balloons in, then calls `INukeDetonator.Detonate`. Stops with no blast on a level change, game over or run reset. Registered as an entry point and `IRunResettable` |
| `INukeDetonator`, `NukeBlast` | `Detonate` is the blast itself: pops the nuke, kills the shots in flight, then grows a disc from it that pops every balloon it reaches but the other rewards, scoring nothing, blows the cap off every meadow mushroom it reaches (`IMushroomBlast.BlowOff`; the mushroom stays), and finally asks the spawn clock for a breather. `NukeBlast` implements it, as an entry point and `IRunResettable`; drawn by `Balloon/View/NukeBlastView` and `NukeCloudView` |
| `BoardDisc` | The disc's shape and the last sweep, shared by `DiscoWave` and `NukeBlast`: the radius at a share of the time, which slots the edge has reached |
| `PlatedRewardSchedule` | When a plated balloon is due, and whether one is on the board: the purple rolls, ordinary rolls and sure level. The service runs one for each; `RollPurple` is shared with the heart |
| `PlatedRewardTuning` | Each plated balloon's numbers, read from `IRewardBalloonSettings` and `ILuckyWrapSettings` each line |
| `LuckyWrapWave` | Rolls once per gift, then applies the multiplier, particles and foil as the edge advances |
| `RewardPopSlowMotion` | Slows play briefly on Disco, Golden and Lucky Wrap pops; overlapping pops restart the same dip |
| `HeartPulse` | Grows and shrinks a red point light at the heart pop. Sends the outward motion to `SpeckField` |
| `GoldenSpiral` | Runs one white spiral per golden balloon on the card reveal clock, before the scene light field draws |
| `FibonacciSpiral` | Samples tangent quarter circles for the golden balloon's three smoke trails. Each radius is the sum of the previous two |
| `RewardBalloonPayout` | Pays a reward balloon's pop, read from `ActorHitMessage`. The golden balloon: a free card (`IFreeCardGrant`), or a heart (`IPlayerHealing.Heal`) when the deck can deal none (a full deck still deals Raise the Bar, so only a deck without it comes to that). The heart balloon: a heart, or on a purple level an extra one past the maximum (`HealPastMax`). Pays each balloon once |
| `RewardBalloonPop` | `TryGet(hit, out balloon)`: a reward balloon's pop. The payout and the service both read pops through it, so what one pays the other counts |
| `DiscoWave` | The disco ball's pop: a disc that grows from it across the board and paints every paintable balloon rainbow. Registered as an entry point and `IRunResettable`; drawn by `Balloon/View/DiscoWaveView` |
| `RainbowLines`, `IRainbowLines` | The clock lines a disco ball's pop owes rainbow: `DiscoWave` grants them, and the spawner hands each clock line's new balloons to `PaintLine`. Registered as an entry point and `IRunResettable` |

The golden balloon itself is `Balloon/Model/GoldenBalloonModel`, a `PlatedBalloonModel`, whose hit rules a third
reward balloon, the disco ball (`DiscoBalloonModel`, `Plans/PLAN-DiscoBalloon.md`), shares: the shot's own ordinary hit bounces
off it, and it takes hits as an unbreakable does: any `Piercing` damage pops it. That is a pierce (it is
tough, so the pierce plows it and it shatters at the next wall), a bomb's blast beside it, or a laser beam
(the laser also marks its damage `DamageFlags.Beam`, which pops it even without `Piercing`). An item's plain
damage (lightning, paint) has no `DirectHit`, and its hit is `HitOutcome.None`. It is
colourless and scoreless, resists paint, and carries no item. Its prefab (`Prefabs/Balloon/Golden`) is
built from the tough balloon's, so it looks like a balloon, with a gold-plated body
(`Shaders/BalloonParty/Balloon/GoldenBalloon.shader`) and a dark gold knot. The base balloon's two smooth shine
sprites are switched off on it, and on the disco ball and the nuke, whose prefabs are built from it: laid over the
body they hid the plates, the mirrors and the dents, so each body's shader draws the highlight itself, where it
breaks along the relief and still shows where the light comes from. Faint god rays turn and breathe
behind it (`Balloon/Type/GodRaysLook`, the `Shaders/BalloonParty/Sprite/GodRays.shader` fan on the `GoldenRays`
material), so it stands out on a busy board: they sort below every balloon, so they show in the gaps around it.
Their colour and strength are the palette's `GoldenRays` entry; their shape and motion are the material's. The prefab keeps the tough
balloon's variant, which only draws cracks for a balloon with durability, so on the golden one it
does nothing. Its pop shatters it into gold plates (`PSVFX_GoldenPop`, the unbreakable's shatter drawing the
`Sprites/Balloons/Golden/golden_parts` sheet, cut from a capture of the balloon by `Tools/art/shatter`), lit by the time of day like the balloon (`Particle/SceneLit`). It has its own cues (`CombatSoundRouter`): `BalloonDeflectGolden` when the shot bounces off,
a short brass knock climbing on each further bounce of the same shot; and `BalloonPopGolden` when
it breaks, a pressure drop under a ringing fifth. The break gets a rising haptic pulse and
leaves space in the mix by softening new board hits.

Disco, Golden and Lucky Wrap pops start at 25% speed and ease back to full speed over 0.26 real seconds.
`RewardBalloons` in Balloons Configuration sets both values. Deflections, hearts and balloons wearing
ribbons leave time alone. The golden spirals apply the same dip to the card reveal clock, so they
keep moving even when the reveal holds the board.

On a golden balloon pop, `GoldenSpiralView` sends three white lights out from the impact. The entire
spiral gets one random rotation per pop, independent of gameplay randomness. The arms stay 120° apart.
One mesh holds the path and the luminous tip, shared across the arms. The tip accelerates along the
same samples that timestamp the smoke. At launch, each arm checks its path backwards for the last
crossing of the viewport padded by its glow. A tip can swing offscreen and back in with its smoke
still following. After the final exit the light retires and the smoke disperses.
**Balloons Configuration → Golden Gift** sets
the number of tips, initial radius, flight time, smoke lifetime, width and light. The gold plates
and free card still play independently. Lucky Wrap's gold result has its own effect.

The heart balloon is `Balloon/Model/HeartBalloonModel`: any hit pops it, the shot's or an item's,
whatever its catalogue entry's hit count says. It is colourless and scoreless, resists paint, and
carries no item, so its pop leaves the streak alone. Its pop gives back one heart, never to a player
already out: up to the maximum, or on a purple level past it, as an extra heart (read from the level
being played when it pops, so one popped after a purple level ends heals as on the next level). Its prefab (`Prefabs/Balloon/Heart`) is the balloon's, with a
heart body and bandages drawn by `Tools/art/make_heart_balloon.py`, and its own highlight
(`Shaders/BalloonParty/Balloon/HeartShine.shader`, lit from the heart's baked normals), because the
round balloons' shine is drawn for a circle. Fainter god rays than the golden's turn behind it, white and
shorter (`GodRaysLook` again, on the `HeartRays` material and palette entry). Its pop is a beat: its catalogue entry's `PopPulse` swells it to 1.25 and shrinks it away, while `PSVFX_HeartPop` throws a burst of hearts on along the shot, drawn with the HUD heart's own sprite (`HeartTrail_Combined`: its shine and its soft baked shadow), spinning only in the board's plane so the shadow keeps falling to the lower right (the override's `AlongHit`; a board clear throws them up). Its pop cue is `BalloonPopHeart`, a warm double pulse with a slow haptic swell.

Alongside the flying hearts, `HeartPulse` grows a soft red point light from zero to its full radius
in 240 ms, then shrinks it back to zero in 190 ms. The centre stays the brightest part throughout.
On the way out it pushes and colours nearby specks and scatters fresh ones. The light contracts
on its own so the sparks keep flying. Tune both in **Balloons Configuration → Heart Pulse**.

## Lucky Wrap

`LuckyWrapModel` uses the plated hit rules. The gift shares Disco's completion gates and pity, with a
20% initial ordinary chance (Disco: 17%) and purple rolls of 100%, 30%, 18%. `BalloonsConfiguration →
Lucky Wrap` holds the odds, multipliers, timing and art. The separate golden balloon still awards a card.

On the first pop notification the gift rolls once: silver ×3 (80%) or gold ×7 (20%). It remembers the
scoring balloons on the grid. Each survivor changes when the front crosses its centre. A balloon popped
ahead of the front scores at its old value. The multiplier belongs to the model.
Each gift adds its ribbon value once. Two silvers give ×6, one of each gives ×10 in either order,
and two golds give ×14. The foil stays gold after the first gold ribbon. Streak and night bonuses
multiply the sum, and the full score counts even on a completed colour bar.
Later spawns and scoreless gifts stay plain. Tough and unbreakable balloons
scatter their multiplied points; each cluster hit multiplies the number held before that hit. A rainbow
pays its multiplied value per colour and keeps the same primary colour and streak rules. Disco and Paint
change the body independently. The solver reads existing multipliers and leaves unopened gifts unpriced.

The gift's pop override, `PSVFX_LuckyWrapPop`, scatters loose ends from a 4×4 sheet of curled
silver and gold strips (`LuckyWrap/ribbons.png`). Both metals are on the unopened gift, so this
first burst uses both for either outcome. Each piece keeps one tile as it tumbles. `Particle/SceneLit`
lights the foil and bends it with the disturbance field. The same bake as the gift generates the sheet.

`LuckyWrapView` peels a copy of the gift after the original returns to the pool. Silver releases at
180 ms. Gold catches, tightens, reveals the star at 390 ms and sends a second curl 160 ms later.
Both open with the same foil snap. The release sounds once for the rolled metal. Wrapped balloons
keep their original pop sounds, including each colour's pitch progression.
The first front carries one `RingLight` from the gift's centre. Its radius is the same world distance
used to convert balloons. **Lucky Wrap** sets the outcome colours. **Ring Light** sets half-width,
intensity, falloff, speck count and impulse. Core width controls the bright line visible in the gaps.
The light fades over its last half-width. The later gold curl leaves the lighting and scores alone.

The two fronts drive `SpeckField` and a single mesh of strips behind the board. The loose ends sample
the disturbance field. `LuckyWrapOverlay` pulls a small group of flecks in from the side facing the pop
and lets them orbit in the original `Balloon5` or `Balloon10` particle system, behind any hosted item.
The foil winds in from the same side and follows the sway pivot. The overlay clears on reuse.
`Tools/art/lucky_wrap/bake.py` rebuilds
the gift, its relief (normal XY and peel order) and the two linear winding textures (RG and BA each
hold coverage and position across the strip) with NumPy and Pillow. The shaders use scene light to shade
the rolled edges and project the shadow of each layer onto the next.

### Foil around wrapped groups

Two or more settled, wrapped neighbours of the same body colour share an orbit. `WrapOrbits`
follows all six hex directions. Rainbow joins rainbow; colourless balloons and bare ones leave
a break. The visible foil on each member counts once, including members inside the group. A mixed
group carries both metals, roughly in proportion to their numbers.
Paint, another gift, a pop or a move can change the group without changing the scoring rules.

The paths are invisible. One loop follows the whole outer rim, skipping enclosed holes.
A second loop crosses every balloon face.
It follows connected neighbours in long sweeps, rounds each branch tip and returns on the other
side of the joins. A smooth blend of spherical heights lifts the foil over each crown and dips it
into the folds. A small shadow separates the moving foil from the fixed ribbons.

The perimeter sets the number of scraps on the outer loop. Front passes scale with the
number of balloons, with at least two curls staggered along the route. Their spacing varies
slightly without drifting out of step over time. Each scrap curls around the local path tangent
without consuming gameplay randomness.

Fine currents follow a pair of continuous curves around the rim. Each curve makes a whole number
of turns around the path axis so the two ends meet. Moving windows reveal short lengths of the
curves with equal tapers at both ends. The fainter strand is shorter and slightly offset from the
first.

Creases follow live positions, even while the grid already holds a moving balloon's destination.
**Shell Padding** adds a fraction of a slot width to the contact radius for the foil surface alone.
At normal spacing, the intersection reaches the outer rim on both sides of a pair. When the
centres move farther apart than one slot, the crease fades quickly to avoid bridging open space.
`WrapIntersection` finds the circle where two wrapped, same-colour shells meet at equal height.
Small curls and wisp windows share this path, alternating metals on mixed pairs. A slight oblique
projection makes its curve visible from the front. The back half and any section buried in a
third shell are hidden. The crease fades away as the shells separate or their centres coincide.
Only the rim and face sweeps require settled neighbours.

`WrapOrbitView` draws these strips in the same two meshes as the foil, using a slice through
the silver or gold pollen tile for soft edges. A wider, offset copy underneath keeps the bright
strands legible against daylight. **Wisp Shadow** controls its strength relative to the strand.
**Wisp Speed** and **Wisp Length** are in slot
widths per second and slot widths respectively; setting **Wisp Opacity** to zero hides the currents.

A few soft grains of each scrap's metal follow its route, drifting and twinkling like the night
score bars. They share the foil's meshes and the last two tiles of the top row of `slivers.png`.
Each grain uses the reward specks' speed-based stretch from `SpeckField.shader`. The rear half of
its sprite tapers and fades behind the bright centre. The projected path speed shortens the streak
on tight bends, and the length cap keeps fast passes from covering adjacent balloons.
**Lucky Wrap → Wrapped groups** sets speed, perimeter spacing, balloons per front sliver, size,
orbit radius and pitch (distance per turn), grain size and count, and speck trail length and maximum.
Set **Speck Trail Length** to zero for round grains.

`WrapOrbitView` draws two meshes shared by all groups. The far side stays behind the balloons;
the near side passes over their rims and through the projectile lens on the Effects layer. Both
use `LuckySlivers` (`Particle/SceneLit`), so the scraps catch local light, bend in the disturbance
field and contribute colour and coverage to the scene capture. The gift bake cuts these curls
wider (`slivers.png`) and their material keeps more of the foil colour at night.

## Under a formation's cover

The unbreakables' cover formation (`FormationShape.ItemCover`, `Balloon/Formation/README.md`) stands round a
reward balloon as it does round a bomb, and prefers one to an item carrier
(`IUnbreakableFormationSettings.GiftCoverPreference`). It takes three to six unbreakables: the two slots below
the balloon first, toward the cannon, then its sides, then above, and it holds until the board's next reshape
(`ReshapeEveryCycles`, 6 cycles, about 20 s) before it changes shape. The cover holds the balloon in its slot all that time
(`IWriteableCoverHost`, on `BalloonModelBase`): it is anchored as the members are, so it stays between them and
can drift neither into reach nor out of it. The formation's light ring closes over it. Not on the meadow, whose
unbreakables form only the snake.

What it costs the player differs by balloon. The heart pops on any hit, so a cover takes the straight shot away
and leaves a bank off the walls into the open side; six leave only a pierce or an item's damage. The golden
balloon and the disco ball already need piercing damage, and a lance plows through the cover as it does through
them; a full cover takes every slot beside them, so no bomb stands there. The nuke keeps its dents: each
ordinary hit that reaches it still counts toward its three, from above while the cover is open. Under six no
ordinary shot reaches it until the cover changes, and only piercing damage or a beam arms it, at a moment when
the player it came for is in trouble. Under a cover it is anchored whether it is armed or not. An armed nuke's
blast pops its cover with the rest of the board.

## When each one is due

Only while the level is being played (`LevelUpPhase.Playing`), and only for a type the balloon catalogue
has an entry for.

- **On a purple level** (`IsExtraColorLevel`), both kinds roll every `PurpleRollEveryLines` (6) lines, each
  on its own count, and each kind's first roll is on the first line it can. Lines while one of that kind is on
  the board don't count. Each roll's chance is the next entry of the kind's list, so each further one is rarer
  and the list's length caps the level: `PurpleGoldenChances` (35%, 20%, 10%: three at most) and
  `PurpleHeartChances` (30%, 15%, 6%: three at most). The golden rolls only once `LevelCompletion`
  reaches `PurpleGoldenAtCompletion` (0.15; each colour's points, capped at the goal, over all the goals); the
  heart from the level's first line, at full hearts too, and the roll while hurt (below) is off there. A won
  roll stays due until it is placed (a line with no room for it passes it on). A new level starts both counts
  over and drops anything owed. The disco ball rolls like the golden one, from `PurpleDiscoAtCompletion`
  (0.25), on `PurpleDiscoChances` (100%, 25%, 15%): the first is sure, so every purple level gets one. A line
  brings one balloon at most: the nuke first (see The nuke), then the golden, Disco, Lucky Wrap and the heart; the
  others stay due.
- **Golden, on another level.** A single one. Every `OrdinaryGoldenEveryLevels` (1: every) level that
  isn't purple rolls once, on its first line, against `OrdinaryGoldenChance` (10%). The chance eases off
  as the run goes on: it is halved `OrdinaryChanceHalvedAfterLevels` (20) levels past the sure level, a
  third at 40 past, so it never reaches 0. A won level places one golden balloon at `GoldenAtCompletion` (0.5).
  `SureGoldenLevel` (5) needs no roll: it always places its one, and early in the level
  (`SureGoldenAtCompletion`, 10% done), so every player meets a golden balloon with the level still ahead.
  Only levels from the sure level on roll.
- **Soft pity.** Each level since the last golden balloon was placed (on any level, purple included; from the
  sure level before the first) adds `OrdinaryChanceGrowthPerLevel` (11%) to the roll, so an eased chance
  never stays low: early in a run 15%, 26%, 37%... and one comes on average every 3.4 levels (3.9 past
  level 45, one gap in a hundred reaching 7 or 8, in a 20,000-run simulation). A placed one starts the
  count over; a level that won one but ended before it was placed doesn't.
- **Disco ball, on another level.** The golden balloon's rules on its own numbers, a little more often: every
  `OrdinaryDiscoEveryLevels` (1) level from `SureDiscoLevel` (8) on, against `OrdinaryDiscoChance` (17%,
  eased and grown by the same rules, on its own count), placed at `DiscoAtCompletion` (0.35). Level 8 always
  places its one, at `SureDiscoAtCompletion` (15% done).
- **Disco ball, as a level goes on.** A level that lost that roll can still win one: each
  `DiscoPityEveryCompletion` (15%) more of the level done rolls again, the first at `DiscoPityChancePerStep`
  (2%), the second at twice that, the third at three times, eased over the run like the level's own roll. A
  won one comes on the next line. So a long level is likelier to get its disco ball the nearer its end. The
  golden balloon has no such roll.
- **Heart, elsewhere.** A chance per second of play while a heart is missing: `HeartChanceMissingOne`
  (0.53%), or `HeartChanceMissingTwo` (1.6%) with two or more missing. Each line rolls for the seconds since
  the one before (`Spawner/ISpawnClock.SecondsOnLevel`), so a faster spawn clock rolls more often, each roll
  for less, and brings hearts no sooner. After one is placed, `HeartCooldownSeconds` (17) pass before the next
  roll. Each second rolled without one while the player is in need raises the chance
  (`IAssistSettings.HeartPity`, a `Game/Assist/PityRoll`: on the last heart 1.6% a second, 2.7% after 2 s
  without one, 4.4% after 5 s). A heart
  rolled for a line with no room for it is owed to the next line, unless the player has healed to full in
  between. Extra hearts past the maximum count as full.
- **Hearts grow rarer over a run.** Every heart roll, a purple level's too, is multiplied by
  1 / (1 + (level − 1) / `HeartChanceHalvedAfterLevels`) (12): half at level 13, a third at level 25. A player
  that far in should be holding the board, not leaning on refills.

The tuning is `IRewardBalloonSettings`, a block on `BalloonsConfiguration`.

## The disco ball's wave

When a disco ball pops, `DiscoWave` grows a disc from where it popped until it covers the whole board, in
`IDiscoWaveSettings.Seconds` (0.9 s), fast at first and slowing at the far side. Every balloon the disc's
edge reaches is nudged away from the pop once (`NudgeType.Wave`). Then `Item/Paint/PaintTargets` decides
the rest, with the same rules as the Paint item:

- a balloon of an ordinary colour turns rainbow. It bursts in its old colour (`IPaintReactive.PlayRecolourBurst`,
  a smaller pop particle, with no pop: nothing scores and it stays on the board), takes the paint drip, and
  stamps the disturbance field;
- a balloon immune to paint (tough, unbreakable, the golden and heart balloons) takes the drip and keeps
  its colour;
- a rainbow balloon, or anything that isn't a balloon, is only nudged.

The disc is fixed where the ball popped, and a balloon that moves into ground it has covered is still
reached, on the next frame. When the time is up a last sweep reaches anything left. A run reset, a level
change or game over stops the wave where it is; what it painted stays painted. It runs on scaled time, so a
pause holds it.

The party outlasts the wave: the pop also owes the next clock lines rainbow (`IDiscoWaveSettings.RainbowLines`,
3 by default). `Balloon/Spawner/BalloonSpawner` hands each clock line's new balloons to `RainbowLines.PaintLine`
once they are placed, before the line's item roll. A line that brings a balloon pays one line, by the wave's rules:
a paintable balloon arrives rainbow and a paint-immune one keeps its look. A line that brings none (a full board)
pays nothing. A second disco pop while lines are still owed tops them up to the setting rather than adding to
them. A level change or a run reset forgets what is still owed.

What the wave paints is booked to the shot that broke the ball (`Projectile/Controller/ShotPaintLedger`).
That shot is still flying (a pierce breaks the ball at the next wall, and the shot behind a laser flies on),
and a rainbow pop would climb its streak whatever the colour. So its own pops of what it painted score at
its streak as it stands, climb nothing, and refund no streak shield (`DamageFlags.OwnPaint`). Any other
shot, and every later throw, pops the rainbow board as usual. The rainbow lines are booked to the same shot
while it still flies, so it can't climb on them either.

`DiscoWaveView` draws the disc (the quad-sizing part is `GrowingDiscView`, which `NukeBlastView` shares): a quad centred on the pop and sized to the disc each frame, on
`IDiscoWaveSettings.DiscMaterial` (`BalloonParty/Sprite/DiscoWave`), which must be assigned or nothing is
drawn. A pure white `RingLight` and white specks travel with the paint radius. With **Disco Wave →
Spiral** enabled, the light splits into evenly spaced beads. Each turns with the expanding radius,
slowing according to **Period Growth**. The tapered white trail follows the same spiral for **Trail
Seconds** (zero turns it off), so it shortens as the wave slows. Turn off **Spiral** for a continuous
white rim over the rainbow band. Either way the full circle paints the board and pushes the specks.
The light and wash fade together over the last stretch. The disc
sorts below the balloons, so it sweeps through the gaps, and the balloons show the edge as they turn
rainbow. Each painted balloon's drip is a rainbow one (`IPaintReactive.PlayPaintDrip`'s `rainbow`). The pop
itself takes the rainbow balloon's key-light flash (`BalloonPopPresenter`).

The ball itself shatters into mirror plates: `PSVFX_DiscoPop` is the golden balloon's shatter drawing
`Sprites/Balloons/Disco/disco_parts`, which `Tools/art/shatter` cut from a capture of the ball. Its shards are
sized to the disco ball's wider body.

The wave's sound follows two messages it publishes: `DiscoWaveAdvancedMessage`, the share of its time gone
(0 as it starts), each frame; and `DiscoWaveReachedMessage` for each balloon it paints, the immune ones
included, with how far from the pop it sits over the disc's full radius. `Audio/Routing/DiscoSoundRouter`
plays a two-octave glissando through the board's key. A quieter pluck tracks the distance
of painted balloons, with a shared cooldown to keep the wave clear on a full board.
`CombatSoundRouter` plays a glassy `BalloonDeflectDisco` and a shimmering `BalloonPopDisco`
with a spinning haptic pulse.

## The nuke

The fourth balloon is a rescue, not a prize. It comes rarely, and more often the more trouble the player is in.
Shooting it three times, or hitting it with anything piercing, does not pop it: it arms it. A three-second fuse
counts down on its body, and then the blast sweeps the board and pops every balloon but the other rewards, and the
spawn clock gives a breather. It scores nothing and is placed by the service like the others
(`Plans/PLAN-NukeBalloon.md`).

**The balloon.** `Balloon/Model/NukeBalloonModel` is a `PlatedBalloonModel` that is also `IHasDurability`, with
its hits from its catalogue entry (3). The shot's ordinary hit bounces off and costs one. The last one, or any
`Piercing` damage or laser beam, arms it (`Armed`) instead of popping it. An item's plain damage does nothing, as on
the golden balloon. Once armed it deflects every ball and takes no more damage, and it is anchored
(`IBalanceAnchor`), so the balancing of the board leaves it where it is. Its prefab (`Prefabs/Balloon/Nuke`) is
the golden one's, with a lead-plated body (`Balloon/NukeBalloon.shader`: bolted plates, a radiation mark on a yellow
placard) whose plates tip and darken as it is dented, and red rays behind it (`NukeRays` palette entry and
material). `Balloon/Type/NukeFuseView` drives the shader's LED counter and status lamp from the model: the LED shows
the hits the nuke still takes in green, a flashing red heart for the second after the arming hit, then the
seconds left in red; the lamp is green until the arming hit, flashes red with the heart, then blinks red with
each beep, and the rays turn red as the count starts. It shatters
into lead plates (`PSVFX_NukePop`, the golden balloon's shatter on the `Sprites/Balloons/Nuke/nuke_parts` sheet, cut
by `Tools/art/shatter` from a capture of the nuke armed). Cues: `BalloonDeflectNuke`, a lead clank a
semitone lower on each dent, and `BalloonPopNuke`, a deep boom.

**When it comes.** `NukeSchedule` asks, first on every clock line while the level is played: from
`INukeOddsSettings.FromLevel` on, `PerLevel` a level, `CooldownLines` lines apart, one on the board at most, and
for sure on `SureLevel` (10), `SureAfterLines` (10) lines in, past the odds and the cooldown. The
roll's chance is `BaseChance` raised toward `MaxChance` by the weighted sum of four signals (`NukeOdds`), capped
at 1: the board's fill (`FillFrom` to `FillFull`), the spawn clock's pressure, `PlayerNeed.HeartsNeed` (full hearts
to the last one), and hearts lost recently (each `WaveDamageMessage` adds its loss, and each line keeps
`LossKeptPerLine` of the sum). Party Favors multiplies it, so it still only rises in trouble. The settings are `IBalloonsConfiguration.NukeOdds`.

**The fuse.** When the nuke is armed, `NukeFuse` publishes `NukeArmedMessage` and counts down
`INukeFuseSettings.Seconds` (`IBalloonsConfiguration.NukeFuse`, 3 s), publishing a `NukeCountdownMessage` with the
whole seconds left each second. `NukeFuseView` shows the digit and lamp, and `NukeSoundRouter` plays the alarm once
and a beep for each count, each a step higher. Meanwhile the board is pulled in: `NukeBlastView.Implode` stamps an
implosion into the disturbance field (the clouds, grass and specks lean towards the nuke), and every
`PullInterval` the balloons within `PullRadius` get an inward `NudgeType.Wave` nudge, a longer one each time.
During the last `ChargeSeconds` (0.5 s), `NukeCloudView` dims the board around the countdown, kicks nearby
specks inward and draws white-hot sparks in toward the casing. The charge follows the fuse's remaining
time, including pauses. A level change, game over, run reset or removal stops it with no blast.

**The blast.** When the fuse runs out, `NukeFuse` calls `INukeDetonator.Detonate` (`NukeBlast`). In order: the nuke
pops; `ClearShotsInFlightMessage` makes `ThrowerController` kill every shot in flight (the ball loaded to throw next
stays); `NukeDetonatedMessage` plays the boom. Then a disc grows from the nuke over `INukeBlastSettings.Seconds`
(`IBalloonsConfiguration.NukeBlast`), by `BoardDisc`, as the disco wave does. `NukeBlastView` draws it on
`Sprite/NukeBlast.shader` (a white flood over the board, white-hot core, ragged orange ring, scorch), lights the
scene with a blinding light that fades as the disc spreads, and gives the disturbance field the strongest push on it.
That push's impact report carries the blast (`ImpactEventBus.Blast`: `INukeBlastSettings.ImpactRadius` 3.5,
`ImpactStrength` 1.5, `ImpactSeconds` 1), which on a water level digs a crater some 4 world units across down to the
bare sand, its water piled against the sides of the board, and lets it flood back about 2 seconds after
(`Scenario/README.md`, Water).
`NukeCloudView` spreads a mushroom cloud seen from above (`Sprite/NukeCloud.shader`, material `NukeCloud`: a
billowing cap that starts as fire and cools to lit smoke, its shadow on the board, and a dust ring racing out).
Smoke rolls over the uneven rim of the cap and catches the fire underneath. Ambient specks kick outward
in orange. The sparks from the charge fly out as embers, some lingering as ash while the cloud erodes.
Two faster smoke trails separate from the cap: a tight wake behind the shock front and a broader
roll along the dust ring. The `NukeBlast` material sets the shock smoke's width and strength;
`NukeCloud` sets the dust ring smoke strength and uses the dust band's width.
**Balloons Configuration → Nuke Blast → Embers** controls the spark count. The cloud material controls
the rim's width, strength and heat, and how much the board dims during the charge.
Every balloon and grid actor gets an outward nudge `NudgeLead` ahead of the edge, and
every balloon the edge reaches pops through `IBalloonPopper` (`BalloonControllerRegistry.TryPopSingle`): its pop
effects play and its slot is freed, but no hit is published, so nothing scores, no streak moves, no goal advances
and no item fires. Other reward balloons and grid actors are spared. A meadow mushroom is spared too, but
it loses its cap as the edge reaches it: `NukeBlast` tells `IMushroomBlast.BlowOff` (`Item/Bomb/MushroomBlast`)
the mushroom's slot and the blast's centre, once a mushroom, and the cap is blown away from the nuke and grows
back as a cut one does (`Plans/PLAN-MeadowMushrooms.md`, *Blasts take caps off: the rule as built*). A last sweep at the end pops what is left and takes the caps the edge had not reached,
and then `IBreatherGrant.Grant` (`SpawnClock`) starts the breather a big clear earns, even inside the cooldown of an
earlier one, and `NukeBreatherMessage` has `NukeSoundRouter` play a gust of wind. A level change, a game over or a
run reset stops the blast where it is, with no breather.

## Leaving the board

Every way off the board (a pop, a board clear, a level change) calls the leave callback, which frees the
slot for the next of that type. Only a pop pays, and only a pop rolls for another golden balloon, which
is why the payout and the service read the hit, not the leave. The pop's leave runs before its hit is
published, so the service guards its roll by the placement, not by whether a golden is on the board.
Each placement has its own number, so a callback from an earlier balloon, or from before a run reset,
changes nothing. Anything a reward gives belongs on its pop, not on the leave.
