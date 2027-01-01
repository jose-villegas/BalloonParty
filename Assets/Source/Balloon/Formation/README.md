# Balloon/Formation

Unbreakable balloons keep one clock, the **beat** (`BeatSeconds`, 1.7 s of play), and every
`BeatsPerCycle` (2) beats make a **cycle** (3.4 s). An unbreakable snake steps `SnakeStepsPerBeat` (2) times
a beat, on the beat and the off-beat (every 0.85 s), so it walks quicker than the tough snake. An unbreakable
only ever stands in a **formation**. The whole board reshapes together, every `ReshapeEveryCycles` (6) cycles
(20.4 s), the run's first cycle included: the board takes a **template** from the catalog, a set of formations
that stand together (see "Templates" below), and every unbreakable on the board goes into one of its formations.
In between, every formation holds the shape it has, whatever the shape. While a formation stands, its members
float in midair: the balloons below rise until they reach the formation, and spawn lines stop under it.

Several formations can stand at once: a template is several of them, so two lines can stack into a blockade.
Nothing deals unbreakables to the board but the formations. When a template needs more than the board holds, the
formation service calls the missing ones from the spawner, and each rises from below to its slot. A formation that
loses members keeps the rest standing until the next reshape, which takes them into a template they have the
numbers for.

Tough balloons (toughs and toughers) gather too, but only into one snake of their own. It starts from the
biggest group, every other tough falls in behind its tail, and it walks through the balloons in its way. See
"Tough snakes" below.

## Contents

