# Localization

The game's text in nineteen languages. Every string a player sees comes from a string table, one plain-text file
per language; the player picks a language in the settings menu or leaves it on Auto, which follows the device.
The design and its reasons are in `Plans/PLAN-Localization.md`.

The machinery is the shared package `com.sharedkit.localization` (namespace `Shared.Localization`, from
`github.com/jose-villegas/unity-shared`, pinned by tag in `Packages/manifest.json`): the tables, the localizer, the
player's choice, the labels and the script fonts. This folder holds what is BalloonParty's own: the key catalogue,
the placeholder names, and the wiring into VContainer and UniRx. The tables, the fonts and `Tools/fonts` are the
game's too.

| Code | Language | Plural rule | Script fonts |
|---|---|---|---|
| `en` | English (the source) | one | |
| `es` | Español (España) | one | |
| `es-419` | Español (Latinoamérica), inherits `es` | one | |
| `pt-BR` | Português (Brasil) | zero-one | |
| `pt-PT` | Português (Portugal) | one | |
| `fr` | Français | zero-one | |
| `de` | Deutsch | one | |
| `it` | Italiano | one | |
| `nl` | Nederlands | one | |
| `pl` | Polski | polish | |
| `ru` | Русский | east-slavic | lxgw-bright |
| `tr` | Türkçe | one | |
| `fi` | Suomi | one | |
| `id` | Bahasa Indonesia | none | |
| `vi` | Tiếng Việt | none | |
| `ja` | 日本語 | none | lxgw-bright, rhr-jp |
| `zh-Hans` | 简体中文 | none | zcool-kuaile, lxgw-bright, rhr-sc |
| `zh-Hant` | 繁體中文 | none | lxgw-bright, rhr-tc |
| `ko` | 한국어 | none | jua, rhr-kr |

## Where the text lives

The tables are `Assets/Configuration/Localization/<code>.txt`, listed in the `LocalizationSettings` asset
(`Assets/Configuration/LocalizationSettings.asset`, the package's settings, read as `ILocalizationSettings`) with the
script fonts. The first table listed
is the source, English: it has every key, and every other table falls back to it. A table starts with a header
that says which language it is, then gives `key = value` lines:

```
@code = pt-BR
@name = Português (Brasil)
@matches = pt-BR
@plural = zero-one

# Game over
gameover.level = Nível {level}
gameover.points.one = {count:N0} ponto
gameover.points.other = {count:N0} pontos
headsup.ricochet = x{count} <i>ricochete</i>
```

| Header | Means |
|---|---|
| `@code` | The language's code, by BCP 47 (`fr`, `pt-BR`, `zh-Hant`). The player's choice is kept by it |
| `@name` | The language's name for itself, which the language list shows in its own script's font, so a player finds theirs in any language |
| `@matches` | The device locales it is picked for on Auto, space-separated (`pt pt-PT`; its code is always among them). A pattern matches a locale whose language is the pattern's and which has each of its other parts (script, region); the most specific match wins, the earlier table on a tie. `pt-BR` takes a Brazilian device and `pt` every other Portuguese one |
| `@plural` | Its plural rule: `none`, `one` (1), `zero-one` (0 and 1), `east-slavic` (one, few, many), `polish` (one, few, many) |
| `@fonts` | The script fonts it draws in, first first, by their ids in `LocalizationSettings` |
| `@inherits` | A table it takes every key it lacks from before the source, with no warning: Latin American Spanish gives only what differs from Spain's |

- A value is a template filled by name: `{level}`, `{count:N0}` (a .NET format after the colon). The names are
  `LocalizationArgs`: `count`, `level`, `points`, `card`, `colour`, `quality`, `language`. Each language puts a
  name where its grammar wants it (`第{level}关`); numbers are written in the language's culture (`1.234` in
  Spanish). `{{` and `}}` write a brace.
- A counted key has a form per category its language's rule reads: `.one` and `.other` in English, `.one`,
  `.few` and `.many` in Russian and Polish (and `.other`, which no whole number reaches but costs nothing). A
  table may give the plain key alone for every count, as Chinese and Turkish do. `ILocalizer.Plural` fills
  `{count}`.
