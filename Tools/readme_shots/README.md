# README shots

Retakes the pictures on the front page (`README.md`): each scenario and the bonus level in play, at morning
and at night; each item at the moment its effect is fullest; and each gift balloon at night, as a looping GIF.
It films the front page's video too (`video.mp4`): a reel of highlights cut from the bot's play, with the
game's sound.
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

`--film` films a reel of highlights cut from the bot's own play. The bot plays a run from the first level on
a fixed seed, with the dice and the day running as in any run, through whatever maps and formations the run
deals. A lost run is restarted from the first level on the next seed. The reel wants one clip of each of
these (the driver's `Wanted`), and the run's best-scoring shot:

| Highlight | What shows it |
|---|---|
| `chain` | A ball that earns the lance off the meadow's mushrooms |
| `bomb`, `laser`, `lightning`, `paint`, `shield`, `snipe` | A popped balloon carrying that item; a shield's or a snipe's clip goes on to the armed ball's shot |
| `heart`, `golden`, `disco` | That gift popped |
| `nuke` | A nuke lit and its blast |
| `bubbles` | A ripe bubble cluster burst whole |
| `score` | The shot that scores the most of the run's, past its first 15 |

Where the board has something the reel still lacks (a gift, a balloon with an item, the mushrooms, a ripe
cluster), the bot goes for it if some angle gets it (`SceneStage.BestShot`, `SceneStage.Chain`), as a player
would; otherwise it takes its best shot. Before each shot the solver foresees what it sets off
(`SceneStage.Foresee`). A shot that would show something the reel lacks, or score more than any shot before
it, is filmed: the aim line held for 0.6 s, the shot, and the board until the last ball has landed and it has
settled for 1.2 s. A nuke lit by any shot, filmed or not, is filmed on through its count to its blast. What
the clip really showed is read from the game's own messages (a pop, a lance, a ripe burst, a blast), and a clip
that showed nothing the reel lacked is thrown away; a later best score takes that place over. Every frame lasts
a physics step (50 a second), so the clips play at the game's own pace. The bot stops once the reel has all
it wants, or after 110 minutes with what it has. The clips follow one another in the order they were played,
with plain cuts; `moments.txt` lists what each shows, its length, and where in the play it came from (level,
run, shot and the time of day), and what the reel still lacks, if anything. `--only NAMES` (a comma list)
hunts just those highlights.

The sound is the game's own mix, taken frame by frame with Unity's `AudioRenderer` rather than played, so it
keeps time with the pictures however long each takes to write; the speakers are silent while a clip is
filmed. The Game view's Mute Audio would silence the taken mix too, so it is off while a clip is filmed and
set back after. `capture.py` encodes the frames and the sound into `video.mp4` at the repository's root with `ffmpeg`
(H.264 at 720 pixels wide, AAC). The frames stay in `Logs/readme_film/` until the next film, about 3 MB each; a clip being judged is in a
`clip_*` folder there.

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
