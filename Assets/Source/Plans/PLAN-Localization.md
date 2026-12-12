@page plan_localization Localization

# Localization

> Plan for showing the game's text in as many languages as are standard for a mobile game: how the text is
> organised so it maps onto any language, where it lives, how a language is chosen and kept, how text built from
> parts is worded, which scripts the game draws and in which fonts, and which it leaves out.

**Status:** built on 2026-12-10, awaiting the owner's in-editor and on-device look (§11). The code lives in
`Assets/Source/Localization/` (see its README).

## 1. What the game writes

Every string a player can see, found by surveying scenes, prefabs, configuration assets and code, and what
writes it:

| Where | Text | Written by |
|---|---|---|
| Launch screen ribbons | play, continue, start over, settings | `LaunchChoiceController` (`launch.*`) |
| Settings menu (launch and game) | Settings, Sound effects, Music, Graphics (Auto: …), Auto/Low/Medium/High, Language, the language list, Done, Restart, Quit | keyed labels in `Launcher.unity` and `GameCanvas.prefab`; the graphics caption and the language list by `SettingsMenuView` |
| Game over | Game Over, Level {level}, {count} points, best: level {level}, {points} points, Retry level {level}, Start over, Boost, AD | `GameOverScreen` for the lines with numbers; keyed labels in `GameOver.prefab` |
| Level up | Level up!, Continue, Deflects:/Shields:/Shots:/Time:/Bounces: | keyed labels in `Popup.prefab` and `StatEntry.prefab`, their keys set by overrides in `LevelUp.prefab` |
| Tooltip | Level {level}, Level {level}: {card}, Bonus: {card} | `LevelUpPopUp` and `TooltipBanner` |
| Cards | seven names and descriptions (Extra Pen … Party Favors), Capped, the Bonus ribbon | `UpgradeCardText`, `UpgradeCardView`, `CardRevealView` |
| Heads-ups | ready, +n bounce, -1 bounce, xn ricochet (+n bounce under it), xn!, tap!, pierce!, xn shattered!, -1, {colour} done, any colour!, snipe! | `HeadsUpLayer` (`headsup.*`) |
| Colour names | Green, Red, Blue, Purple, in "{colour} done" | `HeadsUpLayer` (`palette.*`) |

Not text to translate: the "Balloon Party!" logo (the brand, drawn letter by letter in colours), numbers and
times, the `x` of the night bonus and streak notices, the game-over `?` mark, the telemetry placeholder `--`,
log lines and the cheat console (which compiles out of release builds). Item and gift balloon names are not
shown as text anywhere, and the game has no tutorial or lesson text, so neither has strings. The game writes
about seventy strings, short ones: that is what makes a wide set of languages cheap.

## 2. First: text organised so any language maps onto it

Before any table is written, every string has one place it comes from and one name:

- **One catalogue of keys**, `LocalizationKeys`, one nested class per screen or feature, named for its folder:
  `LocalizationKeys.GameOver.Retry` is `gameover.retry`, `LocalizationKeys.Cards.Name(UpgradeKind.BallCap)` is
  `cards.ball_cap.name`. A key is `feature.thing` in lower snake case. Code names keys only from the catalogue,
  never as literals. Keys that follow a game id (a card's kind, a heads-up's style, a quality) are mapped one by
  one in a switch, so a new id fails the tests until it has its keys, and renaming an enum member never silently
  renames a key.
- **One component on every label.** Every TMP label in a scene or prefab carries a `LocalizedText`, which says
  where its text comes from: a key (fixed text such as "Done"), code (a script writes it from the tables, such as
  the game-over lines) or verbatim (no words: a score, a count, an arrow). A test fails on a label without one,
  and on a keyed label with no key once its prefab's overrides are applied.
- **No player-facing text in configuration.** The card descriptions left `RunConfig`; a card's title stays only
  as its id in saved runs, which the player never sees.
