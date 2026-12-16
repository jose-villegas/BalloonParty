@page plan_leaderboards Leaderboards

# Leaderboards

> Plan for an online scoreboard: what it ranks, how a run is timed, where scores are kept without a server of
> our own, what the launch screen's scoreboard balloon opens, and what the owner sets up in the Play Console.

**Status:** steps 1 to 4 built: the run clock (`Game/Run/RunClock`), the ranked value with its sending, Play
Games (`Game/Leaderboard/`, see each folder's README), which an Android build uses once the owner's setup (§7)
has put the board ids in `LeaderboardSettings`, and the Scoreboard balloon with its screen. The Launcher scene
takes the balloon and the screen when `Tools/BalloonParty/Launch/Build Balloons` runs. Step 6 built too: the
country boards (§6), which take scores once the owner has made them (§7). Step 5 to come. The service, the
boards, the country and the unsent store are the shared package `com.sharedkit.leaderboards`, which Lunar
Deploy uses too; `Game/Leaderboard/` keeps what is BalloonParty's own.

## 1. What is ranked

One board: **the level a run reached, and how fast it got there.** A higher level always ranks above a lower
one; between two players on the same level, the one who reached it sooner ranks higher. Score is not ranked:
two runs rarely end on the same score, so a time beside it would never decide anything, while the same level is
common and the time tells those players apart.

A run never finishes (a loss ends it), so a run is ranked by the furthest level it reached, at the time it
reached it. A player's place on the board is their best run.

## 2. The run clock

A run carries a clock of play time, `IRunClock` (plain C#, `Game/Run/`):

- **It runs while the board is live**: navigation on `Game` and no pause (`PauseService.IsAnyPaused` false),
  in game time (`Time.deltaTime`). So it stops in the settings menu, the level-up popup and card choice, a card
  reveal, the level transition and the cinematics. Those are the same for every player or are not play, and
  stopping there means nobody is rushed through reading a card.
- **A retry keeps the clock.** The time spent on the attempt that failed stays on it, so a retry is allowed
  but costs time. This is what keeps unlimited retries fair: the board still rewards the run that needed none.
  Restart level, from the settings menu, keeps it the same way.
- **The game-over screen and an ad don't count**: navigation is off `Game` there, and an ad's length is not
  the player's doing.
- **It starts at zero** on a fresh run (`IRunResettable`, at the `Counters` stage).

### Saved with the run

`RunSnapshot` holds `RunSeconds`, the clock as the saved level began, and `Clocked`, whether the run's time is
known from its start. A save from before the clock has neither (`JsonUtility` reads them as 0 and false), and
`CurrentVersion` stays 1 so that save still resumes; a run resumed from it is unranked (`IRunClock.Ranked`
false), stays so through its later saves, and submits nothing.

Closing the app mid-level must not erase a bad attempt's time, which a resume from the level's start would.
So each second of play the clock is also written, tagged with the run's seed, to its own `PlayerPrefs` key
(`IRunClockStore`), which goes to disk when the app loses focus, before the OS can kill it; a resume of the same
run takes the larger of that and the snapshot's. Restart level, in the same launch, takes the clock as it
stands. A crash loses at most the attempt's time since the app last lost focus; that is rare and not worth
more.

## 3. Where the scores live: Google Play Games Services

The game has no server, and doesn't get one. **Google Play Games Services leaderboards** keep the scores,
rank them, and keep each player's best: free, hosted by Google, with players signed in automatically on
Android (Play Games v2). The game already uses Google's ads (AdMob), so it is the same account and console.
Apple's Game Center would do the same on iOS behind the same seam, if the game goes there.

A Play Games leaderboard ranks one whole number per player, higher better. Both values go into it
(`LeaderboardEntry`, plain C#, with `Pack`/`Unpack`):

```
value = level × 100 000 000 + (99 999 999 − tenths of a second on the clock)
```

A level always outweighs any time; on the same level, a shorter time is a larger number. The time is clamped
at 99 999 999 tenths (about 115 days of play). Google's own leaderboard screen would show the packed number,
which means nothing to a player, so the game never opens it: it reads the scores and shows them on its own
screen (§5), unpacked as "Level 14 · 12:31".

The board is set up in the Play Console as numeric, larger is better, with tamper protection on and limits that
reject impossible values (a level below 2, a time shorter than the level's fastest possible clear). Scores are
sent by the client, as on every board without a server; the console lets the owner remove a cheater's scores.

### The seam

`ILeaderboardService` (the shared package), like `IAdService`, registered in the app scope so the launch
screen reads the same service the game sends to. It has `SubmitAsync(board, value)`, `SignedIn` with
`SignedInChanged`, `SignInAsync()` and `LoadAsync(board, span, count)`, which returns a `LeaderboardPage`: the top rows (rank,
player name, value, whether it's the player) and the player's own row wherever they stand, or why there are
none (signed out, no connection, no board). Behind it:

- `PlayGamesLeaderboardService` (the package's `Shared.Leaderboards.PlayGames`) on an Android device when the build's board has an id (the Play Games plugin
  for Unity v2.3.0, the unity-shared package `com.google.play.games`; its Setup window writes its settings asset
  to `Assets/GooglePlayGames/Resources/`).
- `NoLeaderboardService` in the Editor, in a run that plays itself (`PlaysItself()`, the autoplay) and in a
  build whose board has no id: it submits nothing and, in the Editor and builds with checks, serves a fixed
  page of rows (`LeaderboardSample`), so the screen can be seen and tested without a device.

`ILeaderboardSettings` (read-only interface on the package's `LeaderboardSettings` asset, per the configuration rule) holds
the leaderboard ids: the live board, and a test board for builds with cheats (`UNITY_ENABLE_CHECKS` or
`CHEATS_IN_RELEASE`). A cheat build submits only to the test board, so the whole path can be tried on a
device without a cheat run ever reaching the live board.

### When a run submits

As each level from 2 on begins (`LevelTransitionCompletedMessage`), the run submits its level and the clock at
that moment. Play Games keeps only a player's best, so submitting every level costs nothing and an abandoned
run still counts. A submission that fails (offline, not signed in) is kept as the best unsent value in
`PlayerPrefs` and sent again at the next launch or sign-in; it is a queue for Google's copy, not a record of
our own (the player's best stays Google's to hold, as `RunMeta` stays the device's).

## 4. Signing in

Play Games v2 signs the player in at launch without a prompt when they have a Play Games profile. When it
doesn't (no profile, or the player declined), the game plays exactly the same; the scoreboard screen says
the board needs Play Games and offers a sign-in button (`SignInAsync`, Play Games' manual sign-in). Nothing
else in the game waits for or asks about sign-in.

## 5. The scoreboard balloon and screen

**A fourth launch balloon, Scoreboard**, beside Play/Continue, Start over and Settings, drawn and built as
they are (`LaunchBalloonView`, `Editor/LaunchBalloonsBuilder`), its ribbon reading "scores"
(`launch.scoreboard`). `LaunchBalloonsTests` keeps every pair 12 canvas units apart at five screen shapes, and
three stacked already have next to no room up and down on a 3:4 tablet, so four can't stack. Scoreboard and
Settings share the top row side by side instead: balloons of one rank stand in a row, each in its column's share
of the width, its body clear of the screen's edge and its shadow clear of its neighbour's half, its ribbon
streaming within that half.

Under it hang **three more ribbons on the same knot**, gold, silver and bronze, each with its cup and the name of
the world's first, second and third this week (`LaunchTopScoresController`). They show once the board has been
read, and not at all while it can't be. On a tablet with a run saved the big balloon drifts beside them, as there
is no height to stack it under them.

Its press opens **the scoreboard screen** over the launch screen, built in the game-over screen's theme
(`Editor/UiTheme`) like the settings menu:

- A title plaque, "Scoreboard", and three tabs: **Today**, **This week**, **All time** (Play Games' own time
  spans, so nothing is counted by us).
- A list of rows: rank, the player's Play Games name, level and time. The player's own row is marked, and when
  they are off the top of the list it is pinned under it with their rank.
- One state line in place of the list where needed: loading, no connection, not signed in (with the sign-in
  button), no board here, or no scores yet.
- Done, and a tap on the dim, close it.

Logic and view split as the menus are: `ScoreboardView` (MonoBehaviour, shows rows and reports tab, sign-in
and close presses) and `Scoreboard` (plain C#) which loads a tab's page through `ILeaderboardService`, unpacks it
with `LeaderboardEntry` and hands the view rows to show. Every label carries a `LocalizedText`; the new keys
(`launch.scoreboard`, `scoreboard.*`) go into all the language tables, which the localization tests enforce.
Times are written as numbers, `m:ss` or `h:mm:ss`, the same in every language.

## 6. Country boards

Play Games reads a board only as Public or Social (friends), by day, week or all time; it has no country filter.
So each country gets a board of its own, and a run sends to the global board and to its country's.

**Which countries.** A game has at most 70 leaderboards, and the live and test boards take two, so up to 68
countries; a player from a country without a board sees only the global tab. The first list covers the
countries whose players read the game's languages, without China, which has no Play Store:

| Language | Countries |
|---|---|
| English | US, GB, CA, AU, IE, NZ, IN, PH, ZA, NG |
| Spanish | ES, MX, AR, CO, CL, PE |
| Portuguese | BR, PT |
| French, German, Italian, Dutch | FR, BE, CH, DE, AT, IT, NL |
| Polish, Russian, Turkish, Finnish | PL, RU, UA, TR, FI |
| Indonesian, Vietnamese | ID, VN |
| Japanese, Korean, Chinese | JP, KR, TW, HK |

**The player's country** is the phone's: the SIM's country, else the mobile network's, else the region of the
phone's locale, read once at launch through Android's `TelephonyManager` (`CountryOf`, plain C#, takes the
three as inputs so it is tested without a device). A phone with none of them (a tablet on Wi-Fi with a locale
without a region) has no country tab. It is the phone's to say: a player who changes their region joins that
country's board.

**Sending.** `LeaderboardSubmitter` sends each value to the global board and, when the player's country has
one, to the country's. The unsent store keeps the best unsent value per board, so a failure on one doesn't
hold back the other. A build with cheats sends both to the test board, so its country tab can be tried on a
device without a cheat run reaching a live country board.

**The screen.** Over the three time tabs, a row of two board tabs: **World**, then the player's country, shown
as its flag with the country's code beside it. World is chosen to start with; the country tab shows only when
the player's country has a board. Each board tab keeps the time tab chosen. The rows, the player's own row and
the state lines are as on the global board.

**Flags** are sprites, one per listed country (`Assets/Sprites/UI/Flags/<cc>.png`), from flag-icons (MIT
licence, by Panayiotis Lipiridis), made by `Tools/art/make_flags.py`: each flag's SVG (kept in
`Tools/art/flags/source/`) rendered to a small rounded PNG, with the licence beside them. Adding a country is a
row in `LeaderboardSettings` (its code, its board id), its SVG beside the others, a rerun of the tool and of
Build Balloons.

**Settings.** `ILeaderboardSettings.TryGetCountryBoard(country, out id)`, from a list of country code and board
id pairs on the asset. A country with an empty id has no board, except in a build with cheats, which sends
every country's scores to the test board.

**Making 36 boards.** Creating each by hand in the Play Console is slow and easy to get wrong. The Play Games
Services publishing API (`gamesConfiguration`'s `leaderboardConfigurations.insert`) creates them from a script,
with the global board's type, order and limits; the leaderboards package's `Tools~/create_country_boards.py`
makes the missing ones and writes their ids into `LeaderboardSettings.asset`. The owner runs it with their own Google
sign-in: it needs their Play Console access, which nothing in the repo holds.

## 7. What the owner does

These steps are the owner's; nothing in them can be done from code:

1. In the Play Console, set up Play Games Services for the game and link the app.
2. Create the OAuth credentials with the SHA-1 of the upload key and of Play App Signing's key.
3. Create the two leaderboards (live and test) as in §3, and put their ids in
   `Assets/Configuration/LeaderboardSettings.asset` (already on the `AppLifetimeScope` prefab). Until the
   build's board has an id, the build has no online leaderboard. Then make the country boards with
   `python Library/PackageCache/com.sharedkit.leaderboards@*/Tools~/create_country_boards.py <application id>
   --asset Assets/Configuration/LeaderboardSettings.asset` (its header says how to get the access token), which
   writes their ids into the same asset.
4. In the Editor, **Window > Google Play Games > Setup > Android setup**, with the resources XML the Play
   Console gives under the leaderboards (Get resources). It writes
   `Assets/Plugins/Android/GooglePlayGamesManifest.androidlib`, which carries the app id Play Games v2 needs;
   until then each Android build ends with the plugin's "Google Play Games not configured!" warning.
5. Let the External Dependency Manager resolve the Android dependencies (**Assets > External Dependency Manager
   > Android Resolver > Resolve**): Play Games' `play-services-games-v2` beside Google Mobile Ads'. Its
   auto-resolution and the prompt before it are off, as its prompt opened during a build hangs the Editor. The
   resolver copies its per-machine preferences back over `ProjectSettings/GvhProjectSettings.xml`, so
   `Editor/AndroidResolverManual` turns both off on every script reload and before every build. Resolve by hand
   whenever a package's Android dependencies change, and commit the gradle templates and `AndroidResolverDependencies.xml` it writes.
   The resolver is the `com.unity.external-dependency-manager` package Google Mobile Ads brings; keep no second
   copy in `Assets` (Unity's own Mobile Dependency Resolver import is one): an older copy asks whether to enable
   auto-resolution in the middle of a build, whatever the settings say, and the build hangs on it. Beside another
   copy the package stands aside: it adds `UNITY_EDM_DISABLED` to the platform's scripting defines and records the
   choice in `ProjectSettings/ExternalDependencyManagerSettings.json`. With the other copy gone that define keeps the
   package's own editor code from compiling, so take it out of the Android defines (Player Settings) by hand.
6. Add the testers' accounts, and publish the game services configuration once the board is ready.
7. Update the store listing's Data safety form: the player's Play Games name and their best level and time are
   shown to other players.

## 8. Steps

1. **Run clock**: `IRunClock`, its pauses, retry and restart keeping it, the snapshot's `RunSeconds` and
   `Clocked`, the pause-time write and resume. EditMode tests for each.
2. **The ranked value**: `LeaderboardEntry` pack and unpack, its clamp and ordering, with tests; the
   submission policy (from level 2, unsent best kept and resent, cheat builds to the test board, autoplay
   never) against `NoLeaderboardService`, with tests.
3. **Play Games**: the plugin, `PlayGamesLeaderboardService`, `LeaderboardSettings`, sign-in at launch, and a
   kept score sent again at sign-in. Its Gradle dependencies have to resolve beside Google Mobile Ads' (§7).
4. **The balloon and the screen**: the fourth balloon and its fit, the scoreboard screen and its builder, the
   localized keys, the READMEs (`Game/README.md`, `Game/Run/README.md`, the Localization README).
5. **On a device**: the owner's Play Console setup (§7), then a checked build on the internal test track
   submits to the test board and shows it. The look of the balloon and the screen is the owner's call.
6. **Country boards** (§6): `CountryOf` and its Android read, the settings' country list, sending to both
   boards with the unsent store per board, the board tabs with the flag, the flags tool and sprites, the keys
   (`scoreboard.world`) in every table, and the board-making script; tests for each.
