# Audio / SFX

Gives gameplay a voice: every time something happens on screen — a balloon pops, a shot
fires, a shield breaks, you level up or lose — this system decides what sound to play and
plays it. It is a pure **listener**: it never triggers gameplay, only reacts to it. Native
Unity audio only (`AudioSource` + `AudioMixer`), no middleware.

## The sound of the board

The launch recording keeps its original entry, timing and mixer path. `MusicSoundRouter`
listens to `IActiveScenario.Current`, including the paper override on bonus levels. Each
backdrop has two seamless textures: air moving through open sky, distant meadow calls
and insects, a quiet current with small ripples, or a quiet room with rustling paper and
graphite. Both voices use the Music slider. At sunset the inactive voice fades to silence
and its partner rises. Changing scenery fades out the old pair while the new pair starts.
Airborne play leaves 55% of the active bed; a popup leaves 28%. Danger slows the air.

`DisturbanceSoundRouter` plays a `SkyGust`, `GrassRustle` or `WaterSurge` through Effects
on the active backdrop. Paper has no extra cue. Two signals drive the response:

- Bombs and nukes report round blasts on `ImpactEventBus`. Radius squared times strength
  estimates displacement. A nuke moves more air, grass or water than a bomb.
- A Snipe or cruise-earned pierce sends `PierceDischargedMessage` when it shatters a
  line of balloons. The sound follows the centre of that line and scales with the
  number shattered. Arming, passing through the board and empty bounces add no gust.

Only the strongest visible disturbance in a frame plays. Each backdrop has three takes
sharing one voice and a two-second cooldown, leaving quiet between groups of impacts.
The separate flight wind still follows cruise speed at a lower level.

The cannon has a short pressure release, the pencil a wooden contact and a rolling stop.
Balloon skins lose tension quickly; heavier shells gain a second, lower knock. The first
direct pop of a new shot can carry a tuned resonance. A second layer with `IgnoreShotOffset` plays a
different take of the material at nearly its original speed, even at the top of a streak. Metal and
glass have short, unevenly spaced overtones. Most frequent contacts have multiple takes;
the picker avoids immediate repeats. A little stereo width locates an impact without
losing the board edge on one earbud. See `Haptics/README.md` for the tactile counterpart.

## Folder structure