- `\n` in a value is a line break; rich text (`<i>`) is part of the wording.

## Keys

A key is `feature.thing` in lower snake case, its first part the screen or feature that writes it, as the folders
name them: `launch.` (the launch ribbons), `settings.`, `scoreboard.`, `gameover.`, `popup.`, `levelup.`, `tooltip.`,
`cards.<kind>.name` / `.description`, `headsup.<style>` (and `.detail`), `palette.<colour id>`. `LocalizationKeys`
is their catalogue, one nested class per feature (`LocalizationKeys.GameOver.Retry`); code names a key only from
there, never as a literal. Keys that follow a game id are mapped one by one (`Cards.Name(UpgradeKind)`,
`HeadsUp.Line(HeadsUpStyleId)`, `Settings.Quality(GraphicsQuality)`), so a new id fails the tests until it has its
keys. Config assets hold no player-facing text: a card's `Title` in `RunConfig` is only its id in saved runs.

## Labels

Every TMP label in a scene or prefab carries one `LocalizedText` (the package's), which says where its text comes from:

| Source | The label | Examples |
|---|---|---|
| Key | Shows its key's text, written when enabled and again on every language change | "Settings", "Done", the quality names |
| Code | Is written by a script from the tables | the game-over lines, the tooltip, the launch ribbons, the heads-ups |
| Verbatim | Holds no words: a number, a mark | the score, the hearts' count, the game-over `?` |

A keyed label in a prefab may leave its key empty for each instance to set as an override (the popup's title,
the level-up stat names). Out of play the authored English shows. A worded label shrinks to fit its box (TMP
auto-size, down to `minScale` of its authored size), so a long word in Finnish or German never spills or cuts;
a label whose size a script sets (the heads-up line) turns it off. The editor builders tag each label they make
(`UiTheme.Localize`, `WrittenByCode`, `Verbatim`).

## Adding a language

Add one table to `Assets/Configuration/Localization/` and list it in `LocalizationSettings`: no code changes.
Give it the header, every key the source has (or `@inherits` a table that has them), the plural forms its rule
reads, and the source's placeholder names. If it writes a script the game's fonts lack, name a script font in
`@fonts`, and run `Tools/fonts/subset_fonts.py` so the subsets take its characters (see `Tools/fonts/README.md`).
The EditMode tests fail until all of that holds. Scripts that need shaping or right-to-left layout (Arabic,
Hebrew, Hindi) or dictionary line breaking (Thai) are beyond what TextMesh Pro does here; the plan says why.

## Contents

| File | What it does |
|---|---|
| `LocalizationKeys` / `LocalizationArgs` | The key catalogue and the placeholder names |
| `LocalizationRegistration` | `RegisterLocalization`, called from `AppLifetimeScope`: points the package's `LocalizationLog` at `Log` under the `Localization` tag, and registers the package's pieces below. Once the container is built it lays the kept choice on, installs the font fallback and attaches the localizer to `LocalizerHost` |
| `LocalizerObservables` | `LanguageChanges()`: the localizer's `LanguageChanged` event as an observable, so a subscriber keeps it with its other subscriptions |

From the package, as this game uses it:

| Type | What it does here |
|---|---|
| `Language`, `LanguageSet` | One language as its table's header declares it (code, name, locale patterns, plural rule, script fonts, inherited table, its number culture), and every language read from `ILocalizationSettings.Tables`, the source first. `Match` picks the language for a device locale |
| `StringTable`, `PluralRule`, `NamedFormat` | A parsed table, the plural rules by id, and the filling of a template's `{name}` placeholders in a culture |
| `ILocalizer` / `Localizer` | The tables and the current language, with `LanguageChanged` raised on a change. `Get`, `Format` and `Plural` look a key up in the current language, then the tables it inherits, then the source, which is logged once as a warning; a key in no table is logged once as an error and written as the key itself. `TryGet` looks up quietly. Registered as a singleton; disposing it detaches it from `LocalizerHost` |
| `DeviceLocale` | The device's locale tag: Android's `Locale.getDefault()`, elsewhere the .NET culture where its language agrees with `Application.systemLanguage`, else that system language's code |
| `ILanguageSelection` / `LanguageSelection` | The player's choice (Model): a language, or null for Auto. Reads the kept choice when the app starts and lays it on the localizer before any text is written; `Choose` switches at once and keeps it, `Save` flushes it. A kept code no table has any more reads as Auto. The settings menu (`Game/SettingsMenu`) drives it |
| `PlayerPrefsLanguageStore` | Keeps the chosen language's code between launches, in `PlayerPrefs` under `Language`; empty is Auto |
| `IScriptFonts` / `ScriptFontFallback` | Makes a dynamic TMP font from each script font at startup and puts it at the end of TMP's global fallback list, or of the fallback lists of the faces it names (Rounds Black's), the current language's first, so Japanese kanji draw in the Japanese font and not the Simplified Chinese one. A language's script characters are rendered into the atlases when it is first used, so its first line has no hitch. `FontOf` gives the language list each language's name in its own font |
| `LocalizerHost` | The app's localizer, for the labels: they sit in prefabs and scenes no scope injects |
| `LocalizedText`, `LabelSource` | The one component on every TMP label, as above |
| `CarouselSnap` | Settles the language list with the nearest row across its middle when a drag lets go, and opens it on the choice |
| `StringTableAudit` | The checks the shipped-tables test runs over every table |

