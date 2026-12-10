@page plan_localization Localization

# Localization

> Plan for showing the game's text in English, Spanish and Chinese (Simplified): where the text lives, how a
> language is chosen and kept, how text built from parts is worded, and which fonts draw it.

**Status:** built on 2026-12-10, awaiting the owner's in-editor and on-device look (§9). The code lives in
`Assets/Source/Localization/` (see its README).

## 1. What the game writes

Every string a player can see, found by surveying scenes, prefabs, configuration assets and code, and what
writes it:

| Where | Text | Written by |
|---|---|---|
| Launch screen ribbons | play, continue, start over, settings | `LaunchChoiceController` (`launch.*`) |
| Settings menu (launch and game) | Settings, Sound effects, Music, Graphics (Auto: …), Language (Auto: …), Auto/Low/Medium/High, English/Español/中文, Done, Restart, Quit | `LocalizedText` labels in `Launcher.unity` and `GameCanvas.prefab`; the two captions by `SettingsMenuView` |
| Game over | Game Over, Level {0}, {0:N0} points, best: level {0}, {1:N0} points, Retry level {0}, Start over, Boost, AD | `GameOverScreen` for the lines with numbers; `LocalizedText` labels in `GameOver.prefab` |
| Level up | Level up!, Continue, Deflects:/Shields:/Shots:/Time:/Bounces: | `LocalizedText` in `Popup.prefab` and `StatEntry.prefab`, keyed by overrides in `LevelUp.prefab` |
| Tooltip | Level {0}, Level {0}: {1}, Bonus: {0} | `LevelUpPopUp` and `TooltipBanner` |
| Cards | seven titles and descriptions (Extra Pen … Party Favors), Capped, the Bonus ribbon | `UpgradeCardText`, `UpgradeCardView`, `CardRevealView` |
| Heads-ups | ready, +n bounce, -1 bounce, xn ricochet (+n bounce under it), xn!, tap!, pierce!, xn shattered!, -1, {colour} done, any colour!, snipe! | `HeadsUpLayer` (`headsup.*`) |
| Colour names | Green, Red, Blue, Purple, in "{colour} done" | `HeadsUpLayer` (`color.*`) |

Not text to translate: the "Balloon Party!" logo (the brand, drawn letter by letter in colours), numbers and
times, the `x` of the night bonus and streak notices, the game-over `?` mark, the telemetry placeholder `--`,
log lines and the cheat console (which compiles out of release builds). Item and gift balloon names are not
shown as text anywhere, and the game has no tutorial or lesson text, so neither has strings.

## 2. Approach: a string-table service of the game's own

`com.unity.localization` is not installed. It would bring Addressables and string tables authored as assets in
the Editor's own windows, so nothing about it can be built or checked outside the Editor, and its smart strings
and locale selectors are more than three languages need. The game instead keeps a small service:

- **Tables** are plain text, one file per language under `Assets/Configuration/Localization/`: `en.txt`,
  `es.txt`, `zh-Hans.txt`. A line is `key = value`; `#` starts a comment; `\n` in a value is a line break. A
  table is easy to diff, review and hand to a translator, and an EditMode test reads all three.
- **`LocalizationSettings`** (a configuration asset, read as `ILocalizationSettings`) holds the three tables and
  the CJK font.
- **`Localizer`** (`ILocalizer`) holds the tables and the current language, and looks up and formats keys.
- **`LanguageSelection`** (`ILanguageSelection`) holds the player's choice, Auto or a language, and keeps it.

Everything is registered in `AppLifetimeScope`, since the launch screen and the game both write text.

## 3. Choosing the language

The choice is `Auto` (follow the device) or one of the three languages, like the graphics quality's choice.
Auto reads `Application.systemLanguage`: Spanish is Spanish, any Chinese is Simplified Chinese, and every other
language is English. The settings menu has a Language well under Graphics: its caption says what Auto gives
("Language (Auto: Español)"), Auto across the well, and a button per language under it, each named in its own
language (English, Español, 中文), so a player who can't read the current language still finds theirs. A press
switches at once; closing the menu keeps the choice in `PlayerPrefs` (`Language`, by name, as the graphics
choice is kept).

## 4. Keys

Keys are dotted, lower case, by screen: `settings.music`, `gameover.retry`, `levelup.stat.deflects`. Code that
picks text by key names it from `LocalizationKeys`. Some keys are built from an id the game already has, so a
new id needs only table lines:

- a card's title and description: `card.<UpgradeKind>.title` and `.description` (`card.BallCap.title`);
- a heads-up's line: `headsup.<HeadsUpStyleId>` (`headsup.Ricochet`), and `.detail` for its second line;
- a colour's name: `color.<palette id>` (`color.Green`).

