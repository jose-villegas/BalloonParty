# GameOver

The loss screen shown when a run ends. It sits *inside* the loss cinematic
(`Game/Cinematics/GameOverLossCinematic`), split like the level-up popup: a slow-mo push-in plays,
the screen shows over the held (pushed-in) frame, and on dismiss the camera pulls back — the run only
restarts once that pull-back ends.

## Contents

| File | What it does |
|---|---|
| `GameOverScreen` | `MonoBehaviour` view. Subscribes to `GameOverMessage` — on receipt, fills the level reached and its points (from the message) and the best run on one line, `_bestLabel` (`gameover.best`, the best level as `{level}` and the best score as `{points}`, from `IRunMeta`), all from the string tables (`ILocalizer`), then **awaits `GameOverPresentationGate`** before revealing itself via its `CanvasGroup` (the loss cinematic opens the gate once its push-in finishes). Hides again when navigation leaves `NavigationState.GameOver`. `OnRestartPressed` (wired to the Restart button) hides the screen and publishes `GameOverDismissedMessage` — it does **not** restart directly; the cinematic plays the pull-back and restarts at its end. The Retry button follows `IFailureOffers.Current`, the screen's only view of retry state: interactable while the run can retry, labelled "Free" (`gameover.free`) while it costs nothing. It stands beside the bonus retry in a box headed "Retry" (`gameover.retry`), so both read as ways to do the same thing, and what each costs is pinned across its top edge. The free retries left are a row of hearts, one per `FailureOffer.FreeRetries`, red (`_pinLeftColor`, the HUD hearts' red) while `FreeRetriesLeft` covers it and faded (`_pinUsedColor`) once used. The builder makes the first pin (`_retryPinFill` is its fill) and the screen copies it as a run needs more; the row hides when there's nothing to count. Once the free retries are used (`RetryNeedsAd`), the white ▶ AD pill (`_retryAdBadge`) is pinned there in place of the hearts and the label says "Retry". `OnRetryPressed` locks the whole screen and awaits `TryRetryAsync(deathLevel)`, which shows the ad when gated and stages the retry; then it dismisses the same way. A skipped ad unlocks the screen with the same offer. The optional bonus retry button ("Bonus", `gameover.bonus`, the AD pill pinned across its top edge) is shown only while `FailureOffer.CanBonusRetry`; without it the plain retry takes the whole row; `OnBonusRetryPressed` claims the retry the same way through `TryBonusRetryAsync(deathLevel)`, which plays the rewarded ad and stages the retry with a bonus card for that attempt. `OnQuitPressed` (wired to Quit) publishes `GameOverQuitMessage`, which `Game/GameOverQuitController` takes back to the launch screen; the screen hides as navigation leaves `GameOver`. Restart and Quit are ignored while a retry is being claimed, and each shown offer has its own cancellation, cancelled on dismiss, on leaving `GameOver` and on a new loss, so a late ad never stages a retry for a screen that's gone. On showing, `_panel` pops in (scale and fade, unscaled time, as the loss cinematic is slowed) and taps are ignored for `_inputGuardSeconds`, so a tap meant for the board can't dismiss it; the bonus retry then pulses now and then (the plain one while no bonus is on offer). Hiding kills both tweens |
| `GameOverLifetimeScope` | Child `LifetimeScope` on the screen root. Its one registration is `RegisterMetricLabels(this)` (see `UI/Telemetry/`), which binds any `MetricLabel` under the screen to `ILevelMetricsView` and no-ops when there are none. `GameOverScreen` itself is injected via `RegisterComponentInHierarchy<GameOverScreen>` in `GameLifetimeScope` |
| `Game/Run/GameOverPresentationGate` | DI singleton the screen awaits before showing; armed and opened by `GameOverLossCinematic`. Registered in `GameLifetimeScope` (`RegisterPresentation`) so the producer and screen share one instance. Implements `IReadyGate` for consistency, but injected by concrete type — the producer needs `Arm`/`Open`, and binding it as the interface would collide with the scope's `NavigationReadyGate(Game)` |

## Wiring requirements

- The screen root GameObject must stay **active** in the scene — visibility is driven by the
  `CanvasGroup` (alpha / interactable / blocksRaycasts), not `SetActive`. If it were disabled,
  `Start` would never run and `GameOverMessage` would never be subscribed.
