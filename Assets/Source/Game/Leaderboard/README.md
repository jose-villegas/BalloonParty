# Leaderboard

Sends each run's place to an online leaderboard (`Plans/PLAN-Leaderboards.md`). One board ranks **the level a
run reached, and how fast it got there**: a higher level always ranks above a lower one, and on the same level the
shorter time on the run clock (`Run/IRunClock`) ranks higher. The scores are kept by the leaderboard service, not
by the game: there is no server of our own. The launch screen's Scoreboard balloon shows the board.

Each listed country also has a board of its own (Play Games can't split one board by country). A player whose
phone is in a listed country sends each score to the world's board and to the country's, and the scoreboard has a
tab with the country's flag beside World.

The plugin is patched in one place: its post-build hook (`GPGSPostBuild`) logs a warning in place of the plugin's
modal "Google Play Games not configured!" dialog after every Android build, which would stop each build until
dismissed while the game has no Play Console resources to set up. Updating the plugin brings the dialog back.

The service, the boards and the player's country, the pages and the scores waiting to be sent come from the
shared package `com.sharedkit.leaderboards` (namespace `Shared.Leaderboards`; its README describes each). What is
BalloonParty's own is here: what a score is, when a run sends one, which board a build sends to, and the
scoreboard screen.

## Contents

| File | What it does |
|---|---|
| `LeaderboardEntry` | A run's place as the one whole number a leaderboard ranks, higher better: `level × 100 000 000 + (99 999 999 − tenths of a second on the clock)`. `Reached(level, seconds)` cuts the time to the tenth below and clamps it at 99 999 999 tenths (about 115 days of play); `Pack` and `Unpack` go between the two. A level always outweighs any time |
| `LeaderboardSample` | The made-up page the Editor and a build with checks or cheats (`CHEATS_IN_RELEASE`) show where there is no leaderboard, the same every time: fewer players the shorter the span, a country's fewer than the world's, the player 23rd. So the scoreboard can be seen and tried without a device |
| `Scoreboard` | Plain C#, the scoreboard screen over the package's `LeaderboardBrowser`, which chooses and loads the page and says what to show. It opens on the board and the tab last shown (World and All time the first time; the country's board tab shows only when `LeaderboardTargets` has one), shows a loading line while that tab's page of `RowCount` (8) rows comes, and gives the view each row written out: rank, name, and `scoreboard.reached`, the level with the time as numbers (`Clock`: `m:ss`, past an hour `h:mm:ss`, cut to the second). The player's own row is marked, and pinned under the list when they stand below it. A page that didn't load shows one line in the list's place: signed out, with the sign-in button (a sign-in that succeeds loads the tab again), no connection (also when loading throws), no board here, or no scores yet. The tab loads again when a score the `LeaderboardSubmitter` sends reaches the board shown. Only the answer to the tab last asked for is shown, and none once the screen is closed; a language change writes what it shows again without loading |
| `IScoreboardView` / `ScoreboardView` / `ScoreboardRowView` | The scoreboard screen on the launch canvas: board tabs (World, and the country's with its flag, found among `_flags` by its code, beside the code) and time tabs whose chosen looks it shows, the list of rows and the pinned row, the line with the sign-in button in the list's place, and Done and the dim to close it. It floats in and away (`UI/PopupFloat`). It reports a board (`ChooseBoard`, the package's `LeaderboardRegion` as a number), a tab (`ChooseTab`, the span as a number), Sign in and Close. Built by `Editor/ScoreboardBuilder`, opened by `LaunchScoreboardController` (see `Game/README.md`) |
| `LeaderboardRegistration` | Registers the leaderboard in `AppLifetimeScope`, as the launch screen reads the board too: the boards this build sends to (`LeaderboardTargets`, the `Test` board with cheats, `UNITY_ENABLE_CHECKS` or `CHEATS_IN_RELEASE`, `Live` otherwise, and the country's beside the world's), the service (`PlayGamesLeaderboards.CreateOr`: Play Games on an Android device when the build's board has an id in the `LeaderboardSettings` asset on the scope prefab and the run doesn't play itself, so an Android build made before the owner's Play Console setup never starts Play Games; `NoLeaderboardService` everywhere else, with `LeaderboardSample` in the Editor and a build with checks or cheats), and the package's `LeaderboardSubmitter` over scores waiting under the `LeaderboardUnsent` key. The package logs through `Log` |
| `LevelReachedSubmitter` | Plain C# (`IStartable`), game scope. As each level from the second on begins (`LevelTransitionCompletedMessage`), it hands the level and the run clock then to the app scope's `LeaderboardSubmitter`, which sends it to each board and keeps the best one not yet sent until it goes. As the run starts it has the submitter send a score kept while the player was signed in but offline (`SendKept`). Sending every level costs nothing, as the service keeps the best, and a run never finished still counts. Nothing is sent for level 1, for a run resumed from a save written before the clock (`IRunClock.Ranked` false), or for a level begun after the loss. Not registered in a run that plays itself (the autoplay), so the bots never rank |
