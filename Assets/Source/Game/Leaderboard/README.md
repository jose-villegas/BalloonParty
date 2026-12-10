# Leaderboard

Sends each run's place to an online leaderboard (`Plans/PLAN-Leaderboards.md`). One board ranks **the level a
run reached, and how fast it got there**: a higher level always ranks above a lower one, and on the same level the
shorter time on the run clock (`Run/IRunClock`) ranks higher. The scores are kept by the leaderboard service, not
by the game: there is no server of our own.

## Contents

| File | What it does |
|---|---|
| `LeaderboardEntry` | A run's place as the one whole number a leaderboard ranks, higher better: `level × 100 000 000 + (99 999 999 − tenths of a second on the clock)`. `Reached(level, seconds)` cuts the time to the tenth below and clamps it at 99 999 999 tenths (about 115 days of play); `Pack` and `Unpack` go between the two. A level always outweighs any time |
| `ILeaderboardService` / `LeaderboardBoard` | The seam a leaderboard service plugs into: `SubmitAsync(board, value)`, true once the service has the score, false when it couldn't be sent (offline, not signed in). The service keeps each player's best. `LeaderboardBoard` is `Live`, the players' board, or `Test`, the board for builds with cheats. Registered in `AppLifetimeScope`, as the launch screen will read the board too |
| `NoLeaderboardService` | The service while there is none: a score goes nowhere and counts as sent. It is the only service for now; Google Play Games (step 3 of the plan) takes its place on an Android device |
| `IUnsentScoreStore` / `PlayerPrefsUnsentScoreStore` | The best score not yet sent, one `board:value` string in `PlayerPrefs` (`LeaderboardUnsent`), saved at once. A queue for the service's copy, not a record of the player's own |
| `LeaderboardSubmitter` | Plain C# (`IStartable`), game scope. As each level from the second on begins (`LevelTransitionCompletedMessage`), it sends the level and the run clock then. Sending every level costs nothing, as the service keeps the best, and a run never finished still counts. Nothing is sent for level 1, for a run resumed from a save written before the clock (`IRunClock.Ranked` false), or for a level begun after the loss. Each score is kept as the best unsent one before it goes (and when a better one is still waiting, that one goes instead), and let go once the service has it, unless a better one came in meanwhile; a score that can't be sent, or whose sending throws, goes again at the next launch (`Start`). A build with cheats (`UNITY_ENABLE_CHECKS` or `CHEATS_IN_RELEASE`) sends to the `Test` board. Not registered in a run that plays itself (the autoplay), so the bots never rank |