- The three result labels are written whole from the string tables on every loss (`gameover.level`,
  `gameover.points` counted, `gameover.best`); their authored text is the English the Editor shows. The
  fixed labels (the title, the Retry heading, Bonus, Start over, Quit, AD) carry a `LocalizedText` (see `Localization/README.md`). The builder
  assigns the labels, gives the fixed ones their keys and wires the Restart link to
  `GameOverScreen.OnRestartPressed` and Quit's to `OnQuitPressed`.
- The Restart button dismisses (hides the screen + plays the restore) rather than restarting on the
  spot — expect a beat between the press and the fresh board while the camera pulls back.
- The panel's layout is built by **Tools > BalloonParty > Game Over > Rebuild Layout**
  (`Editor/GameOverLayoutBuilder`): a rounded card sized to its content by layout groups, so a longer label or
  a new tile grows the card instead of spilling out of it. Restyle through the builder, not by hand: running
  it again replaces hand edits. The theme's pieces (card, plaque, well, button layers, palettes, sizes) are
  `Editor/UiTheme`'s, shared with the launch screen's settings menu, so the two screens look alike. The prefab is a variant of `Prefabs/UI/Popup/Popup.prefab`; the builder
  removes the base popup's panel, re-creates its Restart button (which a variant can't move), turns the
  popup's glow into a dark dim and hides its rays.

## Motion

The screen floats up into its place and drifts away upward when dismissed (`UI/PopupFloat`, see `UI/README.md`).
The run goes on as soon as it is dismissed, so the restore plays behind it as it leaves; on its way out it takes
no taps. Taps on its buttons count only from `_inputGuardSeconds` after it shows, so one meant for the board can't
dismiss it.

## Theme

The screen uses the UI theme, "glossy balloon": every panel and button is a stack of soft layers, back to
front a drop shadow, a glow outline, a darker lip under the face, the gradient face, a sheen over its top
and the balloons' specular along its rim. The shapes come from `Tools/art/make_ui_shapes.py` (see
`Sprites/README.md`), drawn from distance fields so every edge softens evenly.

| Part | Look |
|---|---|
| Card | Blue gradient body whose dark edge is blurred, smearing into the board, mostly see-through so the board shows behind the loss (the layers behind it are hollow); the "Game Over" title on a vermilion plaque across its top edge. What's information or an action stays solid |
| Result | A cream well: the level in white outlined in blue, the points in blue, the best in pencil (white on the bare blue is too faint) |
| Retry | A cream well headed "Retry" holding both retries side by side, each with what it costs pinned across its top edge. "Free" is green, under its hearts (the play-AD pill once they are used, when it says "Retry"); "Bonus" is plum, under the play-AD pill, and pulses now and then, the one to press; with no bonus on offer the other pulses |
| Start Over | Red, shorter than the retries: it throws the run away. Shares the bottom row with Quit |
| Quit | Vermilion, beside Start Over: back to the launch screen, the lost run kept |

The light follows the time of day, as on the balloons. Each shape's specular is a `UI/TimeOfDaySpecular`,
which runs along the rim where it faces the scene light and takes a little of its colour; the faces take a
quarter of the light's tint through a `TimeOfDayTint` on the card. Text uses one TMP material per role
(title, number, button), kept in `Assets/Fonts/Materials/`.
- `_bonusRetryButton` is optional.

## Interactions

- **`GameOverMessage`** — published by `RunController.EndRun` (see `Game/Run/`); carries the final
  level/score. Populates the labels and starts the loss cinematic; the screen reveals once the
  cinematic opens `GameOverPresentationGate`. A run left on this screen (Quit, or the app closed) is
  continued from the launch screen as a retry of its level (`Game/Run/README.md`), not brought back here.
- **`GameOverDismissedMessage`** — published by the screen on Restart; `GameOverLossCinematic` plays
  the restore in response and restarts the run when it ends.
- **`IRunMeta`** — read for best level/score (the only cross-run persisted progression).
- **`RunController`** — `RestartRun` (invoked by the cinematic at the restore's end, not the button)
  clears the board and re-spawns a fresh run.
- **`Navigation`** — the screen self-hides when state leaves `GameOver`.