- **Text built from parts uses named placeholders**: `Level {level}: {card}`, never `{0}: {1}`, so a translator
  sees what each value is and a language can order them as its grammar wants (`第{level}关：{card}`). The names
  are `LocalizationArgs`; a test fails on a translation whose names differ from the source's.
- **The naming scheme is documented** in the Localization README, with how to add a language and what the tests
  check.

## 3. Approach: a string-table service of the game's own

`com.unity.localization` is not installed. It would bring Addressables and string tables authored as assets in
the Editor's own windows, so nothing about it could be built or checked outside the Editor. The game keeps a
small service instead:

- **Tables** are plain text, one file per language under `Assets/Configuration/Localization/`, named by code
  (`pt-BR.txt`). A line is `key = value`; `#` starts a comment. A table is easy to diff, review and hand to a
  translator.
- **A table says which language it is** in its header: `@code`, `@name` (its name for itself), `@matches` (the
  device locales it is picked for), `@plural` (its plural rule), `@fonts` (its script fonts) and `@inherits` (a
  table it takes missing keys from). So languages are data: **adding a language is adding one table and listing
  it** in `LocalizationSettings`, with no code change, and the tests cover it as they find it.
- **`LocalizationSettings`** (read as `ILocalizationSettings`) lists the tables, the source first, and the script
  fonts. **`Localizer`** (`ILocalizer`) looks keys up and fills templates; **`LanguageSelection`**
  (`ILanguageSelection`) holds the player's choice. Everything is registered in `AppLifetimeScope`, since the
  launch screen and the game both write text.

## 4. The languages

English (the source); Spanish as written in Spain, and Latin American Spanish, which inherits Spain's table and
gives only what differs (Configuración, Elevar el nivel); Brazilian Portuguese and European Portuguese as two full
tables, each in its own usage (você/tu, "Configurações"/"Definições", quicadas/ressaltos, Bônus/Bónus, the
Brazilian rule that reads 0 as singular); French, German, Italian, Dutch, Polish, Russian, Turkish, Finnish,
Indonesian, Vietnamese, Japanese, Korean, and Chinese in Simplified and Traditional characters. Hangul is laid
out a syllable at a time, as Han is, so TextMesh Pro draws Korean without shaping.

**Choosing.** The choice is Auto (follow the device) or a language. Auto reads the device's locale tag (on
Android `Locale.getDefault()`, which carries the region and script; elsewhere the .NET culture where it agrees
with `Application.systemLanguage`) and picks the table whose `@matches` pattern fits it most specifically: a
Brazilian device gets `pt-BR`, any other Portuguese one `pt-PT`; Mexico and the rest of Latin America `es-419`,
Spain `es`; mainland China, Singapore and a bare `zh` Simplified Chinese, Taiwan, Hong Kong and Macao
Traditional. A locale no table fits reads English. The settings menu shows the chosen language's name for itself
(or "Auto: Español (España)"); pressing it opens a list over the menu of Auto and every language, each in its own
words and its own script's font, so a player stuck in a language they can't read finds theirs at a glance. The
list opens with the choice across its middle, scrolls, stretches past either end and springs back, and settles
a row across the middle like a carousel (a row near an end rests the list on that end); one
tap picks a row, switches at once and closes the list; closing the menu keeps the choice in
`PlayerPrefs` by code, and a kept code no table has any more reads as Auto.

## 5. Plurals and text built from parts

A counted key has a form per CLDR category its language reads (`key.one`, `key.few`, `key.many`, `key.other`);
`Localizer.Plural(key, count)` picks the form by the table's rule and fills `{count}`. The rules are `none`
(Japanese, Korean, Chinese, Indonesian, Vietnamese), `one` (1 alone: English, Spanish, German, Italian, Dutch, Finnish,
Turkish, European Portuguese), `zero-one` (0 and 1: French, Brazilian Portuguese), `east-slavic` (Russian: 1, 21
one; 2-4, 22-24 few; the rest many) and `polish` (1 one; 2-4, 22-24 few; the rest many). A table may give one
text for every count (Turkish keeps a noun after a number singular). Numbers in text are written in the
language's culture (`1.234` in Spanish, `1 234` in French), not the device's.

