@page plan_formation_catalog Formation catalog

# Formation catalog

> Plan for unbreakables that only ever stand in formations. On each reshape the formation clock picks a
> template from a catalog: a set of formations (a 3-spinner and a row of 3, three snakes of 2, ...) whose
> rules match the scenario, the level and the board at that moment. The template is filled with the
> unbreakables on the board, and new ones are spawned for whatever it needs past them; none is ever removed.
> Where each formation of the template stands is found on the board each time, so a template is familiar by
> its make-up, not by its place.

**Status:** proposed on 2026-12-13, awaiting the owner's go-ahead.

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
| Parts | Each a shape and a member count: `Spinner 3`, `Row 3`, `Snake 2`. A part's shape is one of today's (row, either diagonal, cover, ring, spinner, snake). |
| Scenarios | Sky, Meadow, Water, Bonus: where it may be picked. |
| From level / to level | The levels it is dealt on; open-ended by default. |
| Weight | Its share among the templates that match. |

Its **total** is the sum of its parts' members. The catalog is a config asset of its own
(`FormationCatalog.asset`, read through `IFormationCatalog`), edited in the inspector as a list.

## 3. Matching and picking

On a reshape, with N unbreakables on the board:

1. **Rules.** A template matches when its scenario and level rules hold, its total is at least N (none is
   removed), and its total less N is no more than a reshape may spawn (section 4).
2. **Board.** It is then dry-run on the board: its parts are planned one after another, the hardest to place
   first (a cover needs a host, a ring or spinner a centre, a row or snake a clear row), each on the slots the
   parts before it left. The planner is today's `FormationPlanner`, which already knows the clearances, the
   walls a shape must not close, the static actors (mushrooms, bushes, puffs) and a cover's hosts. A template
   matches only if every part finds a spot.
3. **Pick.** One is picked at random by weight among those that match, leaving out the template that just
   stood unless it is the only one.
4. **Place.** Each part's spot is a random pick among its cheapest few (`SpotChoices`), as today, so the same
   template stands somewhere else each time. The unbreakables on the board are given out to the parts by the
   planner's travel cost; whatever a part still lacks is spawned for it.

When nothing matches (a crowded board), the template that stood is planned again; when even that fails,
everything stays where it stands until the next reshape.

Because unbreakables now only enter through a template, the board never holds more than the last template's
total, so a template that takes them all always exists. The catalog holds templates up to the largest total a
level allows (section 6).

## 4. Filling a template

The unbreakables a template still lacks are **called from the spawner**: they come in with the next clock
line, in the columns below their slots where the line has room (the rest with the line after), and rise red
to their place. A part stands as soon as its members are in; one still waiting for a member already holds its
spot.

This takes over from reinforcements and from unbreakables in the level's mix: the level generator no longer
deals them, `RollReinforcements` and the spawner's reinforcement counter go, and a called unbreakable carries
the part it is for, not a count. At most one line's width (6) is called per reshape.

The formation clock now runs from the level unbreakables unlock on, even with none on the board, so its first
reshape fills the first template. On levels that deal no threats (the bonus level, extra-colour levels)
templates still re-form what stands, but call none: a template must then total exactly N.

## 5. No lone unbreakables

- **Gone:** the lone roam (`RelocateOneRoamer`, `LoneHoldCycles`), joining a snake's tail, and break-ups.
  A formation that loses members (an unbreakable popped, or pushed off the board) keeps the rest standing,
  still blue, until the next reshape takes them into the next template.
- **A shape change never drops members:** the next template takes every unbreakable on the board.
- **The red look shows only while an unbreakable rises or glides to its place in a formation**, and turns blue
  when it stands. The motion light, which goes blue the moment a member is given a slot, follows the same rule.

## 6. Difficulty

The catalog's level rules and weights replace the level generator's unbreakable counts: an early level deals
only small templates, later ones bigger and mixed ones. The largest total stays where it is today: 8 (a level's
4 and the reinforcement ceiling of 4). The pace is checked on the Legion against today's, by where each bot
skill first loses, before it ships (`Tools/playtest/device_copies.py`).

## 7. The meadow's snakes

