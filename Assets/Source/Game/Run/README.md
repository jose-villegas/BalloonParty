# Run

Owns the **run lifecycle** — the run-based progression model where a loss ends the run and
resets it. A run starts at level 1, and only a meta record (best level / best score) survives
across runs. The one exception is a run the app was closed or killed in: it's saved at each level
boundary and offered as **Continue** on the next launch (see Resuming an interrupted run below).

## Contents

| File | What it does |
|---|---|
| `RunController` | Entry point (`IStartable`/`IDisposable`) singleton. `EndRun()` snapshots the final level/score, commits them to `IRunMeta`, publishes `GameOverMessage`, and transitions to `NavigationState.GameOver`. `RestartRun(bool resetBoard = true)` invokes every `IRunResettable` in ascending `ResetOrder` — `resetBoard: false` skips implementations of `IBoardResettable` (e.g. `BoardClearController`) so a transition cinematic can swap the board itself while run state (score/level/health/counters) still resets; the loss-dismiss transition uses this. It then publishes `RunResetMessage` (for views that can't reset reactively or live outside the reset graph, e.g. progress bars and the thrower's projectile), then transitions back to `NavigationState.Game`. `ResumeRun()` picks up a saved run (see Resuming an interrupted run). Loss triggers reach it two ways: the dev cheat calls `EndRun()` directly; the player-HP pool raises an `EndRunRequestedMessage` which `RunController` subscribes to in `Start`. (A message rather than a direct call, because a loss trigger that is itself an `IRunResettable` — like `PlayerHealthController` — can't depend on `RunController` without forming a DI cycle through the resettable collection this controller resolves at construction.) |
| `IRunResettable` | Implemented by services holding per-run state that must be cleared on restart. `RestartRun` runs them in ascending `ResetOrder` so teardown that must precede other resets (quiesce async work, return pooled actors, clear the grid) can order itself ahead of the rest |
| `RunResetOrder` | Named stages for `ResetOrder` — `Quiesce(0)` → `Board(20)` → `Derived(40)` → `Counters(60)` → `Score(100)` → `Respawn(120)` — so a new resettable picks a stage instead of guessing a magic number |
| `BoardClearController` | `IRunResettable` at the `Board` stage — broadcasts `BoardClearMessage` so every actor returns its pooled view and vacates its grid slot; MessagePipe publishes synchronously, so the board is empty when its `ResetRun` returns |
| `IBoardResettable` | Marker interface for `IRunResettable` implementations whose reset work is board teardown/population (clearing/spawning actors). `RunController.RestartRun(resetBoard: false)` skips these so a transition cinematic can swap the board itself while run state still resets |
| `IRunScore` | Read-only view of the run's `TotalScore` and `LevelStartScore` (what the level being played began with, which its retry and the run save start from), implemented by `ScoreController`. When a run ends `RunController` snapshots the score from here and the level from `ILevelProgress` (`Game/Level/`) |
| `IRetryState` | Read-only interface exposing retry state — `IsUnlimited`, `RetriesRemaining` (`int.MaxValue` while unlimited), `RetriesUsed`, `RetryLevel` (the level the next restart should begin at; zero means a fresh run) and `RetryWithBonusCard` (the staged retry deals a bonus card; cleared with `RetryLevel`) and `Resuming` (the saved run the staged retry resumes, or null; cleared with `RetryLevel`) |
| `RetryTracker` | An `IRunResettable` at the `Score + 10` stage that tracks per-run retries. `IRunConfig.MaxRetries` of 0 or less means unlimited (the shipped asset is 0: a loss can always be retried from the level reached, with the same seeded mix). `PrepareRetry(level, withBonusCard)` (its `IRetryStaging` side) stages a level to retry at, and whether that attempt gets a bonus card; on reset, consumes a retry if one was staged, otherwise clears the counter for a fresh run, so a fresh run also resets the ad gate. Retries are counted even when unlimited, because the ad gate reads the count. `PrepareResume(snapshot)` (its `IRunResumeStaging` side) stages a saved run the same way, and on reset sets the retries used to the saved count rather than counting one. Exposed as `IRetryState` (read), `IRetryStaging` and `IRunResumeStaging` (write) |
| `IRunSeed` / `RunSeed` | The run's own roll, mixed into which levels are on the ground (`Configuration/README.md`, `ScenarioSchedule`), so each run lays out its own surfaces and sky after the opening that every run shares (levels 1–9: sky, the first meadow, sky, the first water). An `IRunResettable` at the `Board + 10` stage: a fresh run rolls a new seed, a retry keeps it, a resume takes the saved one, so the retried level is set where it was. It runs before `LevelDifficultyResolver` reads it (`ScenarioController` reads it on `RunResetMessage`, after every reset), and before `RetryTracker` clears the retry level that tells the two apart |
| `IRetryStaging` | The write side of retry state: `PrepareRetry(level, withBonusCard)`. Only `FailureOffers` holds it, so nothing can stage a retry, or a bonus card, around an ad |
| `IFailureOffers` / `FailureOffers` | What a loss offers: `Current` is a `FailureOffer` (`CanRetry`, `RetryNeedsAd`, `RetriesLeft`, -1 when unlimited, and `FreeRetries`/`FreeRetriesLeft`, the retries the run gets without an ad: the free ones, never more than a capped run has, or with no ad gate every retry of a capped run; the game-over screen pins one heart per free retry). A run's first `IRunConfig.RetriesBeforeAd` retries are free; each one after needs a short ad (0 = never). The shipped asset gives 3 free retries, and with `MaxRetries` at 0 the ad-paid ones have no cap (owner, 2026-11-09). The bonus retry asks for more and gives more: a full rewarded ad for a card on top, so the two stay a choice once both cost an ad. `TryRetryAsync(level, ct)` settles the cost and stages the retry in one step: it shows the ad when needed and stages only if the player didn't skip it. An ad that can't be shown (`Unavailable`, or the SDK throwing) grants the retry, since that isn't the player's doing. Nothing is staged once `ct` is cancelled. `CanBonusRetry` offers a second way back: `TryBonusRetryAsync(level, ct)` plays a rewarded ad and, only if it's watched through, stages the retry with a bonus card. A reward needs its ad watched, so a skip, no fill or an SDK error stages nothing and leaves the plain retry on offer; the one ad also pays a gated retry. It's offered only while `IBonusCardSource.CanDealBonus`, so the ad is never sold for a card that can't be dealt. The only place the game-over flow meets ads, so the game-over screen never talks to an ad SDK |
| `IBonusCardSource` | `CanDealBonus`: whether a bonus card could be dealt right now. Implemented by `Game/Upgrades/RunUpgrades`, which deals the card at the retry's reset |
| `IContinueGate` / `ContinueGate` | What the launch screen's Continue costs: `NeedsAd` when the saved run was lost and has used its free retries (the game-over screen's rule, `RetryAds.RetryNeedsAd`), and `TryPassAsync(ct)`, which shows that ad. The ad is the plain retry's short one, which closing still pays, so it is false only when the ad was called off before it showed; an ad that can't be shown never costs the run. Registered in `LaunchLifetimeScope`, on the save, the rules and the ads of `AppLifetimeScope` |
| `RetryAds` / `AdsRegistration` | The game's side of its ads; showing them is the shared package `com.sharedkit.ads` (namespace `Shared.Ads`; its README describes it). The game shows ads only on failure, and an ad never buys score or the ball cap. `RetryAds` says what each way back costs: a plain retry past the free ones, or Continue on a lost run, a short ad that counts as watched once closed (`AdKind.Interstitial`); a retry with a bonus card an ad to watch through (`AdKind.Rewarded`). `FailureOffers` and `ContinueGate` strike the bargain with the package's `AdRules`: `PassAsync` for the first, which only a skip or a cancelled ask refuses, `EarnAsync` for the second, which needs the ad watched. `AdsRegistration.RegisterAds`, called by `AppLifetimeScope` beside `IRunConfig` since the launch screen asks for ads too, registers the AdMob service on an Android device and starts it, so one ad of each kind loads from launch; a retry that finds none loaded waits `IRunConfig.AdLoadTimeout` (3 unscaled seconds), then goes on. The Editor and a run that plays itself (the device autoplay, `Cheats/Autoplay/`), which has no one to close an ad, get the package's `NoAdService`, where every ad counts as watched. The ad units are `IRunConfig.RetryAdUnitAndroid` and `RewardedAdUnitAndroid`, Google's test units while those are empty, and always in a checked build (`UNITY_ENABLE_CHECKS`), where clicking a live ad is clicking our own. The app ID is in `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset` (Assets > Google Mobile Ads > Settings), Google's sample app ID until the game has an AdMob account |
| `GameOverPresentationGate` | An `IReadyGate` holding the GameOver screen closed until the loss cinematic finishes. Starts closed and is opened by the cinematic producer's `Open()` call; ensures the screen never displays before the beat completes, even on paths with no cinematic beat |
| `IRunMeta` / `RunMeta` | The only state that survives a run — best level and best score. `RecordRun(level, score)` keeps the max of each independently and saves on change, twice: as the document `best` (`RunRecord`, `ProgressSaves`) and under the `PlayerPrefs` keys builds up to 0.0.13 use (`BestLevel`, `BestScore`, through `IDevicePrefs`). At launch each best is the higher of the two and the one behind is brought in step, so an update, going back to such a build and playing on there, or losing either store takes no best away. A damaged document is set aside under `best.kept-…`, one of a newer version is left where that version finds it, what was set aside is looked through when neither store knows a best, and a save that fails is logged while the prefs keep the best. Loaded for display, never fed back into a live run |
| `ProgressSaves` | The progress saved through the shared package `com.sharedkit.persistence` (namespace `Shared.Persistence`; its README describes it): the documents, and `RegisterProgressSaves`, called by `AppLifetimeScope`, the one place that knows they are files in `saves` under the app's data folder. While the editor runs tests they are kept in memory instead (compiled out of every player), the prefs too, so a test that plays the real scenes can't touch the progress of whoever runs it. `SaveNow` has the answer when it returns. A document's class is named in `Assets/Source/link.xml`, since only `JsonUtility` fills it |
| `IDevicePrefs` / `DevicePrefs` | The only way progress reaches `PlayerPrefs`: the run's clock, and the keys builds up to 0.0.13 keep the best run and the saved run under. `MemoryPrefs` stands in while the editor runs tests (no player contains it), so a scene a test loads can't clear the real saved run |
| `RunSnapshot` | The saved run: the level, the seed, the score and hearts that level began with, the held cards by title with their stacks (and the free cards dealt so far, and the live attempt's bonus card), the retries used, whether it was saved on the game-over screen, and the run clock then (`RunSeconds`, and `Clocked`: whether the time is known from the run's start). `TryParse` refuses a corrupt save, one of another `CurrentVersion`, or one with impossible values (no level, a level begun with no hearts, a negative time) with a `Log.Warn`. A save from before the clock reads 0 and false, and still resumes. `SpendRetry(hearts)` turns a save made on the game-over screen into its level's start, a retry spent. Progression, like `RunMeta`, never telemetry |
| `IRunClock` / `RunClock` | The run's play time, which the leaderboard ranks a level's reaching by (`Plans/PLAN-Leaderboards.md`). An `ITickable` that counts game time only while navigation is on `Game` and nothing pauses (`PauseService.IsAnyPaused`), so it stops for the settings menu, the level-up and its cards, a card reveal, the level transition, the cinematics and the game-over screen with its ads. An `IRunResettable` at the `Counters` stage, after `RunSeed` holds the reset's seed and before `RetryTracker` clears the retry: a fresh run starts it at zero (writing the time of the run it replaces to the store first, so Continue after the return to the launch screen takes all of it back), a retry keeps it (the failed attempt's time stays on it), and a resume takes the save's time, or this launch's clock or the store's when either is further on for the same run, so neither Restart level nor closing the app mid-level takes back an attempt's time. `Ranked` is false for a run resumed from a save written before the clock |
| `IRunClockStore` / `PlayerPrefsRunClockStore` | The clock between level-boundary saves: written each second of play as `seed:seconds` in `PlayerPrefs` (`RunClock`), without a disk write; the prefs are saved when the app loses focus, which on a phone comes before the OS can kill it. A resume takes only its own run's time, by the seed |
| `IRunSave` / `RunSave` | Where the snapshot lives between launches, saved at once on each write, since a kill gives no warning. Kept twice as the same text: under the `PlayerPrefs` key builds up to 0.0.13 use (`RunSave`, through `IDevicePrefs`), then as the document `run` (`SavedRun`, `ProgressSaves`). A run is written to the key first, so one that differs from the document is the later one, written by an old build or right before a kill, and wins; an empty key never takes a run away. So an update finds the run, and going back and forth offers the one played last. What can't be read is never offered and never lost: it is kept under `run.kept-…`, and the other copy, or the level saved before, is offered. A document of a newer version is left where that version finds it. A finished run is saved as an empty text beside the text of the run that ended (`Finished`), before the key is deleted: a key that still holds that text after a kill is removed, not offered. Registered in `AppLifetimeScope`, so the launch screen can read it |
| `RunSaveRecorder` | Keeps the save at the last level boundary. As a level begins, after `LevelTransitionCompletedMessage` and after a retry's reset, it saves what the level begins with, the run clock among it; on `GameOverMessage` it saves the game-over screen; a fresh run clears it, except the return to the launch screen's (`RunResetMessage.KeepsSave`), which keeps it for Continue there. It reads whether a reset was fresh, a retry or a resume at `Score + 5`, before `RetryTracker` clears that, and saves on `RunResetMessage`, once the retry count is updated: the retry just spent is in the save. Once a loss is saved, only a reset saves a level start again, because a loss deferred past a level-up arrives inside the transition's own handlers. A resume's reset saves nothing: the save it came from is already that level's start |
| `IRunResumeRequest` / `RunResumeRequest` | The launch screen's Continue, handed to the game scope (the two scopes share no message bus). App scope; the request waits until the game takes it, even if the game scene finishes loading after the tap |
| `IRunResumeStaging` | The write side of a resume: `PrepareResume(snapshot)`, implemented by `RetryTracker`. Only `RunResumeController` holds it |
| `RunResumeController` | Takes the request while the launch screen is up: loads the save, stages it, and calls `RunController.ResumeRun`. A run saved on the game-over screen begins the level it was lost on again, as Try again there would (`RunSnapshot.SpendRetry`: full hearts, one more retry used), and is saved so before it is staged. Leaving the launch screen without a resume (Play) is a new run, and clears the save. Back on the launch screen from a run (Quit, in the settings menu or on the game-over screen), it puts the game back as boot shows it on the next `Tick` (`RunController.ReturnToLaunch`: a fresh reset that keeps the save, the board's layout held for `Game`), and takes the choice again: Continue resumes as at boot, and Play or Start over goes on with the new run the return left. As `ILevelRestart` it is the settings menu's Restart level: the save staged as at Continue, then `RunController.RestartRun`; with no level start saved (a new run's first level) a plain new run |
| `ILevelRestart` | `RestartLevel()`: begins the level being played again as it began — its score, hearts and cards, spending no retry. Implemented by `RunResumeController`, held by `Game/GameSettingsController` |

## Loss flow

```
trigger → RunController.EndRun() → (loss cinematic) → GameOver screen
        → [Restart] → RunController.RestartRun() → Game
        → [Retry]   → IFailureOffers.TryRetryAsync(level): ad if gated, then stages the retry
                    → RunController.RestartRun() → Game, same level
        → [Retry + bonus card] → IFailureOffers.TryBonusRetryAsync(level): rewarded ad, then stages
                    the retry with a bonus card → RunController.RestartRun() → Game, same level,
                    RunUpgrades deals the bonus card
```

Reset happens on **restart**, not on GameOver entry, so the GameOver screen can still show the
final score.

## Resuming an interrupted run

A phone call or the OS killing the app would otherwise cost the whole run. The run is saved at level
boundaries only: a resume replays the saved level from its start, so there's no mid-level board to
restore.

```
launch → save exists → the big balloon says Continue, the small Start over balloon drifts below it
       → big balloon or banner pressed → a lost run past its free retries? ContinueGate: the ad first
                                       → LaunchChoiceController: IRunResumeRequest.Request(), then the ascent
       → RunResumeController (still on Launch): IRunSave.TryLoad
                                               → saved on the game-over screen? SpendRetry, and save it
                                               → RetryTracker.PrepareResume(snapshot)
                                               → RunController.ResumeRun()
       → ascent ends → Game, the first spawn lays out level N; on a meadow, water or page level the
         launch screen's sky opens onto it through the mist (see `Scenario/README.md`)
```

The settings menu's **Restart level** is the same resume in play: the save is the level's start, so
`RunResumeController.RestartLevel` stages it and `RunController.RestartRun` begins the level again, with no
retry spent.

The resume **reuses the retry path**. `PrepareResume` sets `RetryLevel` to the saved level, so every reader
of a retry (level, difficulty, seed, cards, score) sets the level up as its retry would, and
`IRetryState.Resuming` carries the snapshot for the parts a retry doesn't keep: `RunSeed` takes the saved
seed, `ScoreController` the saved level-start score, `PlayerHealthController` the saved hearts, and
`RunUpgrades` the saved cards. `RetryTracker` then sets the retries used to the saved count instead of
counting one more: **resuming a level in play spends no retry**, since quitting and relaunching brings back
the same count.

Continue always goes into play. A run saved on the game-over screen was lost, so continuing it spends the
retry Try again there would: the same level with full hearts, and one more retry used. Past the free retries
it costs the ad too (`ContinueGate`): the big balloon's ribbon then ends in the ad mark ("continue ▶ AD"), and the balloon's press
asks for the ad before anything else happens. It is the plain retry's short ad, so closing it goes on into the game; another balloon pressed while it
loads calls it off and leaves the run saved. Saved as spent before it begins, it isn't counted again if the app closes mid-level.

`ResumeRun` resets everything but the board and stays on `Launch`: nothing has spawned before the first
`Game` (the first spawn waits for it), so the held spawn lays out the resumed level, and resetting the
board here would spawn it twice. Back on the launch screen from a run (Quit), the return has cleared the
board, so once the game has shown `ResumeRun` resets the board too, and its layout waits for `Game` as the
first one does (`Slots/README.md`). Its `RunResetMessage` says the board is settled, since nothing waits on a
cinematic.

A save is dropped when the player starts over (a fresh restart) or presses Start over on the launch screen instead of Continue.
Playing the Game scene directly in the Editor leaves `Launch` without a resume too, so it clears the save. A loss arriving during a `BlocksLoss` cinematic or the `LevelUp` state is **deferred,
never dropped** — `RunController` marks it pending and fires `EndRun()` the moment navigation
returns to `Game`. Outside those gates, `EndRun()` only commits from `NavigationState.Game`
(the GameOver state gate stops a second trigger from ending the run twice).

## Testability seams

`RunController` reaches navigation and cinematic state through `INavigation` and `ICinematicState`
(`Shared/GameState/`) rather than the static `Navigation` / `Cinematic`, so the whole lifecycle is
unit-testable with substitutes.

## Interactions

- **`GameOverMessage`** — published by `RunController.EndRun()`; consumed by the GameOver screen
  and (later) the loss cinematic.
- **`ScoreController`** (`Game/Score/`) — registered as `IRunScore` (read final score) and
  `IRunResettable` (reset on restart).
- **`INavigation` / `ICinematicState`** (`Shared/GameState/`) — injectable seams over the static
  `Navigation` and `Cinematic`.
