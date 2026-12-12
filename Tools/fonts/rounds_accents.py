"""Gives Rounds Black the accented letters the string tables write, drawn from the font's own marks.

Rounds Black, the menus' face, ships with ASCII and Cyrillic only. It is all capitals (its lowercase code points
draw the capital glyphs), so each accented letter is one capital glyph that both cases map to. The marks are the
font's own ` ^ ~ . , ' ? ! and degree sign, scaled and placed; the breve and the bars of L-stroke and D-stroke are
drawn in the same round-ended stroke. Covers Latin-1, Latin Extended-A and B where the marks decompose to those,
Vietnamese, and the inverted ! and ?.

    python3 Tools/fonts/rounds_accents.py                 # extend Assets/Fonts/Rounds Black.otf in place
    python3 Tools/fonts/rounds_accents.py --from ORIG.otf # build again from the unextended font

A code point the font already maps is left alone, so a rerun on the extended font changes nothing. After a
change, rebuild the static atlas of the font assets made from it (see README.md).
"""
import argparse
import math
import unicodedata

from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.recordingPen import RecordingPen
from fontTools.pens.reverseContourPen import ReverseContourPen
from fontTools.pens.t2CharStringPen import T2CharStringPen
from fontTools.pens.transformPen import TransformPen
from fontTools.ttLib import TTFont

FONT = 'Assets/Fonts/Rounds Black.otf'
GAP = 45          # between a letter's top and the mark above it
STACK_GAP = 30    # between two stacked marks
BELOW_GAP = 40

# Combining mark -> (source glyph, 2x2 matrix, which contours: None for all, 'top' for the topmost)
MARKS = {
    0x0300: ('grave', (0.68, 0, 0, 0.68), None),
    0x0301: ('grave', (-0.68, 0, 0, 0.68), None),
    0x0302: ('asciicircum', (0.52, 0, 0, 0.52), None),
    0x0303: ('asciitilde', (0.6, 0, 0, 0.6), None),
    0x0306: ('breve', (1, 0, 0, 1), None),
    0x0307: ('period', (0.7, 0, 0, 0.7), None),
    0x0308: ('period', (0.7, 0, 0, 0.7), None),
    0x0309: ('question', (0.48, 0, 0, 0.48), 'top'),
    0x030A: ('degree', (0.52, 0, 0, 0.52), None),
    0x030C: ('asciicircum', (0.52, 0, 0, -0.52), None),
    0x031B: ('comma', (-0.75, 0, 0, -0.75), None),
    0x0323: ('period', (0.7, 0, 0, 0.7), None),
    0x0327: ('comma', (0.85, 0, 0, 0.85), None),
    0x0328: ('comma', (-0.85, 0, 0, 0.85), None),
}
ABOVE = {0x0300, 0x0301, 0x0302, 0x0303, 0x0306, 0x0307, 0x0308, 0x0309, 0x030A, 0x030C}
# Vietnamese sets these beside a circumflex rather than on top of it.
SIDE_OF_CIRCUMFLEX = {0x0300, 0x0301, 0x0309}
STEM_MIDDLE = 110  # the stems of L and D, from the outline's left edge


def arc(pen, cx, cy, r, a0, a1, first=False):
    # Cubic arcs of at most 90 degrees each, from angle a0 to a1 (degrees, either way round).
    steps = max(1, int(math.ceil(abs(a1 - a0) / 90.0)))
    for i in range(steps):
        s0 = math.radians(a0 + (a1 - a0) * i / steps)
        s1 = math.radians(a0 + (a1 - a0) * (i + 1) / steps)
        k = 4.0 / 3.0 * math.tan((s1 - s0) / 4.0)
        p0 = (cx + r * math.cos(s0), cy + r * math.sin(s0))
        p3 = (cx + r * math.cos(s1), cy + r * math.sin(s1))
        if first and i == 0:
            pen.moveTo(p0)
        pen.curveTo((p0[0] - k * r * math.sin(s0), p0[1] + k * r * math.cos(s0)),
                    (p3[0] + k * r * math.sin(s1), p3[1] - k * r * math.cos(s1)), p3)


def breve(radius=105, stroke=100):
    # The lower half of a ring, as heavy and as round-ended as the font's other marks.
    pen = RecordingPen()
    outer, inner, cap = radius + stroke / 2, radius - stroke / 2, stroke / 2
    arc(pen, 0, 0, outer, 180, 360, first=True)
    arc(pen, radius, 0, cap, 0, 180)
    arc(pen, 0, 0, inner, 360, 180)
    arc(pen, -radius, 0, cap, 0, 180)
    pen.closePath()
    return pen


