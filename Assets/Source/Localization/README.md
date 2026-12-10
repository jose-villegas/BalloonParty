# Localization

The game's text in English, Spanish and Chinese (Simplified). Every string a player sees comes from a string
table, one plain-text file per language; the player picks a language in the settings menu or leaves it on Auto,
which follows the device. The design and its reasons are in `Plans/PLAN-Localization.md`.

## Where the text lives

The tables are `Assets/Configuration/Localization/en.txt`, `es.txt` and `zh-Hans.txt`, held by the
`LocalizationSettings` asset (`Configuration/Localization/`, read as `ILocalizationSettings`) with the Chinese
font. A line is `key = value`:

```
# a comment
gameover.level = Level {0}
gameover.points.one = {0:N0} point
gameover.points.other = {0:N0} points
headsup.Ricochet = x{0} <i>ricochet</i>
```

- A value is a `string.Format` template: each language puts `{0}` where its grammar wants it (`Nivel {0}`,
  `第{0}关`). Numbers follow the device's number format (`{0:N0}`).
- `\n` in a value is a line break; rich text (`<i>`) is part of the wording.
- A counted key has `.one` and `.other` forms. English and Spanish read `.one` for exactly 1, Chinese always
  `.other`; a table may give the plain key alone for every count, and a lone `.other` is read for 1 too.
- Keys are dotted and named by screen (`settings.music`, `levelup.stat.time`). Some are built from ids the game
  already has, so a new id only needs table lines: `card.<UpgradeKind>.title` / `.description`,
  `headsup.<HeadsUpStyleId>` (and `.detail`), `color.<palette id>`, `quality.<GraphicsQuality>`,
  `language.<Language>`.

To add a string: add the key to all three tables, then name it in `LocalizationKeys` (text the code writes) or on
the label's `LocalizedText` (a fixed label). The EditMode tests fail until all three tables have it.

## Contents

| File | What it does |
|---|---|
| `Language`, `LanguageChoice` | The three languages, and the player's choice: `Auto` or one of them |
| `DeviceLanguage` | Which language the device gives (`Application.systemLanguage`: Spanish is Spanish, any Chinese is Simplified Chinese, the rest English), and what a choice comes to on it |
| `StringTable` | One parsed table. Reports keys given twice and lines with no key, for the tests |
| `StringTables` | Parses the three tables `ILocalizationSettings` holds |
| `PluralRules` | Which plural form a count takes in each language |
| `ILocalizer` / `Localizer` | The tables and the current language (`Language`, reactive). `Get`, `Format` and `Plural` look a key up in the current language, then in English, which is logged once as a warning; a key in no table is logged once as an error and written as the key itself. `TryGet` looks up quietly, for a word that may have no entry |
| `LocalizationKeys` | The keys the code and the menu builders write from, and the helpers that build keys from ids |
| `ILanguageSelection` / `LanguageSelection` | The player's choice (Model). Reads the kept choice when the app starts and lays it on the localizer before any text is written; `Choose` switches at once and keeps it, `Save` flushes it. The settings menu (`Game/SettingsMenu`) drives it |
| `ILanguageStore` / `PlayerPrefsLanguageStore` | Keeps the choice between launches, in `PlayerPrefs` under `Language`, by name |
| `CjkFontFallback` | Makes a dynamic TMP font asset from the Chinese font when the app starts and appends it to TMP's global fallback list, so every font in the game draws Chinese through it; restores the list when disposed. When the language is Chinese it renders every Chinese character of the table into the atlas at once, so the first line written has no hitch, and logs any character the font lacks |
| `LocalizerHost` | The app's localizer, for the fixed labels: they sit in prefabs and scenes no scope injects |
| `LocalizationRegistration` | `RegisterLocalization`, called from `AppLifetimeScope`: registers all of the above, and once the container is built lays the kept choice on, installs the font fallback and fills `LocalizerHost` |
| `View/LocalizedText` | On a fixed label beside its TMP text: writes its key's text when enabled and again on every language change. An empty key leaves the text alone, for a label in a prefab whose instances set their key as an override (the popup title, the level-up stat names). Out of play the authored English shows |

## Text the code writes

Views and controllers take `ILocalizer` by injection and write from it: the game-over lines (`GameOverScreen`),
the tooltip (`LevelUpPopUp`, `TooltipBanner`), the cards (`Shared/UpgradeCardText`, `CardRevealView`), the
heads-ups (`HeadsUpLayer`), the launch ribbons (`LaunchChoiceController`) and the settings captions
(`SettingsMenuView`). What can be on screen while the language changes is written again on the change; the
heads-up layer drops its cached lines.

## Fonts

Patrick Hand covers Spanish; Rounds Black, the menus' face, has no accented letters, so those fall back to TMP's
default (Liberation Sans). Chinese is ZCOOL KuaiLe (`Assets/Fonts/ZCOOLKuaiLe-Regular.ttf`, SIL Open Font
License 1.1, its licence beside it), which covers GB2312 and Chinese punctuation; the atlas size, padding and
sampling size are on `LocalizationSettings`. A test checks every Chinese character in the tables against the font
file.

## Tests

`Tests/EditMode/Localization/`: table parsing, lookup and fallback, plurals per language, the device mapping and
the kept choice; and the shipped tables (`ShippedStringTablesTests`): every key in all three, the plural forms
each language reads, the English placeholders in every translation, every key the code, the builders and the
scenes' and prefabs' labels name, every progress colour's name, and the Chinese font's coverage.
