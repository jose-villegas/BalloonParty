# README shots

Retakes the pictures on the front page (`README.md`): each scenario and the bonus level in play, at morning
and at night; each item at the moment its effect is fullest; and each gift balloon at night, as a looping GIF.
It films the front page's video too (`video.mp4`): a reel of combination shots, with the game's sound.
Every picture is a file of its own with no label in it: the README lays them out in Markdown tables, so each
opens at its full size. Nothing is chosen by hand on a run; the script plays the same steps every time, so
after a visual change you rerun it and commit the new pictures.

```bash
python3 Tools/readme_shots/capture.py            # capture, then compose into Docs/readme/
python3 Tools/readme_shots/capture.py --compose  # compose the last capture again, no Editor needed
python3 Tools/readme_shots/capture.py --compose --raw DIR  # the same, from raw shots in another folder
python3 Tools/readme_shots/capture.py --burst    # each item at a run of moments, to retune its timing
python3 Tools/readme_shots/capture.py --film     # film the video, then encode it into video.mp4
python3 Tools/readme_shots/capture.py --film --encode  # encode the last film again, no Editor needed
```

The Unity Editor must be open on the main checkout (it only sees committed, merged code), on the Launcher
scene and out of Play mode. The script enters Play mode itself, waits for the driver to finish, and leaves
Play mode. A capture takes about seven minutes. It needs the Unity CLI (`com.unity.pipeline`) and Pillow, and
the film needs `ffmpeg`.

| Part | Does |
|---|---|
| `Assets/Source/Editor/ReadmeShotCapture.cs` | The driver, run in Play mode. Taps Play on the launch screen and stops the clock, then takes the items, films the gifts and plays the scenarios (below). Holds time through `ITimeScaleClaims` (`TimeScaleSource.Capture`). Writes `moments.txt`, then `done.txt` with `ok` or the error |
| `capture.py` | Starts the driver through the CLI, waits on `done.txt` with a deadline, prints the moments the stills were taken at, and composes the pictures; with `--film`, starts the film instead and encodes it |

What the driver takes:

| Pictures | How |
|---|---|
| Items | For each item it restarts at level 3 (a mixed board) with the level locked, pops a balloon carrying the item in the middle of the board (Shield and Snipe arm the ball, which is then fired), and holds the world still to take the shot at the item's moment |
| Gift balloons | For each gift it restarts at level 2, swaps the middle balloon for the gift (`SceneStage.Place`) and films it at night, when its rays and its own light show best: 48 squares cut out round it from a camera render (`SceneStage.Capture`, so with no HUD), one every 0.06 s of game time |
| Scenarios | See Glory shots |

## Glory shots

A scenario's still is taken from play, not from a board that has just been dealt. For each of sky, meadow,
water and the bonus level's page, the driver jumps to the first level of a fixed run (`PlaySeed`) with that
backdrop, unlocks the level so the score counts and the bars fill, and lets a bot play it for up to 30 seconds
of game time: the solver's best shot whenever the cannon is ready, no sooner than 0.4 s after the last.

While it plays the driver watches how much is going on: a moment's *glory* is the balloons that left the
board in the last 0.4 s plus the balls in flight. Each time a moment beats every one before it (and reaches
`MinGlory`), the driver waits a quarter of a second for the burst's shapes and smoke to fill out, holds the
world, takes it at morning and at night over the level's last still, and plays on. The still left at the end
is the level's best moment. A burst that leaves fewer than `MinOnBoard` balloons (a nuke's blast nearly done)
is passed over, since a still wants a board in it, and so is anything in the first three seconds, while the
level is still being dealt. The play ends early if the level is completed or the run
is lost; a level with no burst big enough gets the board as the bot leaves it.

Every frame of the play lasts one physics step whatever the real frame took (`Time.captureDeltaTime`), so
the game runs at its own pace while a still is written. The run's seed is fixed, so every retake plays the
same levels, but the play is not the same game twice: with the seed, the step and the bot's timing all
fixed, two runs still came out different (measured 2026-11-20), so each retake picks its own moments.