def capsule(x0, y0, x1, y1, stroke):
    # A straight stroke with round ends, as heavy as the font's own bars.
    pen = RecordingPen()
    angle = math.degrees(math.atan2(y1 - y0, x1 - x0))
    r = stroke / 2
    nx, ny = -math.sin(math.radians(angle)) * r, math.cos(math.radians(angle)) * r
    pen.moveTo((x0 - nx, y0 - ny))
    pen.lineTo((x1 - nx, y1 - ny))
    arc(pen, x1, y1, r, angle - 90, angle + 90)
    pen.lineTo((x0 + nx, y0 + ny))
    arc(pen, x0, y0, r, angle + 90, angle + 270)
    pen.closePath()
    return pen


def bounds(rec):
    pen = BoundsPen(None)
    rec.replay(pen)
    return pen.bounds


def decompose(ch):
    d = unicodedata.decomposition(ch)
    if not d or d.startswith('<'):
        return ch, []
    parts = [chr(int(x, 16)) for x in d.split()]
    base, marks = decompose(parts[0])
    return base, marks + [ord(p) for p in parts[1:]]


class Builder:
    def __init__(self, font):
        self.glyphs = font.getGlyphSet()
        self.cmap = font.getBestCmap()

    def outline(self, name, matrix=(1, 0, 0, 1), contours=None):
        rec = breve() if name == 'breve' else RecordingPen()
        if name != 'breve':
            self.glyphs[name].draw(rec)
        if contours == 'top':
            rec.value = max(self.contours(rec), key=lambda c: bounds(self.as_recording(c))[3])
        out = RecordingPen()
        a, b, c, d = matrix
        # A mirrored outline runs the other way round; turn it back so it fills where it overlaps the letter.
        target = ReverseContourPen(out) if a * d - b * c < 0 else out
        rec.replay(TransformPen(target, (a, b, c, d, 0, 0)))
        return out

    @staticmethod
    def contours(rec):
        groups, current = [], []
        for op in rec.value:
            current.append(op)
            if op[0] in ('closePath', 'endPath'):
                groups.append(current)
                current = []
        return groups

    @staticmethod
    def as_recording(value):
        rec = RecordingPen()
        rec.value = value
        return rec

    def compose(self, base_name, parts):
        # The base letter's outline with each (outline, dx, dy) moved onto it; the letter's advance.
        out = RecordingPen()
        self.glyphs[base_name].draw(out)
        for rec, dx, dy in parts:
            rec.replay(TransformPen(out, (1, 0, 0, 1, dx, dy)))
        return out, self.glyphs[base_name].width

    def letter(self, ch):
        base, marks = decompose(ch)
        base = 'I' if base == 'ı' else base.upper()
        if len(base) != 1 or ord(base) not in self.cmap or any(m not in MARKS for m in marks):
            return None
        name = self.cmap[ord(base)]
        bx0, by0, bx1, by1 = bounds(self.outline(name))
        cx = (bx0 + bx1) / 2
        parts = []
        top = by1 + GAP
        circumflex = None
        for m in marks:
            src, matrix, contours = MARKS[m]
            rec = self.outline(src, matrix, contours)
            x0, y0, x1, y1 = bounds(rec)
            if m == 0x0308:
                gap = min(70, (bx1 - bx0) - 2 * (x1 - x0) + 40)
                half = (x1 - x0) + gap / 2
                parts.append((rec, cx - half - x0, top - y0))
                parts.append((rec, cx + gap / 2 - x0, top - y0))
                top += (y1 - y0) + STACK_GAP
            elif m in SIDE_OF_CIRCUMFLEX and circumflex is not None:
                right, bottom = circumflex
                small = self.outline(src, tuple(v * 0.8 for v in matrix), contours)
                sx0, sy0, _, _ = bounds(small)
                parts.append((small, right - 25 - sx0, bottom + 70 - sy0))
            elif m in ABOVE:
                parts.append((rec, cx - (x0 + x1) / 2, top - y0))
                if m == 0x0302:
                    circumflex = (cx + (x1 - x0) / 2, top)
                top += (y1 - y0) + STACK_GAP
            elif m == 0x0323:
                parts.append((rec, cx - (x0 + x1) / 2, by0 - BELOW_GAP - y1))
            elif m == 0x0327:
                parts.append((rec, cx - (x0 + x1) / 2, by0 + 40 - y1))
            elif m == 0x0328:
                parts.append((rec, bx1 - 40 - x1, by0 + 40 - y1))
            elif m == 0x031B:
                parts.append((rec, bx1 - 150 - x0, by1 - 170 - y0))
        return self.compose(name, parts)

    def stroked(self, base, left, right, rise, stroke=120):
        # A bar through the stem, from `left` units left of its middle to `right` right of it, rising `rise`.
        name = self.cmap[ord(base)]
        bx0, by0, _, by1 = bounds(self.outline(name))
        stem, mid = bx0 + STEM_MIDDLE, (by0 + by1) / 2
        return self.compose(name, [(capsule(stem - left, mid - rise / 2, stem + right, mid + rise / 2, stroke), 0, 0)])

    def apostrophe(self, base):
        # L-caron takes its caron as an apostrophe beside the stem, as Slovak writes it.
        name = self.cmap[ord(base)]
        bx0, _, _, by1 = bounds(self.outline(name))
        rec = self.outline('quotesingle', (0.75, 0, 0, 0.75))
        x0, _, _, y1 = bounds(rec)
        return self.compose(name, [(rec, bx0 + 260 - x0, by1 - y1)])

    def inverted(self, mark):
        # Turned upside down, hanging as far below the line as it stood above it.
        name = self.cmap[ord(mark)]
        rec = self.outline(name, (-1, 0, 0, -1))
        x0, y0, _, _ = bounds(rec)
        bx0, by0, _, _ = bounds(self.outline(name))
        out = RecordingPen()
        rec.replay(TransformPen(out, (1, 0, 0, 1, bx0 - x0, by0 - 190 - y0)))
        return out, self.glyphs[name].width

    def build(self, key):
        if key == 'Ľ':
            return self.apostrophe('L')
        if key == 'Ł':
            return self.stroked('L', 110, 250, 170)
        if key == 'Đ':
            return self.stroked('D', 110, 180, 0)
        if key == '¡':
            return self.inverted('!')
        if key == '¿':
            return self.inverted('?')
        return self.letter(key)


