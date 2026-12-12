# Fonts

The fonts the game draws scripts past Latin in: Cyrillic, kana, Han and Hangul. The game's own fonts (Patrick Hand,
Rounds Black, and TMP's Liberation Sans behind them) draw Latin with its accents and Vietnamese; these draw the
rest, as TMP fallbacks (`Assets/Source/Localization/ScriptFontFallback.cs`).

## Rounds Black's accents

Rounds Black, the menus' face, has ASCII and Cyrillic of its own. `rounds_accents.py` gives it the accented
capitals (the font is all capitals: both cases map to one glyph) for Latin-1, Latin Extended-A and B and
Vietnamese, and the inverted ! and ?, each drawn from the font's own marks (`` ` ^ ~ . , ' `` and the degree
sign) scaled and placed on the letter; the breve and the bars of Ł and Đ are drawn in the same round-ended
stroke. A code point the font already maps is left alone, so a rerun changes nothing; to change a mark, build
again from the font without them (`--from`, from git history) and rebuild the static atlases of
`Rounds Black SDF` and `Rounds Black Streak` with the tables' characters.

```bash
python3 Tools/fonts/rounds_accents.py
```

## Script fonts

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
| `lxgw-bright` | LXGW Bright (Ysabeau, LXGW WenKai, Klee) | Cyrillic, kana, Han (Japanese and Traditional forms) | ja, zh-Hant, ru | SIL OFL 1.1 |
| `zcool-kuaile` | ZCOOL KuaiLe | Han in GB2312, CJK punctuation | zh-Hans (LXGW Bright behind it) | SIL OFL 1.1 |
| `jua` | Jua (The Jua Project Authors) | Hangul: 2,367 common syllables, not all 11,172 | ko | SIL OFL 1.1 |
| `rhr-jp`, `rhr-sc`, `rhr-tc`, `rhr-kr` | Resource Han Rounded Heavy (Cyano Hao, from Adobe's Source Han Sans) | Rounds Black's kana, Han and Hangul, each in its region's forms | ja, zh-Hans, zh-Hant, ko | SIL OFL 1.1 |

The Resource Han Rounded subsets take only the characters of the tables that name them, and serve only Rounds
Black's font assets (`LocalizationSettings` lists them as each entry's faces). Their sources are static instances
of the variable fonts at weight 900 and full roundness, with the layout tables dropped and cut to their region's
character set (JIS X 0208, GB 2312, Big5, and KS X 1001's Hangul), so the full font is one rerun of
`subset_fonts.py` away from any table: the variable release (v1.910, github.com/CyanoHao/Resource-Han-Rounded)
runs to 35-68 MB a region.

A font for a new script goes in `source/` with its licence, in `FONTS` in `subset_fonts.py`, and in
`LocalizationSettings`' Script fonts under its id; a table names it in `@fonts`. Its licence must allow bundling
it in a sold app: the SIL Open Font License does, a system font (Windows, macOS, Android) does not.