| File | What it does |
|---|---|
| `FormationShape` | The shapes: `Horizontal`, `DiagonalDownRight`, `DiagonalDownLeft`, `ItemCover` (three to six around a balloon carrying a bomb, a snipe or a lightning, or around a gift balloon, shielding it from the cannon: below it first, then its sides, then above), `Snake` (a line that walks the board), `Ring` (four or five round one slot, turning on the beat) `Spinner` (a straight line of three or five turning about its middle member on the beat), `Tube` and `SlantedTube` (two level rows, or two parallel diagonals, of the same length with one free line between them), `Cross` (two diagonals of one odd length sharing their middle slot) `Hinge` (a line of two to four turning about its end member, back and forth), `SpinningCross` (a cross turning about its middle member on the beat), `SpinningTube` (a tube of lines of two to four turning on the beat about the middle slot of its free line), `Slider` (a block of rows that slides along its rows or a diagonal, back and forth), `Propeller` (three arms a third of a turn apart about a hub member) and `Boomerang` (two arms 60° apart from the member at its point), both turning on the beat; only templates deal the last nine |
| `FormationShapes` | A set of those shapes, one bit each: the cheat `CheatState.FormationShapes` keeps a board's templates to those made of them. `Allows(shape)` asks it |
| `SnakeWalk` | Where a snake's head steps next: straight on if it can, else the gentlest open turn |
| `FormationHinge` | A hinge's geometry, pure: the slots its arc sweeps about its pivot, and whether a slot can be a pivot for an arc. Its turn is the spinner's (`FormationSpinner.TryTurn` with the pivot as centre) |
| `FormationSpinner` | A spinner's geometry, pure: whether a slot can be a spinner's centre, the plan of one turn (any member within reach goes 60° round the centre at its own distance, `HexCoordinates.Rotate`, so it turns a hinge's line, a spinning cross, a propeller, a boomerang and a spinning tube's walls alike; balloons in the way traded out), and where a slot lies on the lines through a centre |
| `FormationSlider` | A slider's geometry, pure: its block (rows of its length, each one step down its lean diagonal from the one above), the slots its travel sweeps, and the plan of one slide (every member one slot along the direction, balloons in the way traded out to its rows' tail slots) |
| `FormationMoves` | What every formation that moves as one batch asks of the board: whether a member stands on a slot (`StandsOn`) and whether the batch would close the wall (`ClosesWall`). A turn and a slide both ask it |
| `FormationRing` | A ring's geometry, pure: whether a slot can be a ring's centre, the plan of one turn (each member to the next neighbour round the centre, balloons in the way traded out) |
| `SnakeBody` | Where free toughs fall in behind the tough snake's tail: a line on from it that they take in one batch, the balloons on it moving out to the slots they left |
| `SlotMove` | One actor and the slot it moves to. The service hands the balancer each arrangement and each snake step as a batch of these, and every actor in a batch leaves its slot before any lands. A move with a `Pivot` (a spinner's member) glides round that slot rather than straight |
| `TurnArc` | The glide of a move that turns round a pivot, pure: the points of its arc, and how long the arc is |
| `FormationPlanner` | Pure planning. For one shape it lists every spot on the board where the shape fits, works out how far the members would travel to fill it, and picks at random among the few cheapest spots. It then says which member goes to which slot. It reads the grid but never changes it. `TryPlanPart` plans one part of a template this way, for exactly the part's count: clear of what the parts before it hold (`TemplateLayout`), with the slots its unbreakables can't fill left to be called. |
| `FormationTube` | A tube's geometry, pure: its two lines from an anchor along a direction, and its middle line. For a spinning tube: the anchor that puts the middle line's middle slot on a centre (`AnchorAbout`), whether it can turn all the way round that centre (`TurnsAbout`), the longest length (`MostSpinningLength`, 4) and how far out its walls stand (`SpinReach`, 2) |
| `TubeWalls` | Which outline each slot of a planned template's tubes glows in: a wall is a chain of neighbouring slots, followed through every tube joined to the first and the corners where they bend. `TemplateApplier` gives it to the members (`IWriteableFormationMember.SetOutlineId`) |
| `SnakeDealer` | Pure: deals a snakes-only template (the meadow's) from the snakes walking, longest to longest, a long snake's tail left behind turned round, a short one grown on from its tail by leftovers and then calls; `TemplateSelector` uses it for every such template |
| `TemplateSelector` | Picks the next template from the catalog (`IUnbreakableFormationSettings.Templates`) for a `TemplateQuery`, and plans each of its parts into a `TemplatePlan` (one `PartPlan` each). A tunnel whose joins find no room is retried with its first tube on the next spot, up to 16 spots past the cheapest. See "Templates" below |
| `TemplateLayout` | What the parts planned so far hold and keep clear, for the next part. It remembers the direction of the last tube (`LastTubeDirection`), so a joined tube is never one that runs straight on |
| `FormationAssignment` | One member and the slot it goes to |
| `StandingFormation` | One standing formation: its members, its shape, its id, a snake's heading, whether it is a tough snake (`Armoured`), the balloon a cover or a ring stands round (`Host`, and `HostLit`: only a cover's gets a ring of light), and the centre a ring, a spinner, a spinning cross or tube, or a hinge turns about (`TurnCentre`, a hinge's pivot), its turning way, a hinge's swing and where it stands in its arc (`Swing`, `SwingAt`), and for a slider its direction first (`Heading`), whether it is going that way or back (`Clockwise`) and its travel and place in it (`Swing`, `SwingAt`) |
| `UnbreakableFormationService` | The controller, and the only one of these the rest of the game sees. The balancer calls it on the clock (`ArrangeOnCycle`, `StepSnakes`, `TurnOnTheBeat`, `StepToughSnake`, `GatherToughSnake`); it counts the run's cycles, watches the grid for members lost, and hands each call to the plain classes below, which it makes itself (they are not in the DI container). While they move members it tells the grid's changes apart from a member being lost |
| `FormationRoster` | The formations standing now and who is in them: hands out formation objects and their ids, keeps the flat list of every member and the members still on their way to their slots (called, or dealt to another snake), and lets members go when their formation ends or they leave the board. It owns the `CoverHolds` |
| `CoverHolds` | Holds the balloon a cover or a ring stands round in its slot for as long as the formation stands round it, lets it go when that ends, and keeps the list `ICoveredHosts` hands the views |
| `TemplateApplier` | The reshape: picks the template (`TemplateSelector`), hands each of its parts the standing formations in order (keeping their ids), moves every unbreakable into its slot and the balloons out of the way in one batch, lines up the snakes laid out as rows (a dealt snake goes on as dealt), starts the rings, spinners, spinning crosses and tubes and hinges turning and the sliders sliding, and calls the unbreakables the template lacks (`IUnbreakableCaller`) |
| `ToughSnakeKeeper` | The toughs' snake: starts it from the biggest group of touching toughs, takes each free tough in at its tail, closes the gaps a popped member leaves, and steps it on its own clock |
| `SnakeStepper` | Steps a snake, unbreakable or tough, once along the board (`SnakeWalk`), and answers what every formation's moves ask: whether a member is held for a lance's discharge, the shot wall a move must not close, and a direction's heading in world space |
| `FormationTurner` | Moves a formation once a beat: turns a ring, a spinner, a spinning cross or tube, a propeller or a boomerang once about its centre (`FormationRing`, `FormationSpinner`), a hinge about its pivot, or slides a slider one slot (`FormationSlider`), going back when it can't pass or a hinge or slider reaches the end of its arc or travel. `MovesOnBeat` names every shape it moves, `TurnsOnBeat` those of them that turn. On the board's turn-back beat it turns every ring, spinner, spinning cross, spinning tube, propeller and boomerang standing the other way |
| `IUnbreakableCaller` | How the service brings an unbreakable a template lacks onto the board: `Call(slot)` hands back the unbreakable now rising to that slot, or nothing. `Balloon/Spawner/CalledUnbreakables` answers it |
| `IToughSnakeBody` | The tough snake's members, head first, for the view that draws its springs (`Balloon/View/ToughSnakeSpringView`) |
| `ICoveredHosts`, `CoveredHost` | The balloons item covers stand round now, each with its formation's id and the world centre of its slot, for the view that draws a ring of light over them (`Balloon/View/FormationGlowHosts`). A ring's centre balloon is not listed. The service holds each host in its slot meanwhile, through `Balloon/Model/IWriteableCoverHost` |

## The clock

`BalloonBalancer` keeps the beat (`TickStepClock`): it counts seconds of play, and a pause holds it. The
rhythm comes before anything else, so a doomed shot's last glide, which freezes the rest of the board,
doesn't hold the beat: an unbreakable snake steps on its tick right through it, a ring or a spinner turns on its beat
right through it, and a cycle that
falls due in the glide runs in the balance after it. A ring, a spinner, a spinning cross or tube, a hinge or a slider
moves once a beat (`TurnOnTheBeat`), on the beat and not on a snake's off-beat step; one formed or re-planned in
the balance that moves it waits for the next beat. The balancer asks for turn beats while any such formation
stands (`FormationRoster.HasBeatMover`), whether or not a snake does. The service counts the cycles it arranges in the run (a run reset starts the count over). The run's first
cycle and every `ReshapeEveryCycles` (6) after it is a **reshape**, one for the whole board: only then does the board take up a template, so a formation holds its
shape between reshapes, losing members or not. Turning back can be one beat for the whole board too: every
`TurnReverseEveryCycles` cycles every ring, spinner, spinning cross, spinning tube, propeller and boomerang standing turns the other way, together, and a
formation formed on that very cycle keeps the way it started. It is 0, off: a ring or a spinner turns one way for
as long as it stands, and the next one formed on the reshape starts its own way. An unbreakable snake steps `SnakeStepsPerBeat`
times a beat, evenly spaced. On every cycle the balancer asks the service to `ArrangeOnCycle`, which does the reshape when one is due. The
cycle falls whether or not an unbreakable is on the board, so a reshape can call the first ones. The beat runs
with no snake too, so the snakes' steps and the cycles keep one rhythm. The tough snake keeps its own clock
(`ToughSnakeStepSeconds`, 1.5 s): it has no shape to change and nothing to hold, so it steps on its own.

Other things on the board keep the same rhythm through `IBoardBeat` (`Balloon/Controller/`), which the
balancer implements: `OffBeats(share)` is how many off-beats have passed in the run, an off-beat falling
that share of a beat after each beat (`BalloonBalancer.OffBeatsAt` is the pure count, from the beats passed
and how far the clock stands toward the next). A reader keeps no timer, only the count it last saw. Bubble
clusters merge on theirs, a quarter beat in (`IRipeBubbleSettings.MergeOffBeat`), which falls between a
snake's step on the beat and its step half a beat in (`Plans/PLAN-RipeBubbleCluster.md`, decision 19). The
count follows the beat exactly: a pause holds it, a doomed glide does not, and a run reset starts it over.
With the flight pulse switched off (`FlightRebalanceInterval` 0) the balancer moves nothing, snakes
included, but still counts the beat for its readers. So `BeatSeconds` and `SnakeStepsPerBeat` now pace the
bubbles' merging as well as the unbreakables.

`OffCycles(share)` is the same count over whole cycles. The items with big effects land on theirs, half a
cycle in (`Item/README.md`, `BigItemPacer`), so they arrive between two changes of shape. `BeatsPerCycle`
therefore paces those items too.

## How a formation runs

1. **Cycle.** On each cycle the balancer calls `ArrangeOnCycle`. Most cycles do nothing to the formations: only
   a reshape (the run's first cycle, then every `ReshapeEveryCycles` (6)) takes a template.
2. **Picking.** `TemplateSelector` picks the template from the catalog (see "Templates" below) for the level's
   scheduled scenario and number (see "Scenarios" below), the board's count of unbreakables, and how many the
   board may call: a line's width, none on an extra-colour level, which has no threats and so only re-forms what
   stands. An unbreakable that awaits a lance's discharge (see "Plowed by a lance" under "Snakes") holds its slot,
   so the board waits for the next reshape. When no template fits, every formation holds the shape it has
   until the next reshape, and a cover keeps its balloon.
3. **Moving in.** Every unbreakable on the board goes into one of the template's formations, in one batch of moves
   that the balancer carries out at once (`SlotMove`), so a part may stand where another part's member leaves. The
   template's parts take over the standing formations in order, each keeping its id; a part past them takes up a
   new formation, and a formation past the parts is let go with its members all given to the parts. Each member is
   marked in formation (`IWriteableFormationMember.SetInFormation`) and is never marked out on the way, even for a
   moment. A balloon on a slot of the template goes, in the same batch, to the nearest slot a member left or empty
   slot the template doesn't use; those on the members' slots go first, so every member lands on a free slot, and
   one on a slot called from the spawner (below) takes what is left. A snake part laid out as a row sets off along
   it east or west at random (a dealt one walks on as dealt, see "The meadow's snakes"); a ring, a spinner, a spinning cross, a spinning tube, a propeller or a boomerang starts
   turning, either way at random, a hinge swings clockwise from the start of its arc, and a slider slides
   along the direction its spot gave it.
4. **Calling.** A part may have more slots than the board has unbreakables for. For each such slot that is empty
   the service asks `IUnbreakableCaller.Call(slot)`, which makes an unbreakable at once that rises from below the
   slot's column straight to it (`CalledUnbreakables`, `Balloon/Spawner/README.md`) and hands it back. The service
   takes it into its part there and then: in formation and anchored, even while it rises. The calls are part of the
   same arrangement as the moves, before the toughs gather, so nothing takes a called slot first. A slot a
   balloon still holds calls no one, and its part stands without it. A formation with a called member still
   rising takes no step or turn until it lands, so the rise and the step never pull it two ways.
5. **Holding.** Every shape holds until the board's next reshape, `ReshapeEveryCycles` (6) cycles on. In
   between, nothing moves but a snake's steps and the rings' and spinners' turns, each the one way it started
   unless boxed in (see "The clock" for the board-wide turn back, which is off).
6. **Losing members.** The service watches `SlotGrid.OnChanged`. When a member leaves the grid (it was pierced,
   or the board was cleared) it drops out of its formation. The rest stay standing, where they are, until the next
   reshape takes them into a template they have the numbers for; a formation is let go only when none is left. A
   formation with a member a lance plowed holds its shape until the reshape after the discharge. `ResetRun`
   releases everything.

## Scenarios

A level carries the scenario it is scheduled in (`IActiveLevelParameters.Current.ScheduledScenario`, a
`ScenarioKind`, in `Configuration/Level/`): the kind of its stretch, whatever the backdrop is showing. The
catalog deals its templates by it (`FormationScenarios` on each template): the meadow's templates are
snakes only (`Plans/PLAN-MeadowMushrooms.md`), the sky's and the water's every other shape. The service
reads it with the level's number each time it picks. A level the generator didn't make (a debug preset) plays on
the sky.

### The meadow's snakes

A template of snakes alone (the meadow's) is not laid out on the board but dealt from the snakes walking on it
(`SnakeDealer`), so they keep walking through a reshape:

- The longest snakes go on as the longest parts, each keeping its formation, its id, its members where they stand,
  and its heading. It walks on in the same balance, its members blue throughout.
- A snake longer than its part leaves the rest of its body behind, turned round so its old tail leads away: that is
  the start of another part, or members for the tails of others.
- A snake shorter than its part grows on from its tail, slot by slot, straight on or turning as little as it can,
  through empty slots and balloons a snake walks through: first with members left over (from the shortest
  leftover), which glide there red, then with ones called from the spawner. It takes no step until they have all
  arrived.
- A part no snake is left for is laid out as a row and called whole, as on any other scenario.

A template whose tails can't grow to their length is not dealt; the reshape picks another, or the snakes hold.

Where the cheats compile in, `CheatState.FormationShapes`, when set, keeps the board to the templates made of
those shapes alone, on any level: the README film (`Editor/ReadmeShotCapture`) pins each formation shot's shape
with it. `CheatState.KeepFormations` makes the unbreakables put down take up a template on the next cycle rather
than on a reshape, calling none, and no reshape moves a formation while none is free.
`CheatState.NoFormations` keeps the board from taking up formations: no template, no snake gathering or walking,
nothing turning (the spawner still deals the toughs together), so the PlayMode tests' board holds still once its
balloons land.

The toughs' snake is not part of a template, so the scenario does not touch it: toughs carried over from a sky
level still gather. A meadow level brings no toughs of its own.

## Snakes

A snake laid out by a template forms as a row, like a horizontal line, of its part's length, and sets off along the
row, east or west at random, led by the member at that end; one dealt from the snakes walking goes on its way (see
"The meadow's snakes"). From then on it takes `SnakeStepsPerBeat` (2) steps
a beat, on the beat and the off-beat (every 0.85 s of play), quicker than the tough snake: the balancer asks the service to `StepSnakes`, right before that
balance's race, or at once in a doomed shot's last glide. The beat is apart from the balancer's 4 s pulse,
which a pause or a doomed glide starts over; a pause only holds the beat. A snake formed or re-planned on a
cycle takes its first step on the next tick, one going on as itself steps in that same balance, and a snake with a
member still on its way (called, or dealt from another snake) waits for it to land.

- The head steps one slot along the snake's heading (`HexCoordinates.Step`, six directions numbered from
  east, clockwise). A balloon there trades places with it, going round the snake to the slot the tail
  leaves (see "Walking through the board" below), so the snake steps on every tick. When that slot is off
  the board, below the row clearance, held by something it can't trade with, or would wall the board,
  `SnakeWalk` tries the gentlest turn instead: 60° right, 60° left, 120° right, 120° left. It never turns
  back.
- Each member behind the head steps into the slot the member ahead of it just left. When a member was
  popped, the one behind it closes the gap, so the snake stays one line.
- **Plowed by a lance.** A piercing shot plows through toughs and unbreakables without popping them and
  shatters them at the next wall, where each was struck (`ProjectileHitResolver.DischargePending`). Until
  then each plowed one holds its slot (`ProjectileRegistryExtensions.AwaitsDischarge`), and the snake splits
  there: the members ahead of it walk on, on the tick, and it and those behind it wait. With the head
  plowed, the tail end leads. Once the discharge pops the plowed ones, the members behind close up at the
  next step. A plowed one never joins a formation or falls in behind the tough snake meanwhile, and a reshape waits for it.
- Boxed in (by toughs, other unbreakables, anchored or static actors, the edges), the snake turns round in
  the same tick and its tail leads the way back. Only boxed in at both ends does it miss a step, and it
  tries the other end on the next tick.

Members stay anchored and blue as they walk (`IFormationMember.Walking`), and the board settles around
each step in the same pulse. The snake keeps the row's limits: never in the bottom
`HorizontalBottomClearance` rows. Like any formation it is made again on the board's reshape, and keeps
the rest of its members standing when some are popped.

The shot solver predicts the pulse's rise but not a snake's step, so a shot that meets a step mid-flight
can play out differently from its prediction.

## Rings

A ring is up to five unbreakables, the count its part asks for (the starter catalog's is four; `FormationRing.MostMembers`
is five), standing in neighbouring slots round
one slot, its **centre**. A slot has six neighbours, and a ring never takes all six, so a gap always stays
open for a shot to reach the centre through as the ring comes round. The plan (`FormationPlanner`,
`FormationRing`) tries each of the six arcs round a centre: the arc's first slot is the neighbour in one
direction (`HexCoordinates.Step` numbers the six from east, clockwise) and the rest follow it clockwise.

- **The centre.** It needs all six neighbours on the board and above the bottom `BottomClearance` rows, so the
  ring can turn all the way round. The centre is empty, or holds a balloon nothing else holds. A balloon
  there stays in its slot while the ring stands (the same hold a cover puts on its host, `HoldHost`), and
  gets no ring of light (see "Look").
- **Turning.** On every beat (`TurnOnTheBeat`; not a snake's off-beat step) the whole ring turns one slot round its
  centre, clockwise or the other way: each member takes the next neighbour in that direction, and the
  members' heading runs along the ring. A balloon in the slot the arc turns into trades places to the slot the
  arc leaves, as one batch (`SlotMove`), as the snake's walk does through the board. The ring starts the way
  at random and keeps that way unless boxed in (the board-wide turn back, see "The clock", is off).
- **Boxed in.** If the next turn meets something the ring cannot pass (a tough, an unbreakable outside the
  ring, an anchored or static actor, anything `SnakeWalk.CanPassThrough` refuses), it turns back at once and
  tries the other way in the same tick, as a boxed-in snake does. Blocked both ways, it misses the beat. A
  member a lance plowed stops the whole ring until the discharge (see "Plowed by a lance" under "Snakes"),
  since the ring turns as one. The no-wall rule (see "Rules a formation keeps") applies to each turn: a turn
  that would link the board from wall to wall is as good as blocked.
- **Holding and changing.** A ring holds until the board's next reshape, when its members go into the next
  template, and keeps the rest standing if some are popped, like any other formation.
- **Keeping clear.** A ring keeps every slot it sweeps as it turns clear of the template's other turning parts, so
  two rings, or a ring and a spinner, never turn into each other.

The shot solver predicts the pulse's rise but not a ring's turn, as it does not predict a snake's step.

## Spinners

A spinner is a straight line of three or five unbreakables through one slot, its **centre**, which the member in
the middle holds. On a hex grid a line through a slot is the flat one or one of the two diagonals. It has five
members or three, as its part asks. It turns about its middle member,
the way a clock hand turns about its pin.

- **Turning.** On every beat (`TurnOnTheBeat`) the line turns 60° about the middle member: flat, one diagonal, the
  other diagonal, flat again. Six beats bring every member back to its own slot. The middle member stays where it
  is. A member one slot out goes to the next neighbour of the centre, and a member two slots out goes to the next
  slot two out (`FormationSpinner.TryTurn`). A balloon a member lands on trades places to the slot that member
  left, as one batch (`SlotMove`). Each member glides along its arc round the centre (`TurnArc`), all of them in
  the time the longest arc takes, so the line turns about its middle as one; the balloons traded out go
  straight. The spinner starts the way at random and keeps that way unless boxed in, as a ring does.
- **Boxed in.** As for a ring: blocked one way, it turns back at once and tries the other way in the same tick;
  blocked both ways, it misses the beat. A member a lance plowed stops the whole spinner until the discharge. The
  no-wall rule (see "Rules a formation keeps") applies to each turn.
- **The centre.** A centre needs every slot up to the line's reach (two out, for the line of five) along all six
  directions on the board and above `BottomClearance`, so the line can turn all the way round. Its own row must
  also lie above `HorizontalBottomClearance`, since its flat phase is a line across the board. The planner
  (`FormationPlanner`) offers one spot for each centre, the cheapest of its three lines, so the pick among the
  cheapest spots does not keep landing on one centre.
- **No host.** Nothing is held at a spinner's centre but its own middle member. It holds no balloon the way a
  cover or a ring does, and gets no ring of light.
- **Heading.** Each member except the middle one heads along its own arc round the centre, the way it is turning,
  and is marked walking. The middle member keeps the heading it has and is not marked walking.
- **Holding and changing.** A spinner holds until the board's next reshape (6 cycles are 12 beats, two whole
  turns, so it stands as it formed unless it was boxed in on the way), then its members go into the next
  template, and the rest stand if some are popped, like any other formation. It keeps clear of the slots the
  template's other turning parts sweep.

The shot solver does not predict a spinner's turn either.

### Spinning crosses

A spinning cross is two of the three lines through its centre: five members, or nine with arms of two. It is a
spinner in every other way (the same centre rule, the same turn, the same clearances and the same geometry,
`FormationSpinner`). Each beat turns one of its lines into the slots of the other, and the open line, the way
through to its middle, comes round with it. A balloon on the slots it turns into takes the nearest slot the cross
leaves at the same distance out.

### Propellers and boomerangs

A propeller is three arms of one or two members, a third of a turn apart, from a hub member: four or seven. A
boomerang is two arms of one or two, 60° apart, from the member at its point: three or five. Each turns about that
member as a spinner does (the same centre rule, the same turn, the same clearances and the same turn-back beat), and
keeps the disc it sweeps clear of the template's other parts. A propeller looks the same a third of a turn round, so
its spot is the cheapest of its two ways; a boomerang's is the cheapest of the six ways it can point.

## Hinges

A hinge is a straight line of two to four unbreakables whose end member is its **pivot**. On every beat the rest
of the line turns 60° about the pivot, which never moves, the way a gate swings on its hinge.

- **Swinging.** Its part's `Swing` says how many steps it takes one way before it swings back: from the start of
  its arc it turns clockwise that many beats, then as many anticlockwise, and so on (`StandingFormation.SwingAt`
  counts where it is). A swing of 6 takes it all the way round instead, on round one way, like a spinner turning
  about its end. The turn is the spinner's (`FormationSpinner.TryTurn`, the pivot as its centre): each member goes
  60° round the pivot at its own distance, balloons in the way traded out, the no-wall rule kept.
- **Boxed in.** Blocked, it swings back early, as a spinner turns back, but never past either end of its arc:
  blocked at an end, it misses the beat. So that it can swing from its first beat, the planner only stands it
  where every slot of its arc is empty, a balloon it trades places with, or an unbreakable moving into the
  template. The board's turn-back beat (`TurnReverseEveryCycles`) leaves it alone; a
  hinge of swing 6 turns back with the rings and spinners.
- **The pivot.** The planner (`FormationPlanner`) offers one spot for each pivot, the cheapest of its arcs, and
  the line stands at the arc's start, along its first direction. Every slot the arc sweeps must be on the board and
  above `BottomClearance`, and an arc that passes east or west lies flat across the pivot's row, which must then
  lie above `HorizontalBottomClearance`. The arc's slots are kept clear of the template's other parts.
- **Heading.** As a spinner's: each member but the pivot heads along its arc and is marked walking; the pivot
  keeps its heading.

## Spinning tubes

A spinning tube is a tube (two level rows or two parallel diagonals with a free line between them) of lines of two
to four, turning on the beat about the middle slot of its free line, as a spinner turns about its middle member. A
tube of five is left out: it has room to turn all the way round in too few places.

- **Turning.** On every beat the whole tube turns 60° about that slot: level, one slant, the other slant, level
  again. Its walls stand off the lines through the slot, so each member goes 60° round that
  slot (`HexCoordinates.Rotate`, which `FormationSpinner.TryTurn` uses for any member within reach, `SpinReach`
  (2) out). The free line turns with the walls, so a ball runs through only when it lines up with the shot.
  Balloons in the way are traded out as a spinner's are, and the no-wall rule applies to each turn.
- **Turning back.** It starts either way at random and turns back at once when blocked, as a spinner does. It also
  turns the other way on the board's turn-back beat, with the rings and spinners.
- **The centre.** The planner (`FormationPlanner`, `FormationTube.TurnsAbout`) stands it only where all six turns
  stay on the board and above the clearances: its walls above `BottomClearance` at every turn, and above
  `HorizontalBottomClearance` when it lies level. Every slot its walls turn through must be passable (empty, a
  balloon it trades places with, or an unbreakable moving into the template), so it can turn from its first beat. The
  disc it sweeps is kept clear of the template's other parts.
- **Heading.** As a spinner's: every member heads along its arc round the centre and is marked walking.

## Sliders

A slider is a block of unbreakables: `Length` wide, `Height` rows, each row one step down its **lean** diagonal
(south-east or south-west) from the one above, so it stands as a parallelogram. On every beat the whole block slides
one slot.

- **Sliding.** It slides along its rows (east or west) or along a diagonal (the other four ways), the way its spot
  first gave it (`StandingFormation.Heading`). Its `Swing`, 1 to 6, is its travel: that many slots one way, then as many
  back, as a hinge swings (`SwingAt` counts where it is, `Clockwise` says whether it is going forth or back). Each
  member goes one slot along the direction (`FormationSlider.TrySlide`). A balloon in a slot it slides into goes to the
  tail slot of that row, the one the row leaves, as one batch (`SlotMove`).
- **Blocked.** It slides back at once when something it can't trade places with stands in the way, or when the slide
  would close the wall (see "Rules a formation keeps"); blocked both ways, it misses the beat. A member a lance
  plowed holds it until the discharge. The turn-back beat leaves it alone, as it does a hinge.
- **Keeping clear.** Every slot of its whole travel is kept clear of the template's other parts, so a template may
  hold several sliders and they never meet. One that slides along its rows keeps the rows' bottom clearance
  (`HorizontalBottomClearance`), since its rows are lines across the board; one on a diagonal keeps `BottomClearance`.
- **Where it goes.** It has no centre. The spot the planner chose gives it its lean and the direction it first
  slides (`FormationPlanner.SlideDirection`); the applier starts it at the start of its travel.

## Tough snakes

The board's toughs and toughers (`ToughBalloonModel`, an `IArmouredFormationMember`) are one body: a
single snake of their own. It walks through the board as an unbreakable snake does, but slower, on a clock
of its own: a step every `ToughSnakeStepSeconds` (1.5 s) of play, held by a pause or a doomed glide
(`BalloonBalancer`). And it keeps to one row near the top, whereas an unbreakable snake may walk anywhere above the bottom rows.
Toughs never join an unbreakable formation, and unbreakables never join theirs.

- **Starting as one body.** The initial fill deals the toughs side by side on one line
  (`Balloon/Spawner/README.md`), so they rise together as the snake's body. The toughs form up the moment
  `ToughSnakeMinMembers` (2) of them are on the board, without waiting for them to land: a tough still gliding in counts
  at the slot it is heading for. So the run is the snake while it rises, anchored, and the balancer, which
  leaves a formation's members be, never pulls it apart. It starts from the biggest group of touching
  toughs, so it starts where most of its body already is and not in a pocket the rest can't reach: that
  group's tough in the deepest row starts it, where it stands, the farther west on a tie, the west end of
  the run. Hits left play no part. The head is never one
  in the bottom `HorizontalBottomClearance` rows, which a snake never walks. It heads away from a free
  tough beside it, so toughs that rise side by side are its body as they stand; with none beside it, it
  heads toward the nearer edge, so its body has room behind it. Every other tough then lines up behind it
  at once (`SnakeBody`): a line of slots on from the head, following the toughs where they stand and
  otherwise bending as little as it can. A balloon on that line moves out to a slot one of the toughs
  left. The balancer asks every frame (`ToughsDueToGather`), so the snake forms the moment it can, not at
  a wave start or on a beat, and even while a level's transition holds the board, when the next level's
  toughs rise (`BalloonBalancer.FormToughsInTheLevelTransition`; only the form-up runs then, no step and no
  balance). The balance a line calls forms them up too, without waiting for the next frame's tick, so a
  tough or tougher a line brings flies from its entry straight to its place behind the tail. It takes its
  first step the moment its head has landed
  (`ToughSnakeLanded`), so the toughs are moving as soon as they arrive at a level's start.
- **Falling in at the tail.** A tough that rises later falls in behind the tail the moment it appears,
  the same way, gliding straight to its place. Where nothing on from the tail can take it (toughs,
  unbreakables, anchored actors and anything static block the line) but the head has room, it falls in at
  the head instead: the snake turns round, as it does in a dead end, and the old head's end is its tail.
  Where neither end can take it, it waits until something on the board changes and tries again, unless
  more toughs are free than the snake holds (a snake boxed in a pocket among bushes): then it starts over
  from the biggest group.
- **Closing up.** When a member pops, the members behind it close up at once, each into the slot of the
  one ahead, so the body stays one line between steps (a balloon in the first one's way goes round to the
  slot the tail leaves). One with nowhere to go waits for the next step, whose trail closes the gap.
- **Walking through the board.** A board in play is nearly full, so a snake that only steps into empty
  slots would hardly move. Every snake, the tough one and the unbreakables', walks through balloons
  instead: its head may step into a slot
  held by a balloon that moves and is held by nothing (`SnakeWalk.CanPassThrough`), and that balloon
  goes round the snake to the slot the tail leaves. When a tough joins in the same step, the tail's slot
  is the joiner's, so the balloon takes the joiner's slot instead. Toughs and unbreakables (free or in a
  formation), anchored actors and anything static still stand in its way, and then it turns as any snake
  does. The balancer carries out each step as one batch (`SlotMove`): every mover leaves its slot before
  any lands, so the head and the balloon it passes can trade slots.
- **Keeping to its row.** The tough snake heads for `ToughSnakeRow` (1, the row below the top) and walks
  along it (`SnakeWalk.TryStepTowardRow`). Below it, the head climbs: north-east or north-west, the way it
  leans first; with both taken it walks along its own row, and steps down only when nothing else is open. On
  the row it walks only east or west, so once the body has followed the head up, the whole snake slides
  along the row; until then the body trails below, and a tough that falls in at the tail climbs with it.
  At the board's edge, or against something in its way, it turns round, its tail leading, and slides back.
  Boxed in at both ends (an unbreakable formation or a mushroom on the row), the leading end dips to the row
  below to get round, and climbs back on the next step. A head above the row steps down to it. The row is
  never deeper than the last row a snake walks (`HorizontalBottomClearance`).
- **Keeping its shape.** The snake never re-orders: each member walks into the slot the one ahead of it
  left, a tough that's hit keeps its place, and one that joins stays at the tail. Boxed in, the snake
  turns round like any snake, its tail leading, and walks on in the same order.
- **Walking until the last pops.** The tough snake has no template to take up, so it never holds or
  re-plans: it walks on with whoever is left. When its last member pops it ends, and the toughs on the board
  start another at once. Nothing calls toughs to it.
- **No wall from toughs.** A tough gives way to enough hits, so it never counts toward the wall across the
  board (`ShotWall.Walls`), and the tough snake's step skips that check.

Members are anchored (`IBalanceAnchor`) while in their snake, exactly as unbreakables are. Its members
look like any tough. As a trial (`IBalloonsConfiguration.ToughSnakeSprings`, on; the Tough Snake Springs
cheat flips it in play), a spring joins each pair of neighbours in the snake, tied to their knots
(`Balloon/View/ToughSnakeSpringView`). Each is a line of points joined by springs between the two knots, the
way the launch screen's spring line is simulated (`Shared/Math/SpringChain`): a little longer than the gap
between neighbouring slots, so it sags while the pair stands side by side, stretches as the one ahead steps
away and swings as the one behind catches up. A spring lasts as long as the same pair stands next to each
other; a pop or a joiner ties a new one. A spring shows only once both its balloons are on screen, and it
reveals: it grows out of the knot ahead and reaches for the one behind until it ties on (`Reveal Seconds`), then
stays tied. A snake's springs reveal head to tail, each once the one ahead has tied on. A tough flying in to
the tail shows no spring while it is further than `Attach Distance` from the tail, then the spring grows and
reaches for it as it closes in, and ties on as it arrives. Each spring is drawn on its knot's layer, so the
scene capture sees it as it sees the balloons: it casts the soft shadow and takes the bounce light
(`Display/README.md`). When a level hands its board off, the level-up's ascent or the loss restart's pop
wave, the tied springs stay with the balloons they tie and ride out with them (the view is outgoing
content, `ITransitionOutgoingContent`); each drops once either balloon is popped or pooled. A spring is white
with a faint checker along it (`Colour` and `Checker Colour`, `Checks Per Unit`), so it reads as textured; the
checker is tiled along the line, so it follows the spring as it swings, not the screen.

## Rules a formation keeps

- **Room on a full board.** A formation slot must be empty, already hold one of the unbreakables it is
  planning with, or hold a balloon that can trade places (one that moves and nothing holds:
  `SnakeWalk.CanPassThrough`). That balloon goes to the nearest slot a member left, in the same batch, so a
  full board doesn't keep a template from standing. Each balloon moved counts as
  `FormationPlanner.DisplacedBalloonCost` (3) slots of travel, so where there is room the formation takes it
  instead. A formation never plans over another formation's members, toughs, or anything anchored or
  static.
- **Spawn room.** It never uses the bottom `BottomClearance` rows, so spawn lines always have room to
  enter.
- **No wall across the board.** Two formations could still meet: a row of three beside a snake of four fills a
  seven-wide row, and two lines one row apart can touch end to end. So nothing that moves an unbreakable may link
  the board's unbreakables (and deflectors) from one side wall to the other (`Slots/Grid/ShotWall`). The planner
  drops every spot that would (a long row is kept from spanning the board by this check alone, since a template's
  length is its own), a snake's head turns away from a step that would, and a ring's or a spinner's turn that
  would is refused (it turns back, or misses the beat). A board some other way walled already (the balance
  race floating unbreakables up, say) is no reason to freeze them, so then the check stands aside.
- **Rows stay up.** A horizontal line, a snake's row and a level tube never use the bottom
  `HorizontalBottomClearance` rows: close to the cannon, or across the board, a wall shuts the
  player out. Diagonals leave lanes open, so they keep `BottomClearance`. Their lengths are their parts'. A spinner is the one exception: its flat phase is a
  line across the board, and a flat line of five on the six-column board is one slot short of full width for one
  beat in three. That is accepted for this shape (the owner asked for lines of three or five). The spinner's centre
  keeps above `HorizontalBottomClearance`, and the per-turn wall check still refuses a turn that would link the two
  side walls.
- **A cover is a shield against the cannon.** `ItemCover` stands around a balloon carrying a bomb, a snipe
  or a lightning (the items that hit hardest; the others are left open). It takes three to six unbreakables,
  as its part asks, and fills the item's neighbours in order: the two below it,
  toward the cannon, then its two sides, and the two above only once those are taken. Six surround it.
  With an odd count it tries the left and the right side both and keeps the cheaper. A neighbour off the
  board is shielded by the edge, so the cover skips it; a corner with fewer than three neighbours on the
  board gets none. A slot it takes in `BottomClearance` rules the spot out. Its place is the item's, so it
  never looks for a spot of its own.
- **A cover prefers a gift.** A cover also stands round a gift balloon: any of the four reward balloons
  (`BalloonType.IsReward`: golden, heart, disco ball, nuke; `Balloon/Reward/README.md`), filled in the same
  order. The shape keeps its name (`ItemCover`), which tests and plans use. When both a gift
  and an item carrier could be covered, the gift's spot counts as cheaper by `GiftCoverPreference` (2)
  slots of travel for each member the cover takes (the owner's ask, 2026-11-19). A spot's cost is the slots
  its members travel to it plus `DisplacedBalloonCost` (3) for each balloon they move, so the number reads
  as: the gift is covered unless covering the item carrier would save every member more than 2 slots on
  average. Three unbreakables that would travel 10 slots to cover a heart balloon and 5 to cover a bomb
  cover the heart (10 less 6 is 4, under 5); standing beside the bomb already (2 against 10), they cover
  the bomb. Where a gift's spot comes out cheapest, the pick among the `SpotChoices` cheapest stays among
  gifts' spots, or the dice would hand the cover to the item carrier as often as not. At 0 there is no
  preference and the pick is as it was. With gifts as hosts a cover finds a spot on more boards, so covers
  form more often than when only items drew them.
- **Members keep their slot.** A member already standing on a formation slot keeps it: assignment
  takes the nearest pairs first, so its distance-0 pair always wins. As a result, no member ever has to
  move into a slot another member still holds.
- **A ring's centre is held but not lit.** A ring holds the balloon at its centre in its slot while it
  stands, the same hold as a cover's host (`HoldHost` sets `StandingFormation.Host` for both), so nothing
  that balances the board moves it out of the ring. It is not listed in `ICoveredHosts`, though: only a cover's
  host is (`StandingFormation.HostLit`), so the centre gets no ring of light (the owner's ask, 2026-11-21). The
  next two bullets are written for a cover's host; a ring's centre is held and let go the same ways.
- **A cover has a host, and holds it.** The balloon a cover is planned round is its host
  (`StandingFormation.Host`; `FormationPlanner.CoveredHost` says which slot the plan chose). The service lists
  the hosts in `ICoveredHosts.CoveredHosts`, each with its formation's id and the world centre of its slot.
  Covered means enclosed: the members stand in the slots right beside the host and it stays between them (the
  owner's ask, 2026-11-19; before it, a host floated up out of an open cover on the next balance and the cover
  stood round nothing). So for as long as a balloon is a host the service holds it in its slot
  (`IWriteableCoverHost.SetHeldByCover`, on `BalloonModelBase`, so a plain balloon carrying an item and every
  reward balloon has it), and a held balloon is anchored exactly as a member is (see "Anchoring"). It is held
  from the plan, before the first member has set off, and while the cover holds that shape, lost members or
  not. A cover never plans round a balloon another cover holds, so one cover at most holds a balloon.
- **When a host is let go.** On the board's reshape (before its next shape is planned, so a line may
  trade the balloon out, and a cover planned again round it holds it again at once), when the cover is let go,
  when formations are switched off, and on a run reset. A host that outlives its cover is free again at that
  moment. A formation's host is written in two places only (`HoldHost`, `LetHostGo`), and each rebuilds
  `CoveredHosts`, so the list never names a balloon no cover holds, whatever the caller does next (when
  a reshape finds no template, each cover holds its balloon again). Nothing that balances the board moves a held host, and the service's own moves ask the same
  question (`SnakeWalk.CanPassThrough`): a snake turns aside from it, a closing gap goes
  round it, and no formation plans over its slot. What still takes one off its slot does so on purpose: a pop
  (the shot, an item, a nuke's blast, which spares only reward balloons), the level's ascent, and the
  clearing of a run. The service checks on every change of the grid, its own moves included, and lets a host
  that is no longer on its slot go, so none stays held; the cover then stands round nothing until it changes.
  Nothing takes a balloon off the grid without such a change: `SlotGrid.Place` and `SlotGrid.Remove` are the
  only writers of its slots and both publish `OnChanged`, and the cheats and the staging tool go through them.
  A balloon that later lands on the empty slot is not the host.
- **What a held host changes on the board.** One more slot stays fixed while a cover stands, for new lines to
  route round. A host is always a row above its cover's two lower members (the planner refuses a cover whose
  lower slots fall in `BottomClearance`), so it blocks no column from below that they did not block already,
  but a line's shove can no longer pass sideways through its slot. A covered gift cannot drift
  into reach, or out of it. A nuke is anchored under a cover whether it is armed or not.
- **A cover's slots take the balloons' places.** A balloon is no shield, since a shot pops it, so a
  neighbour holding one trades it out to a slot a member left, as for every shape.

## Anchoring

A member in formation reports `IBalanceAnchor.IsAnchored` (from `Slots/Actor`), and so does the balloon a
cover holds (`BalloonModelBase.IsAnchored`: held by a cover, or the model's own reason, which is a formation
for an unbreakable or a tough and an armed fuse for the nuke). Everything that moves balloons leaves an
anchored actor in its slot:
- the balance race (`BalancePlanner`) and `BalloonBalancer.HasPossibleMove`,
- `PressurePropagation`, where an anchored actor blocks the shove the way a static actor does,
- the shot solver. `ShotBoardGather` copies the flag into `BalanceProfile.Anchored`, and
  `ShotSimDynamicActor` reports it, so the solver's predicted pulses leave anchored balloons in place too.

## Look

`Balloon/Type/UnbreakableFormationLook` shows an unbreakable red only while it is on its way to a slot: rising
from the spawner, or gliding into a formation. Standing, and stepping or turning with its formation
(`IFormationMember.Walking`), it is blue, and so is the light it casts as it moves. The core glow, the inner rim and the exhaust trail all change, and a `GlitterSwirl`
halo fades in behind the sphere. The halo doesn't sway or spin with its balloon: the service gives every
member its formation's heading (`IFormationMember.FormationHeading`, a world direction), and the look turns
the halo so its swirl drifts that way. A line heads along its slots, an item cover heads up at the
item, and a ring's members, and a spinner's outer members, head along their arcs round the centre, the way it is turning, so the swirls drift round it. A spinner's middle member keeps its own heading. The unbreakable's periodic burst is tagged blue too, so its specks
match. All the blue comes from the palette's `UnbreakableFormation` entry. See `Balloon/Type/README.md`.

Under the members, on the ground, a blue ring of light circles each one, and neighbouring rings join into
one outline the way metaballs do. A tube has an outline for each of its two walls, and in a tunnel made of
several tubes each wall is still one outline from end to end, round every bend. A member standing in its formation, or stepping or turning with it, has its
whole ring, whatever the formation and however few or far its fellows: the last one left of a wide spinner
glows like any other. While a member is still gliding in, its ring lights as it draws close to a fellow member: none
while the nearest is past `FadeDistance` (2.2 world units), full at `FullDistance` (0.8, about one slot
apart). So members gliding in to form a line brighten and merge as they arrive, and a snake's rings flow
along with it as it walks. Unlike the blue lights, the ring counts a member from the moment it is assigned,
gliding in or not, since the drawing together is what it shows. The toughs never glow.

A ring never just vanishes. Once its member is disconnected, for whatever reason (it leaves its formation, it pops, or the board is cleared at a level's end or a run reset), the ring dissolves over `DissolveSeconds` (0.6). It keeps the brightness it
had, its line erodes along a world-space noise with a brighter edge where it eats, and it draws back into
its member, so a merge with its neighbours eases off rather than snapping apart. A ring whose balloon has
gone dissolves where the balloon was last. Joining works the same way in reverse: when a member is taken
into a formation, its ring dissolves in over the same time at its full brightness, its line
filling in along the noise as it grows out of the member and eases into the merge. A member that reconnects
mid-dissolve comes back from where it had got to.

`Balloon/View/FormationGlowView` draws it: one quad (`BalloonParty/Sprite/FormationGlow` shader) fitted
each frame round the glowing members, so the shader only runs where the light can be, and hidden while no
member glows. Each `UnbreakableFormationLook` registers in `FormationGlowSources` from its bind to its
despawn, each spawn its own entry, so a pooled look spawning again never takes over its old ring.
`FormationGlowField` keeps the rings from frame to frame: which are connected, how brightly they glow and
how far each has dissolved (at most 24 drawn, the shader's array), and which formation and which outline each
belongs to (`IFormationMember.FormationId` and `OutlineId`, which `UnbreakableFormationService` gives every
member of a formation and which a ring keeps after its member has left or popped). The two are the same but in
a tube, where `TubeWalls` gives each wall an outline of its own and runs it on through the tubes joined to it.
The shader sums a smooth falloff round the members
of one outline at a time and draws the ring where that sum crosses the
level a lone member's would at `RingRadius`, at a constant width, with a faint fill inside. The field
writes an outline's rings next to each other, which is how the shader knows where one outline's sum ends
and the next begins; where two outlines' light overlaps, the brighter shows. A dissolving
ring adds less to that sum as it goes, down to only the threshold, which is what draws it back into its
member, and the noise eats its light as far as the dissolving rings' share of the sum. The light is
additive and HDR (`HdrBoost`, 2.5 over the palette blue), so it blooms. It sorts under the balloons
(`Balloons` -2), built on the `Effects` layer: the main camera draws it in play and the launch screen's mask takes `Effects` too (for the specks), but no ring glows there: the quad's renderer is on only while a ring glows. While a ball flies, its lens (`Display/README.md`, `EffectsMapCompositor`) bends and fades the rings around it, and the rings are laid over the board with the other effects instead of under the balloons; they sort back under them when the map is released. The renderer is watched by `LayerPresence`, since it is not pooled.
The GI capture (`SceneCapture`) draws it too, so the rings are in the colour the GI smear
bounces and their light spreads over the ground beside them. The shader writes colour only, so a ring
adds no coverage to the capture and casts no shadow. The capture is 8 bits, so the ring's HDR blue clamps
there toward cyan. Rings join only with the rings of their own outline: two formations standing side by
side keep an outline each, crossing where they overlap, so each reads as the unit it moves as (the owner's
ask, 2026-11-19; before it, every ring in reach joined and a stack of formations read as one wall). The tubes
of a joined tunnel are a formation each, but a wall of it reads as one unit (the owner's ask, 2026-12-25), so
its rings share an outline across them; the two walls never join, not even while a spinning tube turns. A
member gliding in is likewise lit by its nearest fellow of its own formation. The
settings are `IFormationGlowSettings`, `BalloonsConfiguration`'s "Formation Glow".

The balloon an item cover stands round gets a ring of that formation too, so the outline closes over it
(the owner's ask, 2026-11-19). A ring's centre balloon gets none: the middle is left unlit (the owner's ask,
2026-11-21), so a ring of unbreakables shows only its members' rings, which join round the open centre. The members' rings alone do not reach the middle: the covered balloon showed
as a hole in a full cover and as a notch in an open one. `Balloon/View/FormationGlowHosts` reads
`ICoveredHosts.CoveredHosts` each frame and keeps one ring source in `FormationGlowSources` for each host,
at the centre of its slot and with its formation's id. The covered balloon's own view knows nothing of it.
To the field it is one more ring of that formation: it lights as the members draw close, dissolves in as
theirs do, and counts toward the 24 the shader draws. The host is listed, and held in its slot, from the plan,
with every member still on its way; its ring follows the nearest member, so it comes in as they arrive and
stays for as long as the cover stands. When the service lets the host go, its source is taken
out and the ring dissolves where it was, as a popped member's does; the members' rings stay if the cover
still stands. The field knows a ring by its source, so a host keeps the same source for as long as the same
formation covers it; the same balloon under another formation gets a new one. A frame with the covers
standing as they did changes nothing and allocates nothing.

Past the shader's 24 rings the field leaves out the rings that lit last, and a host's ring lights after its
members' (they are listed first), so a host's would be the first of its cover to go, which puts the notch
back. This is left as it is: the board does not get there. The board holds the last template's total at
most, 8 in the starter catalog, in at most two covers (three members at least each): 10 rings, and a few more for the 0.6 s a popped member's ring takes to dissolve. Reaching
24 would take, say, 21 unbreakables in formation and three hosts. If the caps are ever raised that far, give
the hosts' rings precedence in `FormationGlowField.Write`.

The rings also cast a local light on what stands round them, in the formation blue, through the
scene-light field (`LightField`): the bounce above only reaches the ground,
and this one lights the balloons' sides. A light per ring would use up the field's 32 lights on one
long formation, so `FormationGlowBeams` puts the rings of one formation that join into one outline (centres
closer than `FormationGlowField.JoinDistance`, about 1.1) in one group, chains included, so two formations
light apart, as their outlines stay apart. Each group casts one capsule light between its two members furthest
apart: exact for a line or a diagonal, close for a ring round an item or a bent snake. At most 8 groups
cast one. A tunnel's tubes light apart too, though their walls share outlines: each straight run casts its own
capsule, so the light follows the bend. A covered balloon's ring is in its cover's group: it stands in the middle, so the capsule's ends
are still two members, and a cover down to two members either side of it stays one group through it. The light's strength is `LightIntensity` (0.6) times the group's average of brightness times
presence, so it rises as members draw close and falls away with a dissolving ring. It reaches
`LightRadius` (1.43) from that line and falls off by `LightFalloffPower` (2). A light is registered only
while its group glows, and a formation standing still changes none of its values, so the field does not
re-render for it. The unbreakables themselves are not lit by it: `UnbreakableMat`'s `Exclude Light Palettes`
mask names both `Unbreakable` (the red light a member casts as it moves) and `UnbreakableFormation`, so a
member keeps its chrome under its formation's blue.

## Templates

A **template** (`Configuration/Balloons/FormationTemplate`) is a set of formations that stand together, each a
`FormationPart`: a shape and its length (a tube's length is each line's, so it takes twice that many), and for
a hinge its swing, and for a slider its height, its travel (`Swing`) and whether it slides along a diagonal. It says
where it may stand (`FormationScenarios`: sky, meadow, water), from and to which level, and its weight. The
catalog is the list in the formation settings, `BalloonsConfiguration.asset`'s `Templates`
(@ref plan_formation_catalog).

`TemplateSelector.TryPick` keeps the templates whose rules hold (for the level's scheduled scenario, not its
backdrop) and whose total is the board's count of unbreakables or more, but by no more than the query's
`MaxCalls`, so none is ever left out. It draws among them by weight, pulled toward growth (below), and tries
each drawn template on the board: its parts in the order listed, each by `FormationPlanner.TryPlanPart` on the slots the parts
before it left, and it fits only when every part finds a spot and every unbreakable a slot. A ring, a spinner, a spinning cross, a spinning tube, a propeller, a boomerang, a
hinge or a slider keeps clear every slot it sweeps as it moves, so two never move into each other; a cover keeps its host, so no
other part takes it or stands round it; a tube needs its middle line open, clear of every other part; a part
marked `Joined` is a tube whose middle line runs on from the middle of the tube listed just before it, the two
making one longer tube. Every join is a 60° bend (a level tube into a slanted one, or one slant into the other:
chevrons and S-bends), taking two more members to close the gap its lines leave at the outer corner; one that
would run straight on is refused, since a straight run is one longer tube. A drawn template that doesn't fit is set aside and
another drawn, which gives the same odds as picking among those that fit. The one standing is left out unless
nothing else fits. Parts are planned with the caller's spot picks, or the cheapest spots when those leave a
later part no room. Each part's plan lists its slots in laid-out order, its unbreakables' slots, and the slots
left for unbreakables to be called.

A template's total is what the board holds after a reshape, so the unbreakables climb on their own: the next
reshape picks from that total up, until the player cuts them down. Only the catalog says how many unbreakables
stand; the level generator deals none. Before the catalog's first level no template matches, so none stands.
Every template is dealt from level 5, the first with unbreakables, so how big the board grows is the climb's
doing alone. The catalog's templates hold 2 to 14 unbreakables. On the water none holds fewer than 5, so a water
level opens on a formation worth seeing; the smaller ones stand only in the sky.

**The pull toward growth.** `TemplateApplier` counts the reshapes in a row that left the board no bigger: one
that took a template of the board's count, or found none that fits. Only a reshape that could have grown the
board counts: one that may call unbreakables (not on an extra-colour level) with some on the board. A reshape
whose template asks for more than the board holds, and a run reset, set the count back to zero; it carries
across levels. The selector weighs each template by its own weight
times (1 + `GrowthBias` × that count × the unbreakables it would add), so the longer the board stays at its
size, the likelier the next reshape grows it, and by more. With `GrowthBias` at 0.25, after two reshapes without
growth a template that adds six is four times as likely as one of the board's count.

**The pull of the level's completion.** The further the player is through the level (`LevelCompletion`, 0 to 1),
the more the selector favours the templates that add unbreakables. It adds to the pull above: a template weighs
its own weight times (1 + (`GrowthBias` × reshapes without growth + `CompletionBias` × completion) × the
unbreakables it would add). With `CompletionBias` at 1 and no other pull, a template that adds six is four times
as likely as one of the board's count halfway through a level, and seven times at its end. A new level starts
with none of it.

**A formation that moves on every level.** A template moves (`FormationTemplate.Moves`) when one of its parts
walks, turns or slides: a snake, a ring, a spinner, a hinge, a spinning cross, a spinning tube, a propeller, a boomerang
or a slider. Until a reshape on the level has picked
one, `TemplateApplier` says so in the query, and the selector weighs each that moves (1 + `MovingPity` ×
completion) times more. From `MovingGuaranteedFrom` of the level (0.8) it draws only those that move, and the rest
only when none of them fits the board. The applier remembers the level a moving template was last picked on; a
new level, and a run reset, start over. The meadow's templates are all snakes, so there it changes nothing.

## Settings

The settings are `IUnbreakableFormationSettings`, nested in `BalloonsConfiguration` under
"Unbreakable Formations":
- `Enabled` (all formations, tough snakes too)
- `ToughSnakes` (on: the toughs walk as one snake. `ToughSnakeMinMembers` (2) toughs on the board start it, it steps
  every `ToughSnakeStepSeconds`, and it keeps out of the bottom `HorizontalBottomClearance` rows)
- `Templates`: the catalog (see "Templates" above), with `GrowthBias` (0.25), `CompletionBias` (1),
  `MovingPity` (2) and `MovingGuaranteedFrom` (0.8) for how a reshape draws from it
- the clock: `BeatSeconds` (1.7: seconds of play between beats), `BeatsPerCycle` (2, so a cycle is 3.4 s),
  `ReshapeEveryCycles` (6: cycles between the board's reshapes, 20.4 s) and `SnakeStepsPerBeat` (2: an
  unbreakable snake steps on the beat and the off-beat, every 0.85 s)
- `BottomClearance` (2) and `HorizontalBottomClearance` (4, for rows)
- `ToughSnakeStepSeconds` (1.5: seconds of play between the tough snake's steps, its own clock apart from the beat)
- `ToughSnakeRow` (1: the row the tough snake climbs to and slides along, counted from the top)
- `SpotChoices` (3)
- `GiftCoverPreference` (2: slots of travel, for each member, that a cover's spot round a gift balloon counts
  as cheaper than one round an item carrier; 0 for no preference)
- `TurnReverseEveryCycles` (0: cycles between the beats on which every ring and every spinner turns the other way,
  all together; 0 never turns back by itself, so each turns one way until the board's reshape)
- `GrowthBias` (0.25: how much each reshape that leaves the board no bigger favours the templates that grow it,
  for each unbreakable they add; 0 for no pull. See "Templates" above)
- `CompletionBias` (1: how much the level's completion favours the templates that grow the board, for each
  unbreakable they add; 0 for no pull. See "Templates" above)

Each template carries its own weight and says how many snakes and unbreakables stand; the settings above hold only
the clock, the clearances and the planner's own limits.

The design is in `Plans/PLAN-FormationCatalog.md` (@ref plan_formation_catalog) and, for the shapes and their
rules, `Plans/PLAN-UnbreakableFormations.md`.