## The film

`--film` films a reel of about 25 seconds, listed in the driver's `Highlights` table. The first four shots
show Meadow, Water, Sky and the bonus level in turn. The reel opens on the frame
page's shot (`Tools/frame/glory.json`, see `Tools/frame/README.md`): the meadow at dusk on level 4, its board as
the setup writes it, built as `frame_doc.py` builds it, and the lance it fires through the silver greens into the
nuke. As on the frame page, no balloons come on their own (`CheatState.EmptyBoard`), so the board is the
setup's. Its clip has no lead-in shot and no aim line: it starts as the ball leaves, fired at once at the angle
solved on the board as built, as `frame_doc.py` fires it (held for an aim line, the board would float on and the
shot solved again would part from the page's). Then come
combinations: shots that set off several things at once, or arm the ball for the next shot, aimed for the most
they can score.

| Combination | Map | Time | Also on the board |
|---|---|---|---|
| The frame page's lance into the nuke; on to its blast | Meadow | Dusk | The setup's board |
| A ball let into one of two turning rings of unbreakables, ricocheting round inside it ten times and more | Water | Dawn | The rings |
| A bomb whose blast sets off a laser | Sky | Dawn | The level's tied toughs |
| Lightning and paint in one shot | Bonus level | Day | |
| The Sharpshooter's lance along a spinner of five unbreakables, the whole line in one pass | Sky | Dusk | The spinner |
| The Sharpshooter's lance through a disco ball on a full board, its shields carrying it on through the board the ball turned rainbow | Bonus level | Night | |
| A ball through a field of bubble clusters round two spinners, bursting the ripe ones one into the next while ripe ones at its edge foam, soaping the balloons beside them | Water | Day | Two spinners of three |
| The mushrooms' lance through a golden balloon, whose free card is Lucky Find | Meadow | Noon | |
| The Sharpshooter's lance through the unbreakables round a bomb | Water | Night | Unbreakables covering the bomb |

For each combination the driver deals a board on a fixed seed with the clock held at its time of day, lets the bot
take two of its own best shots on it, so the board is one in play (some of it cleared, the score running),
then dresses it: the item a cover formation is to gather round first, on the plain balloon nearest the middle,
then the formation's unbreakables (the templates the board may take pinned to that shape through
`CheatState.FormationShapes`, and taken up on the next cycle and kept there, `CheatState.KeepFormations`: the
unbreakables put down take up a template on the next cycle rather than waiting for a reshape, none is called, and
no reshape moves the formations while none is free; a deal whose cover goes round
something else is dealt again), then the gifts and the items on the plain balloons round the one nearest the
middle. The bubbles clip's board is dressed on its own: filled with plain balloons, lines held back so the full
board doesn't spill, two spinners of three put down apart from each other, each on a diagonal, and every slot
within two of a spinner's middle a bubble cluster one bubble short of full. One cluster at each field's edge is
filled to ripen early, timed so its fuse runs out just after the shot and it foams, coating the plain balloons
beside it in soap; 2.5 s before the shot, every other cluster in the fields ripens but those beside a foaming one,
side by side, so they have swollen and taken on their warning colour when the ball reaches them and the burst of
one sets off the next through the field. For every combination it asks
the solver for the angle whose flight sets off the whole combination and scores the most
(`SceneStage.BestCombo`, which sweeps every aim angle through the shot solver; `SceneStage.Foresee` names what
one angle sets off).

