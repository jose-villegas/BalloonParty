"""Cuts the script fonts down to the characters the string tables use.

Every script font the game ships (ILocalizationSettings.Fonts) is a subset of a full font kept in
Tools/fonts/source/, holding only the characters past Latin that some table writes and that the font's
scripts cover: the full fonts run to megabytes, the subsets to a few hundred kilobytes. Run it after editing a
table; the EditMode test ShippedStringTablesTests fails while a table writes a character no font of its
language has. It needs fontTools (pip install fonttools).

    python3 Tools/fonts/subset_fonts.py           # write the subsets, then check every table
    python3 Tools/fonts/subset_fonts.py --check   # only check; exit 1 on a character no font has
"""
import argparse
import glob
import os
import sys

from fontTools import subset
from fontTools.ttLib import TTFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
TABLES = os.path.join(ROOT, "Assets", "Configuration", "Localization")
SOURCE = os.path.join(ROOT, "Tools", "fonts", "source")
OUT = os.path.join(ROOT, "Assets", "Fonts", "Scripts")

# Latin, its accents and Vietnamese's stay with the game's own fonts (Patrick Hand, Rounds Black, Liberation Sans).
FIRST_SCRIPT = 0x0370
VIETNAMESE = range(0x1E00, 0x1F00)

# Han, CJK punctuation and full-width forms: what ZCOOL KuaiLe draws. Its Cyrillic and kana are left to LXGW Bright,
# whose shapes match the Latin around them.
CJK = [range(0x3000, 0x3040), range(0x3400, 0xA000), range(0xF900, 0xFB00), range(0xFF00, 0xFFF0)]

# Hangul syllables and jamo: what Jua draws.
HANGUL = [range(0x1100, 0x1200), range(0x3130, 0x3190), range(0xA960, 0xA980), range(0xAC00, 0xD7B0),
          range(0xD7B0, 0xD800)]

# id (a table's @fonts names it), source file, subset file, family name the subset is renamed to, the code
# points it may take (None: every script character it has), and whether it takes only the characters of the
# tables that name it rather than every table's.
FONTS = [
    ("lxgw-bright", "LXGWBright-Regular.ttf", "LXGWBright-Subset.ttf", "LXGW Bright BalloonParty", None, False),
    ("zcool-kuaile", "ZCOOLKuaiLe-Regular.ttf", "ZCOOLKuaiLe-Subset.ttf", "ZCOOL KuaiLe BalloonParty", CJK, False),
    ("jua", "Jua-Regular.ttf", "Jua-Subset.ttf", "Jua BalloonParty", HANGUL, False),
    # Rounds Black's own (LocalizationSettings gives them its font assets): one region's forms each.
    ("rhr-jp", "ResourceHanRoundedJP-Heavy.otf", "ResourceHanRoundedJP-Subset.otf",
     "Resource Han Rounded JP Heavy BalloonParty", None, True),
    ("rhr-sc", "ResourceHanRoundedCN-Heavy.otf", "ResourceHanRoundedSC-Subset.otf",
     "Resource Han Rounded SC Heavy BalloonParty", None, True),
    ("rhr-tc", "ResourceHanRoundedTW-Heavy.otf", "ResourceHanRoundedTC-Subset.otf",
     "Resource Han Rounded TC Heavy BalloonParty", None, True),
    ("rhr-kr", "ResourceHanRoundedKR-Heavy.otf", "ResourceHanRoundedKR-Subset.otf",
     "Resource Han Rounded KR Heavy BalloonParty", None, True),
]


def is_script(code_point):
    return code_point >= FIRST_SCRIPT and code_point not in VIETNAMESE