| File | Responsibility |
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
| `ShotFocus` | Tracks the newest firing, its first 1.25 seconds and its highest audible streak milestone. Shared by the combat, item, mushroom, progression and lightning feedback paths |
| `Routing/CombatSoundRouter` | Hits, shots, reload (`ThrowerReadyMessage`), per-ball cruise, doomed warning, pierce and shield sounds. A direct coat loss or ripe cluster fold uses a lighter `BalloonPop`; ripening, burst and foam use the material layer at different strengths. Fast fuse beats use `DiscoWaveTick` |
| `Routing/ProgressionSoundRouter` | Streak, score chime (the level-complete pop is pitched by the latest ball's colour, via `IProjectileRegistry.ShotOrCurrent`), level-up (+ fill, dismiss), level transition, board clear, game-over |
| `Routing/ItemSoundRouter` | Per-item activation, overflow heart, the Sharpshooter sky light's gust when a ball loads piercing |
| `Routing/DangerSoundRouter` | Starts/stops the `DangerWarn` loop as `IDangerLevel` crosses `DangerLevelThreshold` |
| `Routing/WindSoundRouter` | Drives the `WindLoop` volume from the fastest cruising ball in flight (TotalCruiseTaps, read from `IProjectileRegistry`) via `SetVolumeFactor` |
| `Routing/MusicSoundRouter` | Navigation-driven music: plays `LaunchMusic` in the Launch state, stops it (fading) on the move to Game. In `Game`, crossfades a day/night gameplay-loop pair (the current time-of-day loop at full volume, the other ducked, swapping smoothly as `IsNight` flips); both loops duck while a shot is in flight — the window opens on `ProjectileFiredMessage`, not on `ProjectileLoadedMessage` — and pitch down together as danger level rises, toward a tritone at max danger |
| `Routing/ItemSightSoundRouter` | Plays `ItemSighted` as an ascending run whenever the settled chain of item-hosting balloons the aim's prediction line crosses changes — see *The item-sighted cue* below. Detection itself lives in `Item/ItemSightTracker`, not here |
| `Routing/NukeSoundRouter` | The nuke's fuse and wind: the armed alarm (`NukeArmed`, on `NukeArmedMessage`), a beep per count rising a step each (`NukeCountdownBeep`, on `NukeCountdownMessage`), the boom (`BalloonPopNuke`, on `NukeDetonatedMessage`) and the gust after the blast (`NukeBreatherWind`, on `NukeBreatherMessage`). The dents' clank is `CombatSoundRouter`'s |
| `Routing/MushroomSoundRouter` | Rubber cap bumps rise with the wall count. A cut shares the graphite stroke; the first banked charge plays the Snipe cue. |
| `Routing/DiscoSoundRouter` | The wave plays a plucked glissando; distance sets the pitch of the quieter ticks. |
| `Configuration/GameSoundId`, `SfxChannel`, `SfxEntry`, `ISoundBankConfiguration`, `SoundBankConfiguration` | The data side — see *Configuration* below |

**Namespace:** `BalloonParty.Audio` (`.Routing`, `.View`, `.Configuration` for their folders).

## The pipeline

Nothing publishes a new message for audio. Every sound rides an event the game already
publishes for other reasons:

```
gameplay event (MessagePipe) → Router → ISoundPlayer.Play(id, position) → SfxService
    → throttle gate (cooldown, burst, BoardMix) → variation picker → voice limiter (cap/priority)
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

The bank uses a major pentatonic scale for ordinary pops, harder breaks and progression.
`ProjectileFiredMessage` puts a shot in the foreground for 1.25 seconds. Loading the
next ball, waiting through a gap or retiring a newer ball never restores an old shot.
Only a direct hit from that opening can spend the shot's one ordinary pop note.
Rewards, warnings and completion cues have their own rules throughout the flight.

`ProgressionSoundRouter` updates the shared melodic context on every streak change.
The newest shot can earn a wooden accent at 4 during its opening. Streaks of 8 and
16 earn stronger accents even later in that shot. Each threshold is offered once per
shot, with a 750 ms cooldown; switching colour never restarts the phrase.

`ScoreChime` is a short, unpitched shuffle of paper. An arrival can sound after
180 ms without a foreground pop, provided a reward or sweep isn't leading. Once one
shape has sounded, the rest of the group across all colours stays quiet. Every arrival
extends the group's cooldown, so the next sound needs 550 ms without an arrival.
Skipped arrivals don't queue up or affect the payout.

`VariationPicker.ForSource` resolves ascending notes after combining the walk with the
router's colour or type offset. It picks the nearest scale tone and folds pitches above
+19 semitones down by octaves so the source stays within Unity's 3× limit. This also keeps
the timed voice return consistent with playback. Plain impacts retain small variations;
the melodic walk never adds random detuning to a burst.

Mechanically: `SfxEntry.MelodicMode` selects between `None` (plain random pitch — most
sounds), `ScaleWalkUp` (the simple-balloon pop; a net-climbing yoyo — `VariationPicker` maps
the current streak to a scale degree read from `SoundBankConfiguration.MelodicScale`/
`MelodicRootSemitone`, each cycle rising one scale octave then dipping back the entry's own
`MelodicSkipSteps`, so the pitch trends up without a jarring reset, ceilinged at the entry's
own `MelodicMaxOctaves`), `ScaleWalkDown` (the same yoyo mirrored below the root — dips down
first, then works up), and the optional `Tension` mode (offsets `SfxEntry.TensionSemitones`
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
reload. The last shield spent during the opening can add a dry crack. A shield pickup
plays the item's spring click once. The first speed tap during the opening gives a
short rush of air; the wind loop tracks cruise speed. The pencil settles once at shot end.

### A second, independent ramp: `CombatSoundRouter`'s own pitch counters

`CombatSoundRouter` supplies the per-flight offsets to `Play`. The counters advance even
when the mix drops a sound; the next audible event still reflects the current shot.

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

**Lucky Wrap.** `CombatSoundRouter` plays `BalloonPopLuckyWrap` when the gift bursts.
`Assets/Audio/Gameplay/lucky-wrap.wav` combines a short downward pressure pulse with a puff of air
and clusters of foil crackles. `LuckyWrapWave` plays `BalloonPopSilver` or `BalloonPopGold` once
when the wave releases. The crackle is quieter than the metal in the bank and leaves
the other impacts at their usual volume. Silver briefly softens the board; gold rings
into a longer gap after the catch. Plain and wrapped reds climb the same
colour ramp, and a wrapped rainbow keeps its rainbow pop. The legacy `SimpleSilver` and `SimpleGold`
types also use the ordinary colour pop. The card-granting balloon keeps `BalloonPopGolden`.

The colour and type ramps add two semitones per step up to an octave. Each colour
starts from `MusicalPitchExtensions.ColorRootOffset`. A wall bounce subtracts one semitone
per bounce up to an octave, in addition to the shield descent. The unbreakable's deflects
rise chromatically and pierce discharges rise by whole tones. Plain playback limits
router offsets to an octave either way.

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

For example, breaking a streak resets the pitch of a wrapped red balloon while the next rainbow
in the same flight continues its own climb.

## Channels and duck-on-pause

Every `SfxEntry` names an `SfxChannel`: `Gameplay` (pops, shots, items — most sounds),
`UI` (buttons), `Music` (intro and scenery), or `Stinger` (completion and game over). `SfxService`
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

`SfxThrottleGate` checks each cue's cooldown and the 60 ms burst window. It then asks
`BoardMix` about other recently accepted sounds, using unscaled time so slow motion keeps
the same spacing. Only admitted sounds start cooldowns. The mix resets with the run.

- In the foreground, pops share a 58–106 ms interval, contacts 58 ms, items 76 ms and
  details 105 ms. A ricochet can coexist with a pop; many simultaneous pops share one attack.
- Each foreground impact adds to a decaying load (230 ms time constant). As it rises,
  subsequent hits soften and the gap between material attacks grows. Follow-up pops
  play just the material layer. A streak accent or Disco sweep takes over the melody
  while it sounds; a displaced note never queues.
- Older shots, indirect damage and late hits share a separate budget. Impacts play at
  40% gain at least 160 ms apart, items at 55% at least 240 ms apart. They leave the
  new shot's cooldown and note available, even when both hit in the same frame.
- A silver release or colour bar halves incoming board impacts for 160 ms; gold,
  heart and Disco take 280 ms. A nuke, level completion, board clear, level-up or
  game over fades active backing notes over 35 ms, leaves 24% of incoming impacts
  for 400 ms and restores them over 160 ms. Material hits already sounding ring out.
  Button presses, ambience and warnings stay independent.
- `VariationPicker` reduces the volume of later voices in a burst. `VoiceLimiter` enforces
  per-entry limits and the bank's global cap of 28 voices. It steals the oldest same-ID
  voice first; at global capacity a higher or equal priority can replace the lowest one.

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
  reference, one `AudioMixerGroup` per `SfxChannel` (`Gameplay`/`UI`/`Stinger`/`Music`), the matching
  exposed volume param name per channel (must match the name exposed on the `AudioMixer`
  itself), `DuckVolumeDb` (default -12), and the exposed volume param name per `AudioVolume`
  (`_volumeParams`: `EffectsVolume`, `MusicVolume`). `OnValidate` auto-resizes the arrays when a
  new `SfxChannel` or `AudioVolume` is appended. The shipped asset sends the `Gameplay`, `UI` and
  `Stinger` channels to the `Effects` group and `Music` to the `Music` group.
- **Scene wiring** — `AppLifetimeScope` needs the `SoundBankConfiguration` asset, the
  `SfxVoice` prefab, and the `AudioMixerSettings` asset dragged into its
  `_soundBank`/`_sfxVoicePrefab`/`_audioMixerSettings` fields. Any of the three left
  unassigned degrades gracefully (`RegisterAudioCore` logs a warning and skips registration if
  the voice prefab is missing; a missing bank falls back to an empty in-memory one; a missing
  mixer settings asset falls back to master output with ducking as a no-op), but no sound
  plays until the prefab and bank are set, and ducking stays inert until the mixer asset is.
- **Project Settings → Audio** — set **Max Real Voices** deliberately, comfortably above
  `GlobalVoiceCap` (Android budgets are tight, ~32 real voices); DSP buffer size should bias
  toward **Good/Best Latency** on target devices.

## Rendering and tuning

`python Tools/audio/foley.py` regenerates `Assets/Audio/Foley/` with NumPy and SciPy.
The files are mono 24 kHz PCM. Each name seeds its own performance; existing `.meta`
files keep their importer settings and GUIDs. A half-second overlap makes the ambient
loop seam continuous. The bank holds the mix, voice limits and cooldowns. The original
launch MP3 and the `Gameplay/lucky-wrap.wav` opening are separate from this renderer.

For a listening pass, keep the same device volume and run seed. Compare level 1 with
Start From Level 60, which deals the intervening cards. At each level fire once and
leave the cannon alone for eight seconds. Listen for a single tuned pop, quieter
material hits as the flight continues, and paper settling at the score bar. Then fire
as soon as the cannon is ready for six shots. A new shot should be easy to pick out
through earlier ricochets. Check that streak milestones, Disco, the nuke warning and
the level-winning accent still cut through. Repeat with Effects muted to check that
old shots leave space for the cannon click and the Music slider works independently.

## Editor sourcing

- **Automated SFX fetching — SHIPPED (editor-only).** On the `SoundBankConfiguration`
  inspector (custom editor in `Audio/Editor/`, never ships), each sound with a fetch prompt and
  no clip yet grows an inline **"Fetch clips (Freesound)"** foldout: fetch candidates, audition
  them in-editor (▶, via `AudioUtil`) or open on the site, and Accept to import + assign. Source
  is Freesound filtered to CC0 + CC-BY; CC-BY attribution is recorded to
  `Resources/AudioAttributions.json`. Needs a free Freesound token (`FREESOUND_API_TOKEN` env
  var, or paste it into the inspector — stored per-machine, never committed). Before shipping any
  fetched CC-BY audio: clear Freesound's API TOS and confirm a credits screen shows the recorded
  TASL attribution.
