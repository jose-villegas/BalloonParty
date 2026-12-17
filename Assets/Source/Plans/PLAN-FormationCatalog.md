@page plan_formation_catalog Formation catalog

# Formation catalog

> Plan for unbreakables that only ever stand in formations. On each reshape the formation clock picks a
> template from a catalog: a set of formations (a 3-spinner and a row of 3, three snakes of 2, ...) whose
> rules match the scenario, the level and the board at that moment. The template is filled with the
> unbreakables on the board, and new ones are spawned for whatever it needs past them; none is ever removed.
> Where each formation of the template stands is found on the board each time, so a template is familiar by
> its make-up, not by its place.

**Status:** phases 1 to 4 built on 2026-12-13: the catalog and the selector, templates on the board (sky and
water), the meadow's snakes dealt from the walking ones, and the look and docs. Phase 5 (pace) is next.

## 1. Today

How it works now is in `Balloon/Formation/README.md`; the parts this plan changes:

- **Unbreakables come from the level's mix**, like any balloon: up to 4 of a level's own, 0 to 3 a wave
  (`LevelPacingConfiguration`, from level 5), plus reinforcements rolled at a wave start
  (`RollReinforcements`, ceiling 4). Every one enters lone and red.
- **They form only on a reshape** (the run's first cycle, then every 6th, 20.4 s). Between reshapes a lone one
  roams across the board (`RelocateOneRoamer`). Lone ones are left whenever too few are free for a shape, no
  shape fits, a shape takes fewer than it had, a formation breaks below `MinMembers`, or the meadow's snake cap
  is reached.
- **A shape is picked one formation at a time** (`TryPlanNextShape`: weights per shape, the one just held left
  out), and `FormationPlanner` finds its spot among the cheapest few.
- **On the meadow** only snakes are allowed, at most 2 of at most 4; on each reshape a snake lines up as a row
  again. Extra members can fly to a snake's tail (`JoinASnakesTail`).
- **The red look** shows on a lone unbreakable and on one gliding into a new shape; blue once it stands, walks
  or turns in a formation (`UnbreakableFormationLook.ShowsFormation`).

The tough snake (toughs, sky only) is not an unbreakable formation and stays as it is.

## 2. The catalog

A **template** is a list of parts and the rules for when it may be picked:

| Field | Meaning |
|---|---|
| Name | For the cheats, the logs and the tests: "Wheel and row". |
| Parts | Each a shape and a member count: `Spinner 3`, `Row 3`, `Snake 2`. A part's shape is one of today's (row, either diagonal, cover, ring, spinner, snake) or the new **tube**, **cross** or **hinge**. |
| Scenarios | Sky, Meadow, Water: the scheduled scenarios it may be picked in. A bonus level is drawn over its scheduled scenario and calls no unbreakables (section 4). |
| From level / to level | The levels it is dealt on; open-ended by default. |
| Weight | Its share among the templates that match. |

Its **total** is the sum of its parts' members.

A **tube** is a formation shape of its own: two rows of the same length with one free line of slots between
them, a tunnel a ball can run through. A straight tube's rows are level; a slanted tube's are parallel
diagonals, either way. Its one control is its length, and it takes twice that many members: `Tube 3` is two
rows of 3. It stands still, like a row.

A **cross** is two diagonals of the same odd length, one each way, sharing the slot in both their middles:
`Cross 3` is an X of 5. It stands still.

A **hinge** is a straight line of 2 to 4 whose end member is its pivot. On every beat the rest of the line
turns 60° about the pivot, which never moves: its **swing** of steps one way, then as many back, and so on. Its
controls are its length and its swing: `Hinge 3, swing 2` is a line of 3 sweeping 120° and back. A swing of 6
takes it all the way round and on round, one way, like a spinner turning about its end. Every slot it sweeps is
kept clear of the template's other parts, and it starts at one end of its arc, swinging clockwise first. A
hinge something blocks turns back early, as a spinner does; it never leaves its arc, and the board's turn-back
beat does not reverse it (a hinge of swing 6 excepted, which turns back with the rings and spinners).

A tube part may be **joined** to the tube part before it: it starts where that one ends, its rows continuing
the other's, so the two make one longer tube. A tube joined to one of the same shape runs straight on (a slanted
one keeps the lean of the one before it). A level tube and a slanted one bend the tunnel where they meet, and
the bend takes **two more members**: the lines of a tube are a fixed width apart, so at a bend they leave a
gap of two slots at the outer corner, which those two close. Which end of the first it continues from, and
which way a slanted part leans, are found on the board like any spot. The catalog is a list in the unbreakable formation settings
(`IUnbreakableFormationSettings.Templates`, in `BalloonsConfiguration.asset`), edited in the inspector.

