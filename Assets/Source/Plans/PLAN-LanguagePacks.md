@page plan_language_packs Language packs

# Language packs

> Plan for loading a language only when the player picks it: its strings and the script fonts it needs come as
> one pack, loaded without blocking the game and shown by a download overlay. The packs stay in the app for now;
> the loader is the seam a download from a server slots into later.

**Status:** proposed on 2026-12-12, awaiting the owner's go-ahead.

## 1. Today

Every table (`Assets/Configuration/Localization/<code>.txt`, 65 KB for 19 languages) and every script font
(`Assets/Fonts/Scripts/`, 573 KB for seven subsets) is referenced directly by `LocalizationSettings`, so all of
them load with the app scope. `LanguageSet.Load` parses every table at startup, and `ScriptFontFallback.Install`
makes a dynamic TMP font from every script font and draws every language's name into it, for the language list.
A switch is synchronous: `LanguageSelection.Choose` sets `Localizer.Language` and every label rewrites in the
same frame.

## 2. What stays in the app, and what becomes a pack

| In the app | In each language's pack |
|---|---|
| English, the source: its whole table | The table's strings (`key = value` lines) |
| Every language's header: `@code`, `@name`, `@matches`, `@plural`, `@fonts`, `@inherits` | The script fonts its `@fonts` name that no other loaded language has loaded |
| A names font for each script: only the glyphs of the languages' names | |

The headers are all that Auto's locale matching and the language list need, so the list still shows every
language in its own words and nothing else is loaded until a row is picked. The language list draws 日本語,
한국어, 简体中文 and 繁體中文 from the names fonts. Each is a few kilobytes and holds only its script's
characters from the `@name` lines; `Tools/fonts/subset_fonts.py` cuts them beside the packs' subsets. A language
that inherits (`es-419` from `es`) loads its parent's pack with its own.

## 3. Loading

- `ILanguagePackSource.LoadAsync(code, progress, cancellation)` returns a pack: its parsed table and its fonts.
  The first source reads them from the app (`Resources.LoadAsync`, as `UI/CardReveal/PopSheetLoader` loads its
  sheets). A later source downloads a pack from a server into `Application.persistentDataPath` and reads it
  from there, behind the same interface; nothing above it changes.
- `LanguageSelection.Choose` becomes `async UniTask`: it loads the pack, installs its fonts
  (`ScriptFontFallback`), then sets `Localizer.Language`. The labels go on showing the old language until the
  new one is whole, so no frame mixes the two.
- The language a player leaves is released once the new one is in: its fonts are destroyed and its table
  dropped. English is never released, since every other table falls back to it.
- **Failure.** A pack that doesn't load leaves the language as it was; the overlay says so and offers to try
  again. The kept choice is only written once the switch is done.
- **Startup.** The kept language's pack loads during the studio intro. If it isn't in by the time the launch
  screen shows, the overlay shows over it until it is. A kept language whose pack can't load reads English and
  the overlay says so.

## 4. The download overlay

A screen of its own, reused for anything the game downloads later:

- **Model:** `Downloads`, the loads in flight, each with what it is for (the language's own name) and its
  progress, 0 to 1, or unknown.
- **View:** `DownloadOverlayView`, built in the game-over screen's theme by an Editor builder: the theme's dim
  over everything, which blocks taps, and a card with "Downloading" over the language's name (in its names
  font), a progress bar in the theme's blue, and Cancel. On a failure the card says the download failed, with
  Try again and Cancel.
- It shows only when a load has run longer than a short wait (about 0.3 s). Today's packs load from the app in a
  frame or two, so the overlay would only flash; the wait keeps it for loads a player would notice.

## 5. Phases

1. **Split.** Headers parsed up front; bodies parsed on demand; the names fonts; the language list draws from
   them. Still synchronous, so nothing else changes yet.
2. **Async switch.** `ILanguagePackSource` with the in-app source, `Choose` and startup awaiting it, release of
   the language left behind, failure keeping the old language.
3. **Overlay.** `Downloads`, `DownloadOverlayView` and its builder, wired to the switch and startup.

A server source is not in this plan: it needs a host, a pack format and a version check, and is its own plan.

## 6. Tests

- `ShippedStringTablesTests` reads each language's table and fonts through its pack, and checks that each names
  font draws every language name in its script.
- New: a switch keeps the old language until the pack is in; a pack that fails leaves the language as it was
  and the choice unwritten; a second pick while one loads wins and the first is dropped; the language left is
  released; English never is.
- `LaunchSettingsControllerTests` and `SettingsMenuFakes` await the pick.

## 7. Needs a look in the Editor or on a device

The overlay over the launch screen and over play; a slow pack (a test source that waits) to see the progress
bar, the failure card and Try again; the language list's names in their fonts.