On the meadow every template is snakes only, written as a count of snakes and their lengths, 2 members at
least: 1×2, 1×3, 2×2, 1×4, 3×2, 2×3, 1×6, 2×4 ...

**Snakes keep walking through a reshape.** The new template's snakes are made from the ones walking: the
longest snakes stay as the longest parts, a snake longer than its new part leaves its tail behind as the head
of another, a snake shorter than its part gains members at its tail (one walking off the end of another, or
one called from the spawner). Only the members that change snakes glide, red, to their place. A snake no
longer lines up as a row again on a reshape. The snake cap (`MaxUnbreakableSnakes`) goes; the template says
how many.

## 8. A starter catalog

Totals and levels to tune with the sweeps; the names are what a player could come to know them by.

| Template | Parts | Scenarios | From level |
|---|---|---|---|
| Pair | Row 2 | Sky, Water | 5 |
| Row | Row 3 | Sky, Water | 5 |
| Slash | Diagonal 3 | Sky, Water | 6 |
| Guard | Cover 3 | Sky, Water | 6 |
| Wheel | Spinner 3 | Sky, Water | 8 |
| Twin rows | Row 2, Row 2 | Sky, Water | 9 |
| Halo | Ring 4 | Sky, Water | 10 |
| Cross | Diagonal 3 each way | Sky, Water | 12 |
| Wheel and row | Spinner 3, Row 3 | Sky, Water | 14 |
| Big wheel | Spinner 5 | Sky, Water | 16 |
| Halo and guard | Ring 4, Cover 3 | Sky, Water | 18 |
| Fortress | Spinner 5, Row 3 | Sky, Water | 22 |
| Worm | Snake 2 | Meadow | 5 |
| Long worm | Snake 3 | Meadow | 5 |
| Twins | 2 × Snake 2 | Meadow | 6 |
| Serpent | Snake 4 | Meadow | 8 |
| Brood | 3 × Snake 2 | Meadow | 12 |
| Pair of threes | 2 × Snake 3 | Meadow | 14 |
| Great serpent | Snake 6 | Meadow | 18 |
| Two serpents | 2 × Snake 4 | Meadow | 24 |

## 9. Code

- `Configuration/Balloons/FormationCatalog` (template list, `IFormationCatalog`), its asset, and its README
  section.
- `Balloon/Formation/TemplateSelector` (pure: rules, dry run, weighted pick) over `FormationPlanner`, which
  learns to plan a part on the slots the parts before it left.
- `UnbreakableFormationService`: a reshape picks a template and applies every part at once; the calls to the
  spawner; snakes re-made from the walking ones. The lone, roam, join and break-up paths come out.
- `BalloonSpawner`: called unbreakables, each for its part; the level mix's unbreakable entry and the
  reinforcement path come out.
- `UnbreakableFormationLook` and the motion light: red only on the way to a slot.
- Cheats: pick a template by name (in place of the shape flags); the stage tool and the README shots move to
  templates.
- Docs: `Balloon/Formation/README.md`, `Balloon/Spawner/README.md`, `PLAN-UnbreakableFormations.md` (marked as
  replaced in these parts), `PLAN-MeadowMushrooms.md`'s snake notes.

## 10. Phases

1. **Catalog and selector:** the template data, the asset with the starter catalog, the selector and the
   planner's multi-part dry run. Tests: rules, totals never below N, parts not overlapping, a cover with no
   host not matching, random placement among the cheapest spots.
2. **Templates on the board (sky and water):** reshapes pick and apply templates, calls to the spawner, the lone
   paths and reinforcements out, the clock running with none on the board. Tests on the service and spawner.
3. **The meadow's snakes:** snake templates, re-made from the walking ones.
4. **Look and docs:** red only on the way in, READMEs and plans.
5. **Pace:** a Legion sweep against today's build; tune levels and weights.

Each phase ends with the review protocol (architect, tests, reviewer), then the owner's sign-off.

## 11. Decisions for the owner

1. **Where called unbreakables come from:** rising with the next line from the bottom, red, to their slot
   (proposed, as every balloon enters today), or appearing in place on their slot.
2. **A formation that loses members** keeps the rest standing, blue, until the next reshape (proposed), or
   its survivors re-form at once.
3. **The starter catalog** in section 8: the templates, their levels, and the largest total of 8.