## Text the code writes

Views and controllers take `ILocalizer` by injection and write from it: the game-over lines (`GameOverScreen`),
the tooltip (`LevelUpPopUp`, `TooltipBanner`), the cards (`Shared/UpgradeCardText`, `CardRevealView`), the
heads-ups (`HeadsUpLayer`), the launch ribbons (`LaunchChoiceController`) and the settings captions and language
list (`SettingsMenuView`). What can be on screen while the language changes is written again on the change
(`LanguageChanges()`); the heads-up layer drops its cached lines.

## Fonts

Patrick Hand draws Latin with its accents and Vietnamese. Rounds Black, the menus' face, is all capitals; its
accented capitals (Latin and Vietnamese) and the inverted ! and ? are drawn from its own marks by
`Tools/fonts/rounds_accents.py`, and its static atlas holds them with the Cyrillic it has, so menus in Russian draw
in it too. TMP's default, Liberation Sans, is the last fallback. Cyrillic in the other faces, kana, Han and
Hangul come from the script fonts, OFL-licensed subsets cut to the tables' characters by `Tools/fonts/subset_fonts.py`
(`Assets/Fonts/Scripts/`, their licences beside them): LXGW Bright for Russian, Japanese and Traditional Chinese,
ZCOOL KuaiLe for Simplified Chinese, Jua for Korean. Rounds Black has its own: Resource Han Rounded at its heaviest
and roundest, one subset per region (Japanese, Simplified, Traditional, Korean), in its font assets' own fallback
lists, which TMP looks in before the global one, so a menu in Japanese is as heavy and round as one in English while
Patrick Hand's lines keep the handwritten faces. The atlas size, padding and sampling size are on `LocalizationSettings`.

## Tests

The package's own tests (table and header parsing, locale matching, lookup through inherited tables and the source,
plural rules, named placeholders and number cultures, the kept choice, the label host, the carousel's arithmetic
and the audit) run with the game's: the package is in the manifest's `testables`.

`Tests/EditMode/Localization/` pins the shipped tables (`ShippedStringTablesTests`): every table in the folder
listed and readable; the tables passing `StringTableAudit` (every source key in every table or the one it
inherits, the forms each plural rule reads, the source's placeholder names in every translation); every placeholder
a `LocalizationArgs` name; the catalogue's and every label's keys in the source and no key nothing names; a
`LocalizedText` on every TMP label in the scenes and prefabs, a keyed one with a key; and every script character,
the language's name's too, in its language's fonts, and in its fonts for each face they serve alone.
`TestLocalizer` builds a localizer over small tables for the game's other tests.