## 3. Matching and picking

On a reshape, with N unbreakables on the board:

1. **Rules.** A template matches when its scenario and level rules hold and its total is N or more: a
   template the board has more unbreakables than is never picked (none is removed), while one of the same
   total or bigger may be. Since nothing else brings unbreakables in and few ever go, the templates climb on
   their own: a reshape takes the board to the template's total, and the next reshape picks from that total
   up, until the player cuts them down.
2. **Board.** It is then dry-run on the board: its parts are planned one after another in the order the
   template lists them, so the hardest to place are listed first (a cover needs a host, a ring or spinner a
   centre, a row or snake a clear row), each on the slots the parts before it left. The planner is today's `FormationPlanner`, which already knows the clearances, the
   walls a shape must not close, the static actors (mushrooms, bushes, puffs) and a cover's hosts. Several
   spinners and rings may stand at once: a turning part also keeps clear of the slots another turning part
   sweeps, so two never turn into each other. A tube's spot needs its middle line free of static actors, so
   the tunnel stays open; a joined tube's spots are only those that start at the end of the tube before it. A template matches only if every part finds a spot.
3. **Pick.** One is picked at random by weight among those that match, leaving out the template that just
   stood unless it is the only one. The selector draws by weight and dry-runs only what it draws, setting
   aside each that doesn't fit, which gives the same odds without trying every template.
   **The pull toward growth.** Each reshape that leaves the board no bigger (it took a template of the board's
   count, or none fit) adds to a count that a reshape which grows the board, and a run reset, set back to
   zero. Only a reshape that could have grown the board counts: none on an extra-colour level, which calls no
   one, nor on a board with no unbreakables. A template that would bring n unbreakables more weighs its own weight times
   (1 + `GrowthBias` × that count × n), so the longer the board stays at its size the likelier the next reshape
   jumps, and the bigger the jump the more it is favoured. `GrowthBias` is 0.25: after two reshapes without
   growth, a template bringing six more is four times as likely as one of the board's count, and after four,
   seven times. The calls cap the jump at a line's width (six), as before.
   **The pull of the level's completion.** How much of the level is done, 0 to 1, adds to that pull: the weight is
   times (1 + (`GrowthBias` × that count + `CompletionBias` × completion) × n). `CompletionBias` is 1: halfway
   through a level a template bringing six more is four times as likely as one of the board's count, and at its
   end seven times. A new level starts at none.
   **A formation that moves on every level.** Until a reshape on the level has picked a template that moves (a
   snake, ring, spinner, hinge or spinning cross in it), each that moves weighs (1 + `MovingPity` × completion)
   times more; `MovingPity` is 2, so halfway through the level it is twice as likely. From `MovingGuaranteedFrom`
   (0.8) of the level only those that move are drawn, the rest only if none fits.
4. **Place.** Each part's spot is a random pick among its cheapest few (`SpotChoices`), as today, so the same
   template stands somewhere else each time. The unbreakables on the board are given out to the parts in the
   order they are listed, each part taking those nearest its spot; whatever a part still lacks is spawned for
   it.

When nothing matches (a crowded board), the template that stood is planned again; when even that fails,
everything stays where it stands until the next reshape.

Because unbreakables now only enter through a template, the board never holds more than the last template's
total, so a template that takes them all always exists. The catalog holds templates up to the largest total a
level allows (section 6).

## 4. Filling a template