def add_glyph(font, name, rec, width):
    cff = font['CFF '].cff
    top = cff.topDictIndex[0]
    private = top.Private
    pen = T2CharStringPen(None if width == private.defaultWidthX else width - private.nominalWidthX, None)
    rec.replay(pen)
    charstring = pen.getCharString(private=private, globalSubrs=cff.GlobalSubrs)
    font.setGlyphOrder(font.getGlyphOrder() + [name])
    top.charset.append(name)
    charstrings = top.CharStrings
    charstrings.charStringsIndex.append(charstring)
    charstrings.charStrings[name] = len(charstrings.charStringsIndex) - 1
    box = bounds(rec)
    font['hmtx'][name] = (width, int(round(box[0])) if box else 0)


def wanted(cmap):
    # Every letter in the ranges, by the capital it draws as; the code points each one is mapped from.
    keys = {}
    for cp in list(range(0xC0, 0x250)) + list(range(0x1EA0, 0x1EFA)):
        ch = chr(cp)
        if cp in cmap or unicodedata.category(ch) not in ('Lu', 'Ll'):
            continue
        key = ch.upper() if len(ch.upper()) == 1 else ch
        keys.setdefault(key, []).append(cp)
    for ch in '¡¿':
        if ord(ch) not in cmap:
            keys[ch] = [ord(ch)]
    return keys


def main():
    parser = argparse.ArgumentParser(description=__doc__.split('\n')[0])
    parser.add_argument('--from', dest='source', default=FONT, help='the font to extend (default: the shipped one)')
    parser.add_argument('--out', default=FONT)
    args = parser.parse_args()

    font = TTFont(args.source)
    builder = Builder(font)
    added = mapped = 0
    tables = [t for t in font['cmap'].tables if t.isUnicode()]
    for key, cps in wanted(builder.cmap).items():
        made = builder.build(key)
        if made is None:
            continue
        name = 'uni%04X' % ord(key)
        add_glyph(font, name, *made)
        for table in tables:
            for cp in cps:
                table.cmap[cp] = name
        added += 1
        mapped += len(cps)
    if 0xA0 not in builder.cmap:
        for table in tables:
            table.cmap[0xA0] = table.cmap[0x20]
        mapped += 1
    if not mapped:
        print('nothing to add: every letter is already in', args.source)
        return
    font.recalcTimestamp = False
    font.save(args.out)
    print(f'added {added} glyphs for {mapped} code points to {args.out}')


if __name__ == '__main__':
    main()