A heads-up's look stays in `HeadsUpSettings` (colour, size, the detail line's wrap); italics that stress a word
are part of the wording and sit in the table (`x{count} <i>shattered!</i>`).

## 6. When a key is missing

A lookup tries the current language's table, then the tables it inherits from, then the source. A key reached
in the source for a language that doesn't inherit from it is written in English and logged once as a warning; a
key in no table is logged once as an error and written as the key itself, which is what a tester sees. The
EditMode tests stop either reaching a build: every source key is in every table or the table it inherits, every
key the catalogue and the labels name is in the source, and the source has no key nothing names.

## 7. Text that fits

Translations run longer than English (Finnish "Rimaa korkeammalle", German "Einstellungen", French "Partie
terminée"). Every worded label shrinks to fit its box rather than spill or cut: `LocalizedText` turns on TMP's
auto-size, from the authored size down to 60% of it, on any label not already sizing itself. The heads-up line,
whose size its style sets, keeps its size. Where 60% is still too big the label overflows rather than truncate,
so a long word shows whole; the in-editor look (§11) finds those.

## 8. Fonts

| Font | Used for | Latin and accents | Vietnamese | Cyrillic | Kana and Han | Hangul |
|---|---|---|---|---|---|---|
| Patrick Hand SDF (dynamic) | heads-ups, tooltip, card ribbons, launch ribbons, the best line | yes | yes | no | no | no |
| Rounds Black SDF (static) | menus, buttons, HUD numbers, game-over titles | yes (capitals, accents drawn from its own marks) | yes | yes | no | no |
| Liberation Sans SDF | TMP's default, the last fallback | yes | yes | yes | no | no |
| LXGW Bright (subset) | script fallback | | | yes | yes | |
| ZCOOL KuaiLe (subset) | script fallback | | | | Han (GB2312) | |
| Jua (subset) | script fallback | | | | | yes |
| Resource Han Rounded Heavy (four subsets) | Rounds Black's own fallback | | | | yes, one region each | yes |

The fallback chain is TMP's: a character a label's font lacks is looked up in that font asset's own fallback list,
then in the global fallback list, then in TMP's default font. Rounds Black's own list takes Resource Han Rounded
at weight 900 and full roundness, the region of the current language's `@fonts` first, so menus in Japanese,
Chinese and Korean are heavy and round like the Latin around them; the global list serves Patrick Hand. `ScriptFontFallback` puts the script fonts at the end of the global list, the current
language's `@fonts` first, so Japanese kanji are drawn in LXGW Bright's Japanese forms and Simplified Chinese in
ZCOOL KuaiLe, with LXGW Bright behind it for anything outside GB2312. Rounds Black has ASCII and Cyrillic of
its own; `Tools/fonts/rounds_accents.py` draws its accented capitals from its own marks (the font is all
capitals, so one glyph serves both cases), and its static atlas holds them and the Cyrillic, so its text keeps
its own face in every language that writes Latin or Cyrillic.

**Licences.** The script fonts are under the SIL Open Font License 1.1, which allows bundling in a sold
app. Resource Han Rounded keeps Adobe's Reserved Font Name 'Source' from Source Han Sans, which it is built on, and
its subsets' names don't use it; each subset still goes under its own family name (`… BalloonParty`)
and keeps the copyright and licence records, as the licence asks of a changed font. The licences ship beside the
fonts (`Assets/Fonts/Scripts/`). LXGW Bright is LXGW WenKai's Han and kana with Ysabeau's Latin and Cyrillic
and Klee's Japanese forms. Jua, a rounded Korean face by The Jua Project Authors, is from Google Fonts. Resource Han Rounded, by
Cyano Hao, rounds Source Han Sans' corners. System
fonts (Windows, Android) are not redistributable, and MiSans' licence is
unclear, so neither is used.

**Size.** The full fonts are megabytes (LXGW Bright 13.5 MB, ZCOOL KuaiLe 3.2 MB, Jua 2.1 MB, Resource Han Rounded 35-68 MB a region). The game ships subsets cut
to the characters the tables write, by `Tools/fonts/subset_fonts.py`, which keeps the full fonts in
`Tools/fonts/source/` outside the build: about 155 KB, 70 KB and 105 KB, and 35-80 KB a Resource Han Rounded region. The TMP font assets are dynamic, made at
startup from the subsets, so no static atlas of thousands of glyphs ships either; when a language is first used
its table's characters are rendered into the atlas at once, so its first line has no hitch. A test fails while a
table writes a character none of its fonts has; rerunning the subset tool fixes it.

## 9. Scripts left out

TextMesh Pro lays text out a glyph at a time from the font's character map. It does no complex shaping
(OpenType substitutions and mark positioning), no bidirectional layout, and breaks lines only at spaces and CJK
characters. So:

- **Arabic and Hebrew** read right to left, and Arabic letters change shape by their place in a word. TMP would
  draw both backwards and Arabic unjoined. A right-to-left shaping plugin could fix it, at the cost of a
  dependency and a test pass on every screen; left out.
- **Hindi** (Devanagari) builds conjuncts and places vowel signs by OpenType shaping; without it the text is
  misspelt. Left out.
- **Thai** stacks tone marks over vowel marks, which needs mark positioning, and writes no spaces between words,
  so wrapping needs a dictionary. TMP would collide the marks and wrap mid-word. Left out.

Each would come in with a shaping layer in front of TMP; until then, a device in one of these languages reads
English.

## 10. How text gets on screen

- **Keyed labels** in scenes and prefabs write their key's text when enabled and again when the language
  changes. A label nested from another prefab (the level-up stat lines, the popup title) has its key set by a
  prefab override. The builders that make these screens (`SettingsMenuBuilder`, `GameOverLayoutBuilder`,
  `HeadsUpBuilder`, `LaunchBalloonsBuilder`, `UpgradeCardSlotBuilder`) tag every label they make, so a rebuild
  keeps them.
- **Text the code writes** takes it from `ILocalizer` (injected): the game-over lines, the tooltip, the cards,
  the heads-ups, the launch ribbons, the settings captions and language list. Text that can be on screen while the
  language changes is written again on the change; the heads-up layer drops its cached lines.
- `LocalizedText` finds the localizer through `LocalizerHost`, which `AppLifetimeScope` fills when it builds:
  these labels sit in many prefabs and scenes that no scope injects, and the language is app-wide state, as
  navigation is.

## 11. Needs a look in the Editor or on a device

`dotnet build` can't render text or run the game, and the EditMode tests have not been run in the Editor yet.
These need eyes:

1. Run the EditMode tests in the Editor (`Tests/EditMode/Localization/`, the settings menu tests).
2. The language list in both settings menus: the box's size and place over the card, how it scrolls and
   settles (`CarouselSnap`'s speed and time), that a tap on a row picks it and a drag doesn't, each row's name in
   its own font beside the menu's, and the language tab in the card on small screens.
3. Every language on every screen, for fit: the shrink-to-fit labels at their smallest (Finnish, German,
   French, Russian), and any that still overflow; the launch ribbons and the card ribbons in long languages.
4. LXGW Bright, ZCOOL KuaiLe and Jua beside Patrick Hand, and Resource Han Rounded beside Rounds Black's Latin
   in the menus, buttons and HUD numbers: size, baseline, and in the pencil
   write-on and the cloth ribbons; Cyrillic in LXGW Bright among Latin digits.
5. Accented Latin and Vietnamese in Rounds Black text (§8): the accents drawn from its own marks, and the
   stacked Vietnamese marks, which rise above its ascent, against the line above.
6. On a device: that the device locale picks the language on a fresh install (a Brazilian and a Portuguese
   locale, a Taiwanese one, a Latin American Spanish one, a Korean one), and a chosen language survives a restart. On iOS the
   locale comes from the .NET culture, which is untested there.
