# Audio / SFX

Gives gameplay a voice: every time something happens on screen — a balloon pops, a shot
fires, a shield breaks, you level up or lose — this system decides what sound to play and
plays it. It is a pure **listener**: it never triggers gameplay, only reacts to it. Native
Unity audio only (`AudioSource` + `AudioMixer`), no middleware.

## Folder structure

| File | What it owns |
|---|---|
| `GameSoundId` | Enum — the semantic identity of a sound moment (`BalloonPop`, `LevelUp`, …), decoupled from any message type. Append-only: entries are indexed by ordinal into the sound bank |
| `SoundHandle` | Readonly struct returned by `Play()` for loops — the only way to `Stop()` a specific playing voice. See *The `SoundHandle` generation guard* below |
| `ISoundPlayer` / `SfxService` | The orchestrator (Controller); the registered `ISoundPlayer` is `Haptics/HapticSoundPlayer`, which vibrates for the cues that have a pulse and hands every call on to `SfxService`. `Play(id, position)` resolves the id to clips/tuning, throttles, caps voices, and plays; `Stop(handle)` ends a loop |
| `IMelodicContext` | Narrow interface `SfxService` also implements — `SetStreak(int)` feeds the current combo streak into the melodic pop system |
| `IAudioMixerRouter` / `AudioMixerRouter` | Seam between `SfxService` and the real `AudioMixer` — resolves a channel to an `AudioMixerGroup`, ducks a channel on pause, and lays a player volume on its group (`SetVolume`). `AudioMixerRouter` is the registered implementation; `NullAudioMixerRouter` survives only as a test double |
| `Configuration/AudioMixerSettings`, `IAudioMixerSettings` | The mixer's own config asset — `AudioMixer` reference, one `AudioMixerGroup` and one exposed volume-param name per `SfxChannel`, the duck volume in dB, and one exposed volume-param name per `AudioVolume` |
| `Configuration/AudioVolume` | Enum of the volumes the player sets: `Effects` (the `Gameplay`, `UI` and `Stinger` channels) and `Music`. Append-only: entries index the settings' arrays |
| `IAudioVolumes` / `AudioVolumes` | The player's volumes (Model), 0 (silent) to 1 (as mixed), one `ReactiveProperty` each. Read from the store once, full if never set; `Set` keeps a level to 0..1 and writes it to the store, `Save` flushes the store to the device. Registered in `AppLifetimeScope`, so the launch screen's settings menu and the game share them |
| `IAudioVolumeStore` / `PlayerPrefsAudioVolumeStore` | Where the volumes last between launches: one `PlayerPrefs` float per volume (`Volume.Effects`, `Volume.Music`) |
| `AudioVolumeController` | Lays each volume on the mixer (`IAudioMixerRouter.SetVolume`) from the first frame and on every change |
| `AudioChannelController` | Subscribes to `PausedMessage`/`ResumedMessage` (ducks the `Gameplay` channel) and `GameOverMessage` (stops all `Gameplay` voices) |
| `VoiceLimiter` | Per-id and global concurrent-voice accounting; steals the oldest same-id voice or the lowest-priority voice when a cap is hit |
| `SfxThrottleGate` | Wall-clock cooldown per id, plus burst coalescing (collapses a rapid-fire burst into a few voices instead of dozens) |
| `VariationPicker` | Picks a clip (no immediate repeat), then a pitch — plain random range, or one of the two melodic modes (see *Melodic pops*) |
| `VoicePlayback` / `PickContext` | Small readonly structs carrying a resolved play (clip/pitch/volume/pan) and the picker's inputs (streak, current semitone, burst index, pan) |
| `SoundIds` | One cached `Enum.GetValues(...).Length` — sizes every per-id array the helpers above key by `(int)GameSoundId` |
| `AudioPoolKeys` | The `PoolManager` key string for the voice pool |
| `SfxVoicePoolBootstrap` | `IStartable` — registers and pre-warms the `AudioSourceVoice` pool before any router can play a sound |
| `View/UiSfxEmitter` | **View** — a button's press sound, one on each button: plays its cue as the sibling `ScaleDownButton` (a `TapRelay`'s taps too), or else `Button`, is pressed. The launch and the game's scopes inject the ones their scenes hold, hidden menus' included; the menu builders add them (`UiTheme.PressSound`). The level-up popup has none: its dismissal plays the confirm |
| `View/AudioSourceVoice` | **View** — the only type that touches `AudioSource` directly. Wraps one `AudioSource`; pooled; schedules its own real-time return |
| `Routing/CombatSoundRouter` | Hits (the nuke's deflect, `BalloonDeflectNuke`, steps a semitone lower for each dent through the durability branch; its pop is `BalloonPopNuke`), shots, reload (on `ThrowerReadyMessage`), cruise loop (one handle per ball, stopped when that ball's cruise ends or the registry retires it), doomed warning, pierce, shield gained/lost. The ripe bubble cluster's cues are all the plain `BalloonPop`, pitched and scaled, with a melodic streak of 0 so none moves the ambient key: ripening an octave up and quiet (`BubbleRipenedMessage`), the hit on a ripe cluster a fifth up at half volume in place of its usual pop, as its view starts folding into one bubble; the player's burst a fourth down and loud when that bubble pops and the ripple goes out, `BurstSeconds` later, and foam an octave down and soft as the fuse runs out (both `RipeBubbleBurstMessage`), and a coat taken off a light pop a fourth up. A coat hit (`ActorHitMessageExtensions.TookCoat`: a damaging hit that passed through a coatable balloon) plays that instead of the resist any other pass-through or absorb plays. Each fast throb at the end of a fuse plays `DiscoWaveTick` (`RipeFuseBeatMessage`) |
| `Routing/ProgressionSoundRouter` | Streak, score chime (the level-complete pop is pitched by the latest ball's colour, via `IProjectileRegistry.ShotOrCurrent`), level-up (+ fill, dismiss), level transition, board clear, game-over |
| `Routing/ItemSoundRouter` | Per-item activation, overflow heart, the Sharpshooter sky light's gust when a ball loads piercing |
| `Routing/DangerSoundRouter` | Starts/stops the `DangerWarn` loop as `IDangerLevel` crosses `DangerLevelThreshold` |
| `Routing/WindSoundRouter` | Drives the `WindLoop` volume from the fastest cruising ball in flight (TotalCruiseTaps, read from `IProjectileRegistry`) via `SetVolumeFactor` |
| `Routing/MusicSoundRouter` | Navigation-driven music: plays `LaunchMusic` in the Launch state, stops it (fading) on the move to Game. In `Game`, crossfades a day/night gameplay-loop pair (the current time-of-day loop at full volume, the other ducked, swapping smoothly as `IsNight` flips); both loops duck while a shot is in flight — the window opens on `ProjectileFiredMessage`, not on `ProjectileLoadedMessage` — and pitch down together as danger level rises, toward a tritone at max danger |
| `Routing/ItemSightSoundRouter` | Plays `ItemSighted` as an ascending run whenever the settled chain of item-hosting balloons the aim's prediction line crosses changes — see *The item-sighted cue* below. Detection itself lives in `Item/ItemSightTracker`, not here |
| `Routing/NukeSoundRouter` | The nuke's fuse and wind: the armed alarm (`NukeArmed`, on `NukeArmedMessage`), a beep per count rising a step each (`NukeCountdownBeep`, on `NukeCountdownMessage`), the boom (`BalloonPopNuke`, on `NukeDetonatedMessage`) and the gust after the blast (`NukeBreatherWind`, on `NukeBreatherMessage`). The dents' clank is `CombatSoundRouter`'s |
| `Routing/MushroomSoundRouter` | The meadow's mushrooms (`Plans/PLAN-MeadowMushrooms.md`): the mushrooms' own bump on every bounce (`MushroomBouncedMessage`: `MushroomBounce`, at 0.6 of its volume, named in `BounceSound`), a whole tone higher with each wall of caps the chain counts, up to four steps, so a chain is heard climbing toward the lance; the Snipe's own cue (`ItemSnipe`) when a chain arms the ball (`MushroomLanceMessage`); and a stroke at each cap a lance cuts (`MushroomCutMessage` whose `Cause` is `Lance`: `Strikethrough`, the heart's strikethrough stroke, at 0.8 of its volume, named in `CutSound`; a lance cuts a handful of caps a flight, each once). **The bank is heard in the cut:** every cap a flight cuts banks it a lance charge, and the stroke climbs a whole tone with each cap the flight has cut (`MushroomCutMessage.Charges`, up to `MaxCutSteps`, 6, so a board's seven caps span an octave); the Snipe's cue (`BankSound`, `ItemSnipe`) rings once a flight, on its first charge, a whole tone above the pitch the arming plays it at, which is what a banked charge rang before the bank was first dropped. It is not played for every charge: a lance through a wall of three caps banks three within a few frames. **A cap a bomb or a nuke blew off (`Cause` `Blast`) plays nothing here:** it is heard in the blast, and a bomb that takes two caps would otherwise play two strokes on top of its bang. A sway (`MushroomSwayedMessage`) is silent too. The bump is the mushrooms' own clip, the owner's pick of five made for it (*A clip made here: the mushroom's bump*, below), with an entry of its own in the bank: that entry's limits are the bump's and nobody else's (four voices, the fifth ending the oldest bump; priority 120, a little under a deflect's 128), so the router keeps no voices of its own. The cut's stroke is still a stand-in. The pierce loop that follows an arming is `CombatSoundRouter`'s, off the ball's piercing state |
| `Routing/DiscoSoundRouter` | The disco ball's wave: a harp glissando climbing two octaves of the key over the wave's time (`DiscoWaveAdvancedMessage`), and a quiet tick for each balloon it paints, pitched by its distance from the pop (`DiscoWaveReachedMessage`). Both pass the degree as `melodicStreak` to a `ScaleWalkUp` entry, so every note is in the key; the tick's cooldown keeps a full board from stacking clips. The ball's own deflect and pop are `CombatSoundRouter`'s |
| `Configuration/GameSoundId`, `SfxChannel`, `SfxEntry`, `ISoundBankConfiguration`, `SoundBankConfiguration` | The data side — see *Configuration* below |

**Namespace:** `BalloonParty.Audio` (`.Routing`, `.View`, `.Configuration` for their folders).

## The pipeline

Nothing publishes a new message for audio. Every sound rides an event the game already
publishes for other reasons:

```
gameplay event (MessagePipe) → Router → ISoundPlayer.Play(id, position) → SfxService
    → throttle gate (cooldown/burst) → voice limiter (cap/priority) → variation picker
    → PoolManager.Get<AudioSourceVoice>() → voice.Play(clip, pitch, volume, pan)
```

A router (`CombatSoundRouter`, `ProgressionSoundRouter`, `ItemSoundRouter`) is a thin
translator: it subscribes to one or more existing `MessagePipe` messages and turns each into
a `(GameSoundId, Vector3? worldPosition)` call on `ISoundPlayer`. It never picks a clip,
computes a volume, or throttles anything — all of that is `SfxService`'s job. When a voice
finishes (or its throttle/cap check fails), `SfxService` returns it to the pool; nothing
downstream needs to know a sound was skipped.

**One exception:** `ItemSightSoundRouter` (below) has no message to translate — nothing
publishes "a balloon just entered the aim's line of sight" — so it polls instead of
subscribing. Every other router stays a pure message-to-`Play()` translator.

## The item-sighted cue

`ItemSightSoundRouter` plays `GameSoundId.ItemSighted` as an ascending run once the aim's
prediction line **settles** on a "chain" — every item-hosting balloon the trace currently
crosses, ordered first-to-last along it. Detection is not the router's job: `Item/ItemSightTracker`
(a separate service, not under `Audio/`) owns the per-frame grid walk and exposes the answer as
`ItemSightTracker.Sighted`, so anything else that wants "what's sighted right now" — today just
this router, potentially a future HUD or debug view — reads the one shared, already-walked
answer instead of re-deriving it. The router's own job is strictly what happens once that chain
holds: settle-gating, chain-replay-whole, staggering, and the pitch ramp.

**`ItemSightTracker` qualifies a host through `Item/ItemSightQuery`** — the same low-level
walk `ItemRangePreviewController.CollectSightedHosts` now shares (active collider, non-zero
contact radius, crossed by the trace polyline), extracted specifically so the two couldn't keep
independently re-deriving that test and drifting apart. `ItemSightTracker` orders the result
with the same arc-length projection `ItemPreviewSightOrder` uses
(`ItemPreviewEntry.TryFindNearestPointOnPolyline`); it applies no filter of its own on top —
every host `ItemSightQuery` reports crossed is sighted, full stop. Its walk (`CollectSighted`)
is gated on `PredictionTraceProvider.Version`, the same skip-while-the-aim-is-held-still gate
`ItemRangePreviewController`'s own walk uses, and runs from `ILateTickable.LateTick` — nothing
publishes "a balloon was sighted" today, so this is polling, not subscribing (see the one
exception above).

**Membership deliberately has no centrality threshold — a shallow graze counts.** An earlier
version added its own enter/exit hysteresis here (0.2/0.05 on `TraceHitGeometry`'s `centrality`
output), meant to stop a settling balloon from chattering in and out of the sighted set right at
the edge of its contact circle. It was removed: `ItemRangePreviewController`'s own walk imposes
no such threshold, and `PredictionSightProbe`'s continuous ramp reactions
(`SightScalePulseReaction` and siblings, which read raw `Sight`, never a latch) light up on any
graze at all — so the hysteresis didn't protect against anything those two systems weren't
already handling, it just meant a graze they both correctly counted as sighted could go missing
from here and from the audio cue, undercounting a real chain by exactly the borderline item. The
chatter concern it was guarding against is still covered, just one layer up:
`ItemSightSoundRouter`'s own settle gate (`SightSoundSettleSeconds`) already requires the raw
chain to hold steady before reacting to it, so a slot flickering in and out between grid walks
just keeps resetting that timer rather than needing a second guard here.

`ItemSightTracker` also logs (`Log.Info("ItemSight", …)`, stripped from release builds) every
time the sighted structure itself changes — slot identity or order, not every version-gated walk
that happens to reconfirm the same chain — purely as a debugging aid for watching what the aim
is actually crossing without inferring it from the audio cue downstream.

**Settling, not reacting to every raw change, is what keeps the cue from sounding chaotic.** The
router reads `ItemSightTracker.Sighted` every `Tick` (`UpdateSettleAndTrigger`), independent of
the tracker's own version gate, because a settle timer has to keep accumulating wall time while
the aim holds still, which is exactly when that gate stops firing at all. Whenever the raw
sighted chain differs from the one currently being timed, the timer restarts against the new
one — mirroring `IItemPreviewConfig.SightDelaySeconds`' own "restarts whenever the sighted host
changes" rule for the visual telegraph. Only once a candidate chain has held continuously for
`IItemPreviewConfig.SightSoundSettleSeconds` does it get to actually play. A fast sweep across
several items therefore stays silent the whole way across the board — every transient chain it
passes through on the way resets the timer before it can fire — and only the chain the aim
actually stops on ever sounds.

**A chain replays whole, not incrementally.** `ItemSightTracker.ChainMatches` is the exact,
order-sensitive equality both the settle-restart check and the final
compare-against-what's-playing check use.
Once settled, if that chain is the SAME one already playing (or just played), staying there
stays silent — nothing re-triggers just because the settle timer keeps ticking past the
threshold. If it's DIFFERENT — a new item joined the path, one dropped off the end, the aim
swept the trace back so the same two hosts now sight in the opposite order, or the aim settled
on an entirely different chain — `StopAllActive` cuts whatever the previous chain's run was
still playing (`ISoundPlayer.Stop`, tracked since each `Play` call in `DrainPending`),
`_pending.Clear()` drops anything left queued from it, and the WHOLE new chain is queued fresh
from its first host. A chain that grew by one item therefore doesn't add a single new note onto
the old run — it replays start to end again, one host longer, reading as one continuously
re-confirmed phrase rather than notes trickling in one at a time.

Queued notes drain one at a time, `IItemPreviewConfig.SightSoundStaggerSeconds` apart — never
all at once — each a whole tone (`MusicalPitchExtensions.WholeToneSemitones`) higher than the
last, capped at two octaves (`ItemSightSoundRouter.MaxRampSemitones`, a plain const like
`CombatSoundRouter.MaxRampSemitones` — the ramp cap isn't something a player needs to retune,
only the stagger and settle timings are). So a chain of several items plays as a rising run in
the order the shot would actually reach them, not a chord and not the grid-walk's own arbitrary
visit order.

The moment the raw sighted chain goes fully empty — the aim swept off every item, or stopped
aiming outright — the same stop-and-clear fires immediately, with **no settle delay on the way
out**: only arriving at a chain waits out the settle timer, leaving it is instant, so the cue
never keeps ringing (or waits around) after the aim has visibly already left. The chain itself
resets to nothing at the same moment, so the next item sighted starts a brand new chain from
the root rather than extending a stale one.

## MVC split

Every class in this folder except `AudioSourceVoice` is plain C# — no `MonoBehaviour`, no
`transform`. `AudioSourceVoice` (`View/`) is the single **View**: a pooled `MonoBehaviour`
wrapping one `AudioSource`. `AudioMixerRouter` is a plain-C# adapter that also touches
`UnityEngine.Audio` (mixer asset references, `SetFloat`) — an accepted ports-and-adapters
carve-out, not a View, since it has no `MonoBehaviour`/`transform` and exists purely to hide
the mixer asset behind `IAudioMixerRouter`. Routers and `SfxService` are Controllers;
`SfxEntry` / `SoundBankConfiguration` / `AudioMixerSettings` are the config-flavored Model.

## Adding a new sound

This is deliberately a small, closed set of steps — no new types, no DI changes, no producer
edits:

1. Add a value to `GameSoundId` (append only — never reorder or insert, the sound bank
   indexes entries by ordinal).
2. In the relevant router (or a new one), subscribe to the message that should trigger it and
   call `_player.Play(GameSoundId.YourNewSound, position)`.
3. In the editor, open the `SoundBankConfiguration` asset and author the matching `SfxEntry`
   slot (clips, pitch/volume range, cooldown, cap, priority, channel).

An unauthored `GameSoundId` (empty clip array) is a silent no-op — `TryGet` returns `false`
and `Play` returns `SoundHandle.None` — so shipping the enum ahead of the art asset never
breaks anything.

### Volume envelope & stop routing

`SfxEntry` carries a small envelope: `DelaySeconds` pushes the audible start past the `Play` call
(DSP-scheduled via `AudioSource.PlayDelayed`, so it ignores `timeScale`), `FadeInSeconds` ramps
volume 0→target at play start (one-shots and loops), and `FadeOutSeconds` ramps it target→0 when
the sound is *stopped* — via `Stop(handle)` or another entry's stop routing. The fades are DOTween
fades on the voice's `AudioSource`, unscaled, and 0 means instant. The voice, its limiter slot, and
the throttle stamp are all claimed at `Play` time, not when the delay elapses — a delayed sound can
still be stopped or stolen during its wait, and the natural return fires at delay + clip length. A
faded stop returns the voice through the normal completion path once the fade finishes; scope
resets (`ResetRun`/`Dispose`) and channel stops still cut immediately.

`StopsOnPlay` lets one entry silence others: when it plays, `SfxService` fades out any active voice
whose `GameSoundId` is in the list (each per *its own* `FadeOutSeconds`). Use it for a resolve cue
that should cut a still-playing loop — e.g. a warning loop silenced once the danger passes.

## Melodic pops (streak-driven scale)

The pop sound for an ordinary balloon is not one fixed clip — it climbs a musical scale as
your streak of same-color pops grows. Consecutive pops step up a **pentatonic** scale (a
scale with no adjacent semitones, so any order of notes still sounds pleasant, never
clashing), so a hot streak sounds like a rising musical phrase instead of the same click
repeated. Breaking the streak resets the phrase back to the root note.

The flip side is deliberate: a *bad* outcome — deflecting off a tough balloon, or the shot
hitting a wall — plays a distinct, intentionally sour note (a semitone rub against the
current pop pitch) instead of a generic buzz. So the two failure sounds are audibly
different from each other, and different from every pop, and you register "that went wrong"
before you've even seen why.

Mechanically: `SfxEntry.MelodicMode` selects between `None` (plain random pitch — most
sounds), `ScaleWalkUp` (the simple-balloon pop; a net-climbing yoyo — `VariationPicker` maps
the current streak to a scale degree read from `SoundBankConfiguration.MelodicScale`/
`MelodicRootSemitone`, each cycle rising one scale octave then dipping back the entry's own
`MelodicSkipSteps`, so the pitch trends up without a jarring reset, ceilinged at the entry's
own `MelodicMaxOctaves`), `ScaleWalkDown` (the same yoyo mirrored below the root — dips down
first, then works up), and `Tension` (deflect/wall-hit; offsets `SfxEntry.TensionSemitones`
against whatever semitone the pop system is currently on). `MelodicMaxOctaves` and
`MelodicSkipSteps` are per-`SfxEntry` fields, so each `ScaleWalkUp`/`ScaleWalkDown` sound
tunes its own climb independently. `ProgressionSoundRouter` feeds the pop streak in via
`IMelodicContext.SetStreak` (the value is `IColorStreak.HighestStreak`) on every `StreakChangedMessage`; `SfxService` remembers the last
melodic semitone so a `Tension` entry can react against it.

`WallHit` carries a melodic descent tied to shields left. `WallHitMessage` includes the
shields-remaining count, and `CombatSoundRouter` plays the cue as `ScaleWalkDown` at
`depth = max(0, ShieldToneThreshold - shieldsRemaining)` — the threshold lives on the flight
config (`IProjectileFlightConfig.ShieldToneThreshold`, the "shields config", default 5). So
while shields are at or above the threshold the tone stays on the root, and each shield below
steps it one degree down. Because the depth is a pure function of the live count, regaining
shields lifts the tone back toward the root on the next hit — no counter, nothing to reset on
reload. `ShieldLost` and `ShieldGained` play plain. A play with an explicit `melodicStreak`
never updates the ambient pop key, so it can't disturb the `Tension` cues. **The melodic pop
entries ship dormant** — see *Deferred*.

### A second, independent ramp: `CombatSoundRouter`'s own pitch counters

The player-facing effect is simple: keep popping without a break and each pop sounds a little
higher than the one before — a rising run of notes that rewards staying on one thing. What
counts as "one thing" is either a colour or a balloon type, and crucially **never both at
once**; which of the two applies to a given pop is decided per pop, as described below.

This is a different mechanism from the *Melodic pops* scale above. That one is
`SfxEntry.MelodicMode`/`SetStreak`, a shared facility gated behind authored entries and
**currently dormant**. `CombatSoundRouter` runs its own pitch system from plain counters, and
it is **live today**: it passes an explicit `semitoneOffset` into `Play`, added on top of
whatever pitch the entry would otherwise use, dormant `MelodicMode` or not.

One word of warning before the detail: **"streak" means two different things here.** The
rising run of notes is informal — just consecutive pops of the same thing. The game's *combo
streak* (`StreakChangedMessage`) is a separate scoring concept, and it is not decorative here:
breaking it resets one of the two counter families, as the reset rules below spell out.

The counters come in two families that never mix, and they now live in different places. One
is the colour counters (`_colorPopsByBall`, one dictionary of pops per palette colour name
per ball, plus a shared one for pops no ball caused), still private to this router. The other — per-`BalloonType` pops and deflects, pierce discharges and wall
bounces — moved to `FlightStatsService` (`Game/Flight/`), because "how many Toughs died this
flight" is a gameplay fact that metrics wants too, and two systems counting it separately
would eventually disagree. The router reads those through `IFlightStatsSource.Of(ball)`, naming the ball its message carries. Each ball ramps its own pitch, so two balls in flight never step each other's notes; a ball's colour counters are dropped when the registry retires it, as are `ItemSoundRouter`'s per-ball pickup ramps.

The read is **post-increment**: `HitPipeline` records the hit before publishing it, so by the
time the router's handler runs the count already includes this pop. The step is therefore the
count minus one, which is what keeps the flight's first pop of a type on the root.

**A pop takes the colour counter or a type counter, never both.** `OnActorHit` first resolves the
popped balloon to a `GameSoundId` — a special type maps to its own id (e.g. `BalloonPopTough`);
anything else stays on the generic `BalloonPop`. Only a pop that stays on `BalloonPop` *and*
has a colour reads and bumps the colour dictionary; every pop that resolved to a dedicated type
id instead bumps its own type counter and never touches the colour dictionary at all. Colour and
type aren't two axes tracked side by side, they're a fork, and only one branch fires per pop.

A ripple's pops (`DamageFlags.Ripple`) sound at the colour counter as it stands but do not bump it: the
cluster the shot burst set them off, and a ring of same-coloured neighbours would otherwise run the
colour up the scale in one frame.

For most special types the fork discards nothing: Tough, Tougher and Unbreakable are
colourless — `BalloonModelFactory` builds them from `ToughBalloonModel` and
`UnbreakableBalloonModel`, neither of which implements `IHasColor` — and Rainbow is a
wildcard whose `Color` holds the `__rainbow__` sentinel rather than a palette colour, so
there is no real colour to lose in either case.

**Silver and gold are the exception, and it is worth knowing about.** They are ordinary
coloured balloons: `IsSimpleFamily()` groups them with `Simple`, they take part in colour
streaks like any other balloon, and the only thing that sets them apart is the score they
award. But `PopSoundFor` still gives each its own pop id — silver and gold want their own pop
sound — and a distinct id is what routes a pop down the type path. Their falling off the
colour ramp is a consequence of that sound choice, not a decision about pitch progression: a
gold balloon advances the Gold counter and its colour never advances the colour ramp. Pop
red, red, gold-that-happens-to-be-red, red, and the fourth pop sounds at the *third* step,
not the fourth, even though the colour streak itself never broke. So the colour dictionary
is not a record of "pops per colour this flight" — it counts plain `Simple` pops only, and
must not be read as anything broader.

Every counter here — colour, type, deflect, pierce, bounce — shares exactly one property, and
it is the important one: the current count is read and used to compute *this* pop's pitch step
**before** it is incremented. The order is load-bearing, not incidental. The first pop of a
colour or type has to land on the root (the colour's or type's base note, with no step added),
which only works if the value read for pitch is the pre-increment count. In every other
respect — direction, cap, reset boundary — they differ, as below. The colour ramp
steps by a whole tone per pop (`MusicalPitchExtensions.WholeToneSemitones` = 2), capped at
`MaxRampSemitones` = 12 semitones (one octave), and rides on top of a colour-specific root note
from `MusicalPitchExtensions.ColorRootOffset` — so each colour climbs its own key rather than a
shared one. The six type counters step and cap the same way. The wall-bounce counter
(`_bounceCount`) instead steps *chromatically*, one semitone down per bounce, capped at the same
12 — this is a second offset layered on top of the shields-depth descent already described
above, not a replacement for it. The unbreakable-deflect and pierce-discharge counters follow
the same read-then-increment order but are uncapped: deflect steps chromatically, pierce steps
by a whole tone, and either can in principle drift arbitrarily far from the root over a very
long unbroken run.

The two main families also don't share a reset schedule — each has its own boundary, and
knowing which is what keeps this mechanism debuggable:

- A ball's colour counters clear whenever its combo streak breaks (`StreakChangedMessage` with
  `Streak == 0` naming that ball) and are dropped on its retirement; the shared counters for
  unattributed pops clear on `ProjectileLoadedMessage` and on a broken shared streak.
- Everything in `FlightStatsService` — type pops and deflects, pierce discharges, wall bounces —
  is kept per ball: a ball's counts start when it loads and are dropped when the registry retires
  it, and routers read them with `Of(message.Projectile)`. A broken streak does not touch them. The bounce counter
  used to reset a beat later, on `ProjectileFiredMessage`; moving it onto the same boundary is
  safe only because a wall hit cannot arrive before launch, which
  `FlightStatsServiceTests.WallBounces_AreZeroBetweenLoadingAndFiring` pins.

This distinction matters beyond bookkeeping: the colour dictionary and the type counters are not
interchangeable state. Merging them would break the fork above — a gold pop would start bumping
whatever colour's entry instead of the Gold counter it's supposed to advance — and giving the
type counters the colour dictionary's streak-break reset would make a broken streak silently undo
type-ramp progress that today survives streak breaks.

## Channels and duck-on-pause

Every `SfxEntry` names an `SfxChannel`: `Gameplay` (pops, shots, items — most sounds),
`UI` (button taps/confirms), or `Stinger` (level-up fanfare, game-over sting). `SfxService`
asks `IAudioMixerRouter.GroupFor(channel)` for the `AudioMixerGroup` to route a voice's
output to, so mixing/ducking is entirely the mixer router's decision — `SfxService` itself
never inspects pause state.

`AudioChannelController` is the only place that reacts to pause: on `PausedMessage` it ducks
the `Gameplay` channel, on `ResumedMessage` it un-ducks it, and on `GameOverMessage` it stops
every currently-playing `Gameplay` voice outright (`SfxService.StopChannel`). `UI` and
`Stinger` are left alone in both cases, so a level-up fanfare or a button tap is never cut
off by the freeze that silences pop spam.

`IAudioMixerRouter`'s registered implementation is `AudioMixerRouter`, a plain-C# adapter
over an `AudioMixer` asset described by `AudioMixerSettings`: `GroupFor` looks up the
group assigned to that channel, `SetChannelDucked` sets the channel's exposed volume
param to `AudioMixerSettings.DuckVolumeDb` (or back to 0 dB). Until the `AudioMixerSettings`
asset is authored and assigned, it degrades to exactly the old no-op behavior — every
channel resolves to the mixer's default output group and ducking does nothing — so nothing
breaks while the asset is missing. See *Configuration* for what to author to turn ducking on.

## The player's volumes

The player sets two volumes on the settings menu (`Game/SettingsMenu`, on the launch screen and in play): the sound
effects and the music (`AudioVolume`). Each is one group under the mixer's Master: `Effects`, which the
`Gameplay`, `UI` and `Stinger` channels play through, and `Music`, which the `Music` channel plays through.
Each group's volume is exposed (`EffectsVolume`, `MusicVolume`), and `AudioVolumeController` sets it from
`IAudioVolumes` as the player moves a slider: `AudioMixerRouter.DecibelsFor` turns a level of 0..1 into
decibels (20·log10, so the slider's middle is -6 dB and 0 is the mixer's floor, -80 dB, silent). Being on
the group, a volume scales every voice of its channels, playing or not, under any fade a voice runs itself.
These parameters are the player's alone: ducking has its own per-channel parameters (`_exposedVolumeParams`,
unset in the shipped asset), so a duck never fights a slider.

A slider's every move writes `PlayerPrefs` (`PlayerPrefsAudioVolumeStore`); the write reaches the device's
storage when the menu closes (`IAudioVolumes.Save`). The next launch reads the volumes back before the first
sound.

## Voice limiting, throttling, and coalescing

Three independent guards keep a burst of simultaneous pops from either sounding like a wall
of noise or exceeding the platform's real concurrent-voice budget:

- **`SfxThrottleGate`** — a wall-clock cooldown per id (never frame-based: a frame-based
  window would fire twice as often at 120 Hz as at 60 Hz). Within a short coalescing window
  it also counts a "burst index" instead of hard-dropping every extra request.
- **`VariationPicker`** — spends that burst index as a pitch spread and a volume falloff, so
  a burst reads as a quick pitched "chord" rather than N identical clicks.
- **`VoiceLimiter`** — enforces a per-id cap (e.g. only 3–4 concurrent pops) and a global cap
  (`SoundBankConfiguration.GlobalVoiceCap`, comfortably under a phone's real-voice budget).
  Over cap, it steals the oldest same-id voice, or — if every slot belongs to a different id —
  the lowest-*priority* voice, so `LevelUp`/`GameOver` (high priority) can never be starved by
  pop spam, and an equal-or-lower-priority newcomer is dropped rather than stealing a peer.

## The `SoundHandle` generation guard

`SoundHandle` is the only way to stop a specific loop (currently `CruiseLoopStart`). It
carries a voice-slot index *and* a generation counter. Every time `SfxService` (re)plays a
slot — including when `VoiceLimiter` steals it out from under an existing sound — the slot's
generation is bumped and the new `SoundHandle` captures the bumped value. `Stop(handle)`
compares the handle's generation against the slot's *current* generation and no-ops if they
don't match. This matters because a caller can legitimately hold a stale handle: if the
cruise loop's slot gets stolen by a higher-priority sound before `Stop` is ever called, the
old handle must not tear down whatever new sound is now occupying that slot. Without the
guard, a late `Stop` would silently kill an unrelated voice.

`GameSoundId.CruiseLoopStop` is **reserved, not a bug** — it is not currently played anywhere.
The cruise loop ends by calling `ISoundPlayer.Stop(handle)` on the `CruiseLoopStart` voice,
not by playing a separate "stop" cue; the enum value exists so a distinct stop *sound*
(rather than an abrupt cutoff) can be authored later without renumbering the bank.

## Configuration (in-editor authoring requirements)

None of this feature makes a sound until it is wired in the Unity Editor:

- **`SoundBankConfiguration` asset** (`Configuration/Sound Bank Configuration` menu) — one
  `SfxEntry` per `GameSoundId` (each with its own `MelodicMaxOctaves`/`MelodicSkipSteps` when
  its mode is `ScaleWalkUp`/`ScaleWalkDown`), plus the shared `MelodicScale`/
  `MelodicRootSemitone` (the key) and `GlobalVoiceCap`. `OnValidate` auto-resizes the entry
  array when a new `GameSoundId` is appended, but clips must be dragged in by hand per entry.
- **The `SfxVoice` prefab** — a `GameObject` with `AudioSourceVoice` + a plain `AudioSource`.
  Recommended `AudioSource` settings: **Play On Awake off**, **Loop off** (both are set by
  code on every `Play()`), spatial blend 0 (2D — `AudioSourceVoice` also forces this at
  runtime).
- **`AudioMixerSettings` asset** (`Configuration/Audio Mixer Settings` menu) — the `AudioMixer`
  reference, one `AudioMixerGroup` per `SfxChannel` (`Gameplay`/`UI`/`Stinger`), the matching
  exposed volume param name per channel (must match the name exposed on the `AudioMixer`
  itself), `DuckVolumeDb` (default -12), and the exposed volume param name per `AudioVolume`
  (`_volumeParams`: `EffectsVolume`, `MusicVolume`). `OnValidate` auto-resizes the arrays when a
  new `SfxChannel` or `AudioVolume` is appended. The shipped asset sends the `Gameplay`, `UI` and
  `Stinger` channels to the `Effects` group and `Music` to the `Music` group.
- **Scene wiring** — `GameLifetimeScope` needs the `SoundBankConfiguration` asset, the
  `SfxVoice` prefab, and the `AudioMixerSettings` asset dragged into its
  `_soundBank`/`_sfxVoicePrefab`/`_audioMixerSettings` fields. Any of the three left
  unassigned degrades gracefully (`RegisterAudio` logs a warning and skips registration if
  the voice prefab is missing; a missing bank falls back to an empty in-memory one; a missing
  mixer settings asset falls back to master output with ducking as a no-op), but no sound
  plays until the prefab and bank are set, and ducking stays inert until the mixer asset is.
- **Project Settings → Audio** — set **Max Real Voices** deliberately, comfortably above
  `GlobalVoiceCap` (Android budgets are tight, ~32 real voices); DSP buffer size should bias
  toward **Good/Best Latency** on target devices.
- **Clip import settings** — short SFX: **ADPCM + Decompress On Load** (near-zero decode
  cost, no per-play hitch). Very short stingers: PCM. Long music/ambience (future): Vorbis +
  Streaming. Downsample to ~22 kHz where it stays transparent. Keep clips out of
  `Resources/`.

### A clip made here: the mushroom's bump

`Assets/Audio/Gameplay/mushroom-bop.wav` (`GameSoundId.MushroomBounce`) was not fetched. It was made for the
game by arithmetic alone, so it has no licence and no attribution to record. The owner asked for a short
sound for a ball hitting a mushroom and chose this one, the "bop", of five made for him.

The recipe, should it need making again or a sibling made beside it: a sine that falls from 280 Hz to 150 Hz
with a time constant of 20 ms and dies away with one of 35 ms, a faint 3 ms noise click at its start, 130 ms
long with a 3 ms fade at its end, normalized to a peak of 0.89, mono, 44.1 kHz, 16 bit. The script that made
it is not in the project.

It is imported as the other short one-shots are (ADPCM, decompressed on load; its own 44.1 kHz, like `bubble-pop.wav`). Its entry is the last of the bank and was written into the asset by hand: the one clip, four voices,
priority 120, no loop, no pitch or volume range of its own (`MushroomSoundRouter` sets the note and the
volume). `ShippedMushroomSoundsTests` pins it.

### A clip made here: the unbreakable's deflect

`Assets/Audio/Gameplay/agogo-deflect.wav` (`GameSoundId.BalloonDeflectUnbreakable`) is a struck agogo bell: a
short, hard two-tone clank, so a shot glancing off an unbreakable balloon sounds like metal and like an
instrument. It was made for the game by arithmetic alone, so it has no licence and no attribution to record.
The owner chose it of three made for it; a gamelan kettle gong and a gamelan bronze bar were the others.

The recipe: four decaying sines on D5 (587.33 Hz) at 1, 1.49, 2.43 and 3.62 times that pitch, with amplitudes
1, 0.65, 0.25 and 0.12 and time constants of 110, 80, 50 and 25 ms, each starting at a random phase, under a
1.5 ms raised-cosine onset; a mallet click over them, 8 ms of white noise through a second-order band-pass of
2.5 to 7 kHz, dying away with a time constant of 1.8 ms, peaking at 0.4 (on the scale where the first sine starts at 1). It is 350 ms long with a
20 ms fade at its end, normalized to a peak of 0.89, mono, 44.1 kHz, 16 bit. The script that made it is not in
the project.

It is imported as the mushroom's bump is. Its entry plays it at 0.2 to 0.3 of full volume, with eight
voices, priority 150, and the climb (`CombatSoundRouter` steps it a semitone up for each unbreakable the ball
has deflected off this flight).

### A clip made here: the unbreakable's pop

`Assets/Audio/Gameplay/kempul-pop.wav` (`GameSoundId.BalloonPopUnbreakable`) is a kempul, a gamelan hanging
gong, struck once on G3: deep, slowly beating, ringing for about a second. An unbreakable balloon going is a
rare and heavy moment, and the gong sits a fifth under the agogo's D5, so a flight that clanks off unbreakables
and then breaks one is heard in one key. Like the deflect it was made for the game by arithmetic alone, so it
has no licence and no attribution to record. The owner chose it of four gamelan sounds made for it; a pair of
kettle gongs, a falling run of bronze bars, and this gong struck with a kettle gong were the others.

The recipe: six decaying sines on G3 (196 Hz) at 1, 1.006, 2.02, 2.87, 4.13 and 5.6 times that pitch, with
amplitudes 1, 0.7, 0.3, 0.28, 0.15 and 0.08 and time constants of 550, 550, 250, 120, 50 and 25 ms, each
starting at a random phase; the first two are a doublet a little over a hertz apart, which is the gong's slow
beat. Every partial starts 1.2% sharp and settles onto its pitch with a time constant of 30 ms, as a bossed
gong sags under the strike. A 3 ms raised-cosine onset, and a mallet thud under it: 30 ms of white noise
through a second-order band-pass of 80 to 600 Hz, dying away with a time constant of 10 ms, peaking at 0.35
(on the scale where the first sine starts at 1). It is 1 s long with a 40 ms fade at its end, normalized to
a peak of 0.89, mono, 44.1 kHz, 16 bit. The script that made it is not in the project.

It is imported as the mushroom's bump is. Its entry plays it at 0.6 of full volume, the level the owner
picked it at, with four voices, priority 150, and the type climb
(`CombatSoundRouter` steps it a whole tone up for each unbreakable the ball has popped this flight, up to an
octave).

## Deferred / not yet live

- **The `AudioMixer` asset itself is not yet authored.** The router and its config type
  (`AudioMixerRouter`/`AudioMixerSettings`) are shipped and registered — routing and ducking
  work end-to-end once someone builds the `AudioMixer` asset (Gameplay/UI/Stinger groups,
  matching exposed volume params) and assigns it and an `AudioMixerSettings` asset to
  `GameLifetimeScope`. Until then it degrades to master output with a no-op duck; no code
  change is needed to activate it, only in-editor authoring. A smooth snapshot-transition
  duck (instead of the instant `SetFloat` shipped now) is a possible later refinement behind
  the same `IAudioMixerRouter` seam, not a commitment.
- **Melodic pops are dormant.** The `ScaleWalkUp`/`ScaleWalkDown`/`Tension` machinery is code-complete and
  tested, but ships live only once a sound designer authors `SfxEntry`s with those modes set
  and the scale/tension semitones tuned by ear — until then every pop plays with plain random
  pitch.
- **Coalesce window/burst cap are `const`s** on `GameScopeRegistration`
  (`CoalesceWindowSeconds`, `MaxBurstPerWindow`) rather than fields on the sound bank SO —
  they were frozen at Step-1 authoring time; migrating them onto the SO is a Phase-2 task.
- **Automated SFX fetching — SHIPPED (editor-only).** On the `SoundBankConfiguration`
  inspector (custom editor in `Audio/Editor/`, never ships), each sound with a fetch prompt and
  no clip yet grows an inline **"Fetch clips (Freesound)"** foldout: fetch candidates, audition
  them in-editor (▶, via `AudioUtil`) or open on the site, and Accept to import + assign. Source
  is Freesound filtered to CC0 + CC-BY; CC-BY attribution is recorded to
  `Resources/AudioAttributions.json`. Needs a free Freesound token (`FREESOUND_API_TOKEN` env
  var, or paste it into the inspector — stored per-machine, never committed). Before shipping any
  fetched CC-BY audio: clear Freesound's API TOS and confirm a credits screen shows the recorded
  TASL attribution.
- **Full spatial 3D, a Launcher-scene voice, and a dedicated music/ambience bus** are all
  out of scope for now — see `Assets/Source/Plans/PLAN-Audio.md` for the fuller reasoning.