A card's title in `RunConfig` stays as its identity (the run save records cards by it) and as the English
source; the screens write the table's.

## 5. Text built from parts

A value is a `string.Format` template, so each language puts the numbers where its grammar wants them:
`Level {0}`, `Nivel {0}`, `第{0}关`. Numbers inside the text follow the device's number format, as the HUD
counters already do (`{0:N0}`); heads-ups write plain integers.

Plurals: a key can have forms `key.one` and `key.other` in place of `key`. `Localizer.Plural(key, count)` picks
one by the language's rule (English and Spanish: one for 1, other otherwise; Chinese has no plural, so always
other) and formats it with the count; a table that has only `key` uses it for every count. English keeps its
game-shorthand "+2 bounce", Spanish writes "+2 rebotes".

A heads-up's look stays in `HeadsUpSettings`: its colour, size, and the detail line's smaller size and blue,
which wrap the table's detail text. Italics that stress a word are part of the wording and sit in the table
(`x{0} <i>shattered!</i>`).

## 6. When a key is missing

`Get` looks in the current language's table, then English's. A key found only in English is written in English
and logged once as a warning (`Log.Warn("Localization", …)`), so an untranslated line shows in the console but
never as a blank. A key in no table is logged once as an error and written as the key itself, which is what a
tester sees on screen. The EditMode tests stop either reaching a build: every key is in all three tables, every
key the code names is in them, and so is every key the scenes and prefabs name.

## 7. Fonts

| Font | Used for | Latin | Spanish á é í ó ú ñ ¿ ¡ | Chinese |
|---|---|---|---|---|
| Patrick Hand SDF (dynamic) | heads-ups, tooltip, card ribbons, launch ribbons, the best line | yes | yes | no |
| Rounds Black SDF (static, 96 glyphs) | menus, buttons, HUD numbers, game-over titles | yes | **no** | no |
| Liberation Sans SDF | TMP's default, the last fallback | yes | yes | no |

Chinese comes from **ZCOOL KuaiLe** (`Assets/Fonts/ZCOOLKuaiLe-Regular.ttf`), a rounded, playful face that sits
with both of the game's: it covers all 6,763 characters of GB2312 and Chinese punctuation, and it is under the
SIL Open Font License 1.1 with no Reserved Font Name, which allows bundling it in the game (its licence ships
beside it). `CjkFontFallback` makes a dynamic TMP font asset from it when the app starts and puts it in TMP's
global fallback list, so every font in the game falls back to it for Chinese; when the language is Chinese it
renders the whole Chinese table's characters into the atlas at once, so the first Chinese line has no hitch,
and logs any character the font lacks. An EditMode test checks every character of `zh-Hans.txt` against the
font file.

Rounds Black has no accented letters, so in Spanish those letters in menu text fall back to Liberation Sans:
readable, but thinner than the letters around them. A Rounds Black licence with Latin Extended, or another
rounded heavy face with it, would fix that; it is the owner's call (§9).

## 8. How text gets on screen

- **Fixed labels** in scenes and prefabs carry a `LocalizedText` next to their TMP text, with a key. It writes
  the key's text when enabled and again when the language changes. A label nested from another prefab (the
  level-up stat lines, the popup title) sets its key as a prefab override, as it set its text before. The
  builders that make these screens (`SettingsMenuBuilder`, `GameOverLayoutBuilder`) add the component, so a
  rebuild keeps it.
- **Text the code writes** takes it from `ILocalizer` (injected): the game-over lines, the tooltip, the cards,
  the heads-ups, the launch ribbons, the settings captions. Text that can be on screen while the language
  changes (the settings captions, the launch ribbons) is written again on the change; the heads-up layer drops
  its cached lines.
- `LocalizedText` finds the localizer through `LocalizerHost`, which `AppLifetimeScope` fills when it builds:
  these labels sit in many prefabs and scenes that no scope injects, and the language is app-wide state, as
  navigation is.

## 9. Needs a look in the Editor or on a device

`dotnet build` can't render text or run the game. These need eyes:

1. Chinese on every screen, in both fonts' places: that ZCOOL KuaiLe's size and baseline sit well beside Patrick
   Hand and Rounds Black, and in the pencil write-on and the cloth ribbons.
2. Spanish accents in Rounds Black text (§7): whether the Liberation Sans letters are acceptable for now.
3. Longer Spanish lines: "Empezar de nuevo", "Reintentar nivel 12", the card descriptions on their ribbons.
4. The Language well added to both settings menus: its layout in the card, and that the card still fits small
   screens.
5. That the device language picks the language on a fresh install, and a chosen language survives a restart.