A combination's clip is its one shot, uncut: it starts on the loaded ball, holds the combination's aim line for
0.4 s, aims again for the board as it has moved since, fires, and stays on the flight until the game has set off
what the shot was aimed for and 0.6 s more, then ends. A nuke's clip runs on through its fuse and its blast, uncut: the nuke the
shot lights counts one second after its heart rather than the game's three (`CheatState.NukeFuseSeconds`). The spinner's, the disco's and the closing clip's lances
are the Sharpshooter card's, granted off camera to the ball loaded after a lead-in shot, the best one that leaves
the combination standing (`ISnipeGuarantee`, as the card's own gifts give it). The disco's board is
dressed after its lead-in shot has landed, as that shot would clear much of it, and built again: every slot from
the top down to the lowest a formation may stand in gets a plain balloon with no item, whatever stood there,
simple, silver and gold in turn (one point, three and seven), so the wave has all of it to paint and two in three
of its balloons score more than one; the rows below it are cleared. A disco ball dealt on the board is popped by that fill, and its wave would
paint the new board rainbow, so the wave plays out off camera, the board is filled again and the rainbow lines it
owed are forgotten; a board dealt with a nuke is turned down. The disco ball goes in its lowest row nearest the middle, above the cannon,
and the lance is fired straight at it from the cannon, so it pierces it first and plows on up the board; it is
given six shields on top of its own, so it bounces off the ceiling and the floor on through the rainbow balloons
at the streak it climbed on the way in (a shot's own paint scores at its streak without climbing it,
`ShotPaintLedger`). From its shot on a line comes in every half second, with no breather after the clear
(`CheatState.SpawnLineSeconds`), so the board fills again behind the lance. The clip is cut three seconds from
its aim line, once the lance has broken the ball and bounced off it, whatever still flies.
The unbreakables already on the board go off it first (a new deal leaves the last one's line standing), then the
spinner's five unbreakables are put down (in place of any balloon that carries no item, is no reward and a pop takes away)
on a diagonal through a slot a spinner can turn round, the one
whose line, carried on, passes nearest the cannon, straight or off the side walls (up to two bounces, each wall
taken as a mirror), so a lance fired along it takes the whole line in one pass;
the spinner forms where they stand (on the cheapest of its spots, `CheatState.CheapestFormationSpot`, not one of
the few cheapest at random), and in the round it turns through the toughs give way to plain balloons and
the clouds are taken away (a spinner can't turn into either). So do the toughs level with that round or above it,
and of those below it only the two lowest stay, since the toughs walk as a snake and one that walks into the
round bars its turns. The clip starts a fifth of a second before the
beat whose turn brings it onto that line (on the board's own beat, each turn planned as the game plans it, a barred
turn going back the other way; when the plan misses, as it lands there), the aim line already along the line, and
the lance is fired as the turning members come within 0.3 of a slot of their slots, so it reaches them as they
land. It is kept
when all five shatter (`unbreakables5`, named as the solver names how many unbreakables a flight shatters). The
rings are put down whole, as the spinner is, and form where they stand and stay there, still turning: two of five unbreakables round one slot
each, leaving one way in, as low on the board as they go, one on each side and five slots apart, so a ball can't
ricochet from one to the other within a ring's width and together they close no wall (the formation won't stand
one that does). Unbreakables that come in with new lines are taken off while the rings form and before each shot,
so none walks up beside a ring to form one of its own. The lower ring's opening faces the cannon's side and the
upper one's the other way. The shot
ricochets inside one ring ten times at least, with no wall between (`ricochets10`, named as the solver names its
longest such run, which the game counts in `DeflectChainMessage`; inside one ring means the run's contacts all lie
within two slots of each other; the game's run is checked by the balloons it bounced off, which must all lie within
2.75 slots, corner to corner, of each other, as one ring's do). A ricochet off a round balloon multiplies any
difference in the ball's path many times over, so the game's ball parts from the solver's after a few of them: of
the angles the solver sees ricochet ten times, the shot is the one whose neighbours, three sweep angles to each side,
ricochet the most on average, which sends the ball deepest into the ring whatever it does after (`SceneStage.
BestRicochets`), and a shot that still falls short is dropped and fired again after a later turn, up to eight times.
The rings turn on every beat and only an opening that faces the cannon lets the ball in, while the solver's picture
of them holds still, so each shot is solved a fifth of a beat after a turn, once the turn has landed (a run may go
on past the next turn: the solver's has parted from the game's by then anyway); while no angle makes ten, the next
turn is tried, for up to six. The ring's clip is cut two and a half seconds from its aim line, once the ball has
ricocheted round the ring, whatever still flies. Every other shot's angle
must have its neighbours set off the same too. The golden balloon's free card is Lucky Find
(`CheatState.FreeCard`), more items on the board. The solver can't be asked to lead the mushrooms' lance to a
slot, so that golden balloon goes in the first of the places round the middle where, with it swapped into the
solver's picture of the board, an angle sends the lance through it (`SceneStage.GoldenSpot`). Only that clip pops a golden balloon: every other shot is aimed to spare one, so no
other clip shows a free card's reveal. The golden's and the closing clip play out:
they stay on until the ball has landed (at most 1.5 s). A card won on the way is revealed over the board
(`ICardReveals`, on `UnscaledClock`, so at its pace though the film is made slower than real time): its balloon
pops and the clip ends once the card's ribbons have burst out into place. Without one a clip stays on at least
1.2 s, so the bomb's blast is seen through.
Level-ups are held from the board's dressing on (`CheatState.HoldLevelUp`; the score and bars still count, every
point past a full bar too, so a shot that fills the bars shows all it scores) so a shot that wins the level doesn't
hand the screen to the level-up. Every frame from the board's deal on
lasts a physics step (50 a second), so
the video plays at the game's own pace. What the shot set off is read from the game's own messages (a pop, a lance, a ripe burst, a
blast); the real board keeps moving while the solver's picture of it doesn't, so a combination can fail, and
one that does is thrown away and the board dealt again on the next seed, up to eight times. The clips follow
one another with plain cuts; `moments.txt` lists each one's length and the deal it came from, and why each
failed deal failed. `--only NAMES` (a comma list) films just those.

The sound is the game's own mix, taken frame by frame with Unity's `AudioRenderer` rather than played, so it
keeps time with the pictures however long each takes to write; the speakers are silent while a clip is
filmed. The Game view's Mute Audio would silence the taken mix too, so it is off while a clip is filmed and
set back after. `capture.py` encodes the frames and the sound into `video.mp4` at the repository's root with `ffmpeg`
(H.264 at 720 pixels wide, AAC), no longer than 33 seconds (`FILM_LONGEST`): a take that runs over ends on the
last whole clip that fits, read from the frames each clip lists in `moments.txt`, and the clips after it are left
out. The frames stay in `Logs/readme_film/` until the next film, about 3 MB each.

## Output

| Where | What |
|---|---|
| `Logs/readme_shots/` (git-ignored) | The raw shots: `scene_<sky\|meadow\|water\|bonus>_<morning\|night>.png` and `item_<name>.png` (`item_<name>_<seconds>.png` with `--burst`) at the Game view's size, `gift_<golden\|heart\|disco\|nuke>_night_<NN>.png`, and `moments.txt`: each still taken, with its glory and when in the level |
| `Docs/readme/scene_<scenario>_<morning\|night>.jpg` | A scenario's still at the Game view's size |
| `Docs/readme/item_<name>.jpg` | An item's still at the Game view's size |
| `Logs/readme_film/` (git-ignored) | The film's frames, `film_NNNNN.png`, its sound as raw 32-bit floats (`sound.f32`, with the rate and the channels in `sound.txt`), and `moments.txt`: each clip's length, map, time of day and deal |
| `video.mp4` | The film, 720 pixels wide |
| `Docs/readme/gift_<name>.gif` | A gift balloon, 280 pixels square, 2.4 s on a loop: the film's last pictures melt into its first, so the loop has no jump. One palette for its frames and no dithering, which keeps each near 1.4 MB |

To retune an item, run `--burst`, look at its shots in `Logs/readme_shots/`, and set its moment in the
driver's `Items` table. The other numbers (how long the bot plays, what counts as glory, how long the light
takes to change, the gift film's length) are constants at the top of the driver; the GIFs' size and
frame time are at the top of `capture.py`.