def read_tables():
    """Each table's code, its @fonts and @name, and the script characters its text writes."""
    tables = []
    for path in sorted(glob.glob(os.path.join(TABLES, "*.txt"))):
        header, chars = {}, set()
        with open(path, encoding="utf-8") as f:
            for line in f:
                line = line.strip()
                if not line or line.startswith("#") or "=" not in line:
                    continue
                key, value = (part.strip() for part in line.split("=", 1))
                if key.startswith("@"):
                    header[key[1:]] = value
                if not key.startswith("@") or key == "@name":
                    chars.update(ord(c) for c in value if is_script(ord(c)))
        tables.append((header.get("code", os.path.basename(path)), header.get("fonts", "").split(),
                       header.get("name", ""), chars))
    return tables


def wanted(tables, allowed, font_id=None):
    chars = set()
    for _, fonts, _, table_chars in tables:
        if font_id is None or font_id in fonts:
            chars |= table_chars
    if allowed is not None:
        chars = {c for c in chars if any(c in r for r in allowed)}
    return chars


def write_subset(source, target, family, chars):
    font = TTFont(source, recalcTimestamp=False)  # the source's date, so a rerun writes the same bytes
    cmap = font.getBestCmap()
    chars = sorted(c for c in chars if c in cmap)
    options = subset.Options()
    options.name_IDs = ["*"]  # the copyright and licence records travel with the font, as the OFL asks
    options.name_languages = ["*"]
    options.layout_features = ["*"]
    options.notdef_outline = True
    subsetter = subset.Subsetter(options)
    subsetter.populate(unicodes=chars)
    subsetter.subset(font)
    # A changed font goes under its own family name, so it is never taken for the original.
    for record in font["name"].names:
        if record.nameID in (1, 16):
            record.string = family
        elif record.nameID in (4, 18):
            record.string = family + " Regular"
        elif record.nameID == 6:
            record.string = family.replace(" ", "") + "-Regular"
        elif record.nameID == 3:
            record.string = family + " subset"
    os.makedirs(os.path.dirname(target), exist_ok=True)
    font.save(target)
    return len(chars)


def check(tables):
    """Every script character a table writes, its language's name among them, is in one of its own fonts, and in
    its own fonts for a face alone (Rounds Black's) when it names any."""
    cmaps = {}
    for font_id, _, target, _, _, _ in FONTS:
        path = os.path.join(OUT, target)
        cmaps[font_id] = set(TTFont(path, lazy=True).getBestCmap()) if os.path.exists(path) else set()
    every_font = set().union(*cmaps.values())
    face_fonts = {font_id for font_id, _, _, _, _, own in FONTS if own}
    missing = 0
    for code, fonts, _, chars in tables:
        own = set().union(*(cmaps.get(font_id, set()) for font_id in fonts)) if fonts else every_font
        lacking = sorted(c for c in chars if c not in own)
        if lacking:
            missing += len(lacking)
            print(f"{code}: no font for " + "".join(chr(c) for c in lacking))
        for_face = [font_id for font_id in fonts if font_id in face_fonts]
        if for_face:
            own = set().union(*(cmaps.get(font_id, set()) for font_id in for_face))
            lacking = sorted(c for c in chars if c not in own)
            if lacking:
                missing += len(lacking)
                print(f"{code}: no {' '.join(for_face)} glyph for " + "".join(chr(c) for c in lacking))
    return missing


def main():
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    parser.add_argument("--check", action="store_true", help="only check the subsets against the tables")
    args = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    tables = read_tables()
    if not args.check:
        for font_id, source, target, family, allowed, own in FONTS:
            count = write_subset(os.path.join(SOURCE, source), os.path.join(OUT, target), family,
                                 wanted(tables, allowed, font_id if own else None))
            size = os.path.getsize(os.path.join(OUT, target))
            print(f"{font_id}: {count} characters, {size / 1024:.0f} KB -> {os.path.relpath(os.path.join(OUT, target), ROOT)}")
    missing = check(tables)
    print("every table's characters have a font" if missing == 0 else f"{missing} characters have no font")
    return 1 if missing else 0


if __name__ == "__main__":
    sys.exit(main())