The unbreakables a template still lacks are **called from the spawner** at the reshape itself
(`IUnbreakableCaller`, answered by `Balloon/Spawner/CalledUnbreakables` over `BalloonFactory`, which hands the new
unbreakable back): each rises red from below its slot's column straight to its slot, as every balloon
enters (the owner's choice). It is its part's member, anchored, from the moment it is placed, so no
clock line, balancer move or other balloon can take its slot while it rises; its formation takes no step or turn
until it lands. A called slot is never left waiting empty: calling within the reshape's own arrangement, before
the toughs gather, is what keeps it, where a call carried to the next clock line would need every writer of the
board (lines, balancer, snake walk, toughs' gather, cover trades) to skip a reserved empty slot.

- **A balloon on a called slot** goes, in the same batch, to the nearest slot a member left or else the nearest
  empty slot the template doesn't use; with none, that slot calls no one and the part stands without it.
- **A template moves as one batch.** A later part may stand where an earlier part's unbreakable leaves, so
  every part's moves, and the balloons traded out of their way, are worked out together and handed to the
  balancer at once, not part by part.

This takes over from reinforcements and from unbreakables in the level's mix: the level mix no longer holds
the unbreakable, and the reinforcement roll, the spawner's reinforcement counter and the lone roam are gone.
At most one line's width (6) is called per reshape (`TemplateQuery.MaxCalls`).

The formation clock runs with none on the board, so a reshape on the first level a template is dealt on
fills it. On levels that deal no threats (the bonus level, extra-colour levels)
templates still re-form what stands, but call none: a template must then total exactly N.

## 5. No lone unbreakables

- **Gone:** the lone roam (`RelocateOneRoamer`, `LoneHoldCycles`), joining a snake's tail, and break-ups.
  A formation that loses members (an unbreakable popped, or pushed off the board) keeps the rest standing,
  still blue, until the next reshape takes them into a template they have the numbers for.
- **A shape change never drops members:** the next template takes every unbreakable on the board.
- **The red look shows only while an unbreakable rises or glides to its place in a formation**, and turns blue
  when it stands. The motion light, which goes blue the moment a member is given a slot, follows the same rule.

## 6. Difficulty

The catalog's weights replace the level generator's unbreakable counts. Every template is dealt from level 5, the
first with unbreakables, so the board's size is set by the climb (section 3) alone: a board starts from what one
reshape may call, at most a line's width, and grows from there. The largest total is 14. On the water every
template holds 5 or more. The pace is
checked on the Legion against today's, by where each bot skill first loses (`Tools/playtest/device_copies.py`).
The templates past 8 and the pull toward growth have not been checked there yet.

## 7. The meadow's snakes

On the meadow every template is snakes only, written as a count of snakes and their lengths, 2 members at
least: 1×2, 1×3, 2×2, 1×4, 3×2, 2×3, 1×6, 2×4 ...

**Snakes keep walking through a reshape.** The new template's snakes are made from the ones walking: the
longest snakes stay as the longest parts, a snake longer than its new part leaves its tail behind as the head
of another, a snake shorter than its part gains members at its tail (one walking off the end of another, or
one called from the spawner). Only the members that change snakes glide, red, to their place. A snake no
longer lines up as a row again on a reshape. The snake cap (`MaxUnbreakableSnakes`) goes; the template says
how many.

Matching a meadow template is dealing out the walking snakes, not finding space: `Balloon/Formation/SnakeDealer`,
pure, given the standing formations, which the selector uses for every snakes-only template. Pairing goes longest
snake to longest part; a tail left behind is turned round so its old end leads away; a short snake grows on from its
tail (straight on or the gentlest turn, through empty slots and balloons a snake walks through), leftovers first,
from the shortest, then calls; a part with nothing left to start from is laid as a row and called whole. A template
whose tails can't grow is not dealt. A part that goes on as a snake keeps its formation (`PartPlan.Predecessor`)
and steps in the same balance; a member gliding to another snake's tail turns red and its snake waits for it.

## 8. A starter catalog

Totals and levels to tune with the sweeps; the names are what a player could come to know them by. A board
climbs this ladder from its count up: at 3 unbreakables a reshape may pick any template of 3 or more that its
level deals.

| Template | Parts | Total | Scenarios | From level |
|---|---|---|---|---|
| Pair | Row 2 | 2 | Sky | 5 |
| Row | Row 3 | 3 | Sky | 5 |
| Slash, Backslash | Diagonal 3, one each way | 3 | Sky | 5 |
| Guard | Cover 3 | 3 | Sky | 5 |
| Wheel | Spinner 3 | 3 | Sky | 5 |
| Twin rows | Row 2, Row 2 | 4 | Sky | 5 |
| Halo | Ring 4 | 4 | Sky | 5 |
| Big wheel | Spinner 5 | 5 | Sky, Water | 5 |
| Short tube | Tube 2 | 4 | Sky | 5 |
| Tube | Tube 3 | 6 | Sky, Water | 5 |
| Cross | Cross 3 | 5 | Sky, Water | 5 |
| Slanted tube | Slanted tube 3 | 6 | Sky, Water | 5 |
| Two wheels | Spinner 3, Spinner 3 | 6 | Sky, Water | 5 |
| Wheel and row | Spinner 3, Row 3 | 6 | Sky, Water | 5 |
| Spinning cross | Spinning cross 3 | 5 | Sky, Water | 5 |
| Wheel and halo | Spinner 3, Ring 4 | 7 | Sky, Water | 5 |
| Halo and guard | Ring 4, Cover 3 | 7 | Sky, Water | 5 |
| Twin halos | Ring 4, Ring 4 | 8 | Sky, Water | 5 |
| Long slanted tube | Slanted tube 4 | 8 | Sky, Water | 5 |
| Bent tube | Tube 2, Slanted tube 1 joined (and its corner) | 8 | Sky, Water | 5 |
| Gears | Spinner 5, Spinner 3 | 8 | Sky, Water | 5 |
| Fortress | Spinner 5, Row 3 | 8 | Sky, Water | 5 |
| Gate | Hinge 3, swing 2 | 3 | Sky | 5 |
| Long gate | Hinge 4, swing 3 | 4 | Sky | 5 |
| Worm | Snake 2 | 2 | Meadow | 5 |
| Long worm | Snake 3 | 3 | Meadow | 5 |
| Twins | 2 × Snake 2 | 4 | Meadow | 5 |
| Serpent | Snake 4 | 4 | Meadow | 5 |
| Brood | 3 × Snake 2 | 6 | Meadow | 5 |
| Pair of threes | 2 × Snake 3 | 6 | Meadow | 5 |
| Great serpent | Snake 6 | 6 | Meadow | 5 |
| Two serpents | 2 × Snake 4 | 8 | Meadow | 5 |
| Grand cross | Cross 5 | 9 | Sky, Water | 5 |
| Three wheels | 3 × Spinner 3 | 9 | Sky, Water | 5 |
| Halo and gears | Spinner 5, Ring 4 | 9 | Sky, Water | 5 |
| Long tube | Tube 5 | 10 | Sky, Water | 5 |
| Citadel | Spinner 5, Ring 5 | 10 | Sky, Water | 5 |
| Bastion | Cross 5, Row 3 | 12 | Sky, Water | 5 |
| Twin tubes | 2 × Tube 3 | 12 | Sky, Water | 5 |
| Great bent tube | Tube 3, Slanted tube 2 joined (and its corner) | 12 | Sky, Water | 5 |
| Watchtowers | Cover 3, Ring 4, Ring 4 | 11 | Sky, Water | 5 |
| Clockwork | Spinner 5, Ring 4, Spinner 3 | 12 | Sky, Water | 5 |
| Twin crosses | Cross 5, Cross 3 | 14 | Sky, Water | 5 |
| Tube stack | Tube 4, Tube 3 | 14 | Sky, Water | 5 |
| Hydra | 3 × Snake 3 | 9 | Meadow | 5 |
| Leviathans | 2 × Snake 5 | 10 | Meadow | 5 |
| Nest | 3 × Snake 4 | 12 | Meadow | 5 |
| Swarm | 2 × Snake 5, Snake 4 | 14 | Meadow | 5 |
| Turnstile | Spinning tube 2 | 4 | Sky | 5 |
| Spinning tube | Spinning tube 3 | 6 | Sky, Water | 5 |
| Long spinning tube | Spinning tube 4 | 8 | Sky, Water | 5 |
| Shutter | Slider 3 × 2, along its rows, travel 3 | 6 | Sky, Water | 5 |
| Pistons | 2 × Slider 2 × 2, along their rows, travel 2 | 8 | Sky, Water | 5 |
| Elevator | Slider 2 × 2, along a diagonal, travel 3 | 4 | Sky | 5 |
| Doors | 2 × Slider 1 × 3, along their rows, travel 1 | 6 | Sky, Water | 5 |
| Crossing | Slider 2 × 1 along its row, travel 3; Slider 1 × 2 along a diagonal, travel 3 | 4 | Sky | 5 |
| Small chevron | Slanted tube 2, Slanted tube 2 joined (and its corner) | 10 | Sky, Water | 5 |
| Chevron | Slanted tube 3, Slanted tube 3 joined (and its corner) | 14 | Sky, Water | 5 |
| S-bend | Slanted tube 2, 1 and 2, each joined to the last (and their corners) | 14 | Sky, Water | 5 |
| Chimney | Slanted tube 5 | 10 | Sky, Water | 5 |
| Small propeller | Propeller 1 | 4 | Sky | 5 |
| Propeller | Propeller 2 | 7 | Sky, Water | 5 |
| Small boomerang | Boomerang 1 | 3 | Sky | 5 |
| Boomerang | Boomerang 2 | 5 | Sky, Water | 5 |
| Twin boomerangs | 2 × Boomerang 1 | 6 | Sky, Water | 5 |
| Propeller and boomerang | Propeller 2, Boomerang 1 | 10 | Sky, Water | 5 |

## 9. Code

- `Configuration/Balloons/FormationTemplate` and `FormationPart` (the template data), `FormationScenarios`, and
  `IUnbreakableFormationSettings.Templates` with the starter catalog in `BalloonsConfiguration.asset`.
- `Balloon/Formation/TemplateSelector` (pure: rules, dry run, weighted pick) over `FormationPlanner`, which
  learns to plan a part on the slots the parts before it left, and to lay out a tube (`FormationShape.Tube`
  and `SlantedTube`, its length from the part).
- `UnbreakableFormationService`: a reshape picks a template and applies every part at once; the calls to the
  spawner; snakes re-made from the walking ones. The lone, roam, join and break-up paths come out.
- `BalloonSpawner`: called unbreakables, each for its part; the level mix's unbreakable entry and the
  reinforcement path come out.
- `UnbreakableFormationLook` and the motion light: red only on the way to a slot.
- `FormationSlider` and `FormationTube`'s spinning layout, planned by `FormationPlanner` and moved on the beat
  by `FormationTurner` (section 12).
- Cheats: `CheatState.FormationShapes` keeps the board to the templates made of the shapes it names, which is
  what the README shots ask for (a spinner, a ring, a cover); the stage tool places balloons without them.
- Docs: `Balloon/Formation/README.md`, `Balloon/Spawner/README.md`, `PLAN-UnbreakableFormations.md` (marked as
  replaced in these parts), `PLAN-MeadowMushrooms.md`'s snake notes.

## 10. Phases

1. **Catalog and selector:** the template data, the asset with the starter catalog, the selector and the
   planner's multi-part dry run. Tests: rules, totals never below N, parts not overlapping, two spinners or
   rings never sweeping the same slots, a tube's two rows of its length with one open line between, straight and slanted, a joined tube continuing
   the one before it (straight and bent), a cover with no host not matching, random placement among the
   cheapest spots.
2. **Templates on the board (sky and water):** reshapes pick and apply templates, calls to the spawner, the lone
   paths and reinforcements out, the clock running with none on the board. Tests on the service and spawner.
3. **The meadow's snakes:** snake templates, re-made from the walking ones. Before it, a refactor-only step
   takes the formation bookkeeping (`FormationRoster`), the tough snake (`ToughSnakeKeeper`), the template
   application (`TemplateApplier`), snake walking, turning and cover holds out of `UnbreakableFormationService`,
   behind its present API.
4. **Look and docs:** red only on the way in, READMEs and plans.
5. **Pace:** a Legion sweep against today's build; tune levels and weights.

Each phase ends with the review protocol (architect, tests, reviewer), then the owner's sign-off.

## 11. The owner's decisions

1. **Called unbreakables rise** at the reshape itself, from the bottom of their column straight to their slot,
   red only while they move.
2. **A reshape picks only among templates of the board's count or more**, so the formations climb while the
   player leaves them standing, and a formation that loses members waits, blue, for the next reshape.
3. **Several spinners and rings** may stand at once.
4. **A tube** is a formation of its own: two rows (or parallel diagonals) of the same length, one free line
   between them; its length is its control. Tubes in one template may join end to end into a longer one.
5. **A cross** is a formation of its own: two diagonals sharing their middle slot.
6. **A hinge** is a formation of its own: one end unbreakable is its pivot and the rest of the line turns about
   it, its swing of steps one way and as many back, or all the way round.
7. **Bigger formations, and a pull toward growth** (2026-12-14): the catalog goes past 8, to 14, and the longer
   the board stays at its size, the likelier a reshape takes a bigger jump (section 3).
8. **A pull from the level's completion** (2026-12-15): the further the player is through a level, the likelier a
   reshape takes a template with more unbreakables (section 3).
9. **The whole catalog from the first level with unbreakables** (2026-12-17): every template is dealt from level
   5, and on the water every template holds 5 or more (section 6).
10. **A formation that moves on every level** (2026-12-17): a pull toward the templates that move that grows with
    the level's completion until one is picked, and from 80% of the level one for certain when one fits
    (section 3).
11. **Sliders, spinning tubes and long tunnels** (2026-12-17), favouring formations that move, and of the
    other moving shapes drawn with them, the propeller and the boomerang (section 12).

Still open:

- The starter catalog in section 8: its templates, their levels, and the largest total of 8.
- The assist's threat ease no longer touches unbreakables: reinforcements were its formation half, and the
  calls are not eased by the player's need. Whether a template's calls should be (fewer called at the last
  heart) is for the pace phase.

## 12. Sliders, spinning tubes, long tunnels, propellers and boomerangs

Five additions, all but the tunnels formations that move. Like every shape, a template names only their
make-up: where each stands, which way it leans and which way it first goes are found on the board at each
reshape, among the spots that fit.

- **Slider** (`FormationShape.Slider`, `FormationSlider`): a block of rows of its length, its height of rows,
  each row one step down a diagonal from the one above, so it stands as a parallelogram. On every beat the
  whole block slides one slot, along its rows (left and right) or along a diagonal (up and down); its travel
  (`Swing`, 1 to 6) of slots one way, then as many back, as a hinge swings. A balloon in a slot it slides into
  takes the slot its row's tail leaves. A slide that would close the wall, or meets something it can't trade
  places with, sends it back the other way. Every slot of its travel is kept clear of the template's other
  parts, so a template may hold several sliders that never meet. One that slides along its rows keeps the
  rows' bottom clearance.
- **Spinning tube** (`FormationShape.SpinningTube`): a tube of length 2 to 4 that turns 60° on every beat about
  the middle slot of its free line, as a spinner does, and turns back on the board's turn-back beat. Its walls
  are off the lines through that slot, so the turn rotates any slot (`HexCoordinates.Rotate`), the spinner's
  turn for every shape that turns about a centre. It is planned where it can turn all the way round, its walls
  above the clearance at every turn and above the rows' clearance when level; the disc it sweeps is kept clear.
  The free line turns with it, so a ball runs through only when it lines up with the shot. Length 5 is left
  out: it has room to turn in three places on the board.
- **Long tunnels**: tubes joined end to end, as before, where every join is a 60° bend that takes two more
  members to close its outer corner: level into slanted, or now one slant into the other. A straight run is
  one longer tube, so a joined tube that runs straight on is not taken. Chevrons and S-bends come of this; a
  stair (slant, level, slant the same way) does not, as its third tube's free line runs into the second's
  wall.

- **Propeller** (`FormationShape.Propeller`): three arms of one or two members, a third of a turn apart, from
  a hub member, turning about the hub as a spinner does. **Boomerang** (`FormationShape.Boomerang`): two arms of
  one or two, 60° apart, from the member at its point, turning about that member. Both are spinners in every
  other rule (`FormationSpinner`'s centre rule and turn, the disc kept clear, the turn-back beat); a template
  pairs a two-arm one with a one-arm one, as two discs of two fit the board in very few places.

The gear, carousel and pulse drawn alongside these were not taken up.
