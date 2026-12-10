# Fonts

The fonts the game draws scripts past Latin in: Cyrillic, kana, Han and Hangul. The game's own fonts (Patrick Hand,
Rounds Black, and TMP's Liberation Sans behind them) draw Latin with its accents and Vietnamese; these draw the
rest, as TMP fallbacks (`Assets/Source/Localization/ScriptFontFallback.cs`).

`source/` holds each full font with its licence. The game ships subsets of them in `Assets/Fonts/Scripts/`,
cut to the characters the string tables write, so a few hundred kilobytes go into the build instead of
megabytes. After editing a table:

```bash
python3 Tools/fonts/subset_fonts.py           # rewrite the subsets, then check every table against them
python3 Tools/fonts/subset_fonts.py --check   # only check
```

It needs fontTools (`pip install fonttools`). A rerun with the same tables writes the same bytes. The EditMode test `ShippedStringTablesTests` fails while a table
writes a character none of its language's fonts has. Each subset keeps its font's copyright and licence records
and goes under its own family name (`... BalloonParty`), as the SIL Open Font License asks of a changed font.

| Id (a table's `@fonts`) | Font | Draws | Languages | Licence |
|---|---|---|---|---|
| `lxgw-bright` | LXGW Bright (Ysabeau, LXGW WenKai, Klee) | Cyrillic, kana, Han (Japanese and Traditional forms) | ja, zh-Hant, ru, and any language name | SIL OFL 1.1 |
| `zcool-kuaile` | ZCOOL KuaiLe | Han in GB2312, CJK punctuation | zh-Hans (LXGW Bright behind it) | SIL OFL 1.1 |
| `jua` | Jua (The Jua Project Authors) | Hangul: 2,367 common syllables, not all 11,172 | ko | SIL OFL 1.1 |

A font for a new script goes in `source/` with its licence, in `FONTS` in `subset_fonts.py`, and in
`LocalizationSettings`' Script fonts under its id; a table names it in `@fonts`. Its licence must allow bundling
it in a sold app: the SIL Open Font License does, a system font (Windows, macOS, Android) does not.
