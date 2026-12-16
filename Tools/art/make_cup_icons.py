"""Draws the cups of the launch screen's top-scores ribbons, gold, silver and bronze side by side in one atlas
that `Editor/CupIconSpriteAssetBuilder` turns into the `CupIcons` TextMeshPro sprite asset. A ribbon's line
starts with its cup: `<sprite="CupIcons" name="Gold">`.

Each is the same trophy in its own metal: a bowl with two handles on a stem and a foot, flat colour with a
shaded side and a glint, inside a dark outline so it stands off the cloth. Drawn at 8x and scaled down, so the
edges are soft.

Usage: python3 Tools/art/make_cup_icons.py Assets/Sprites/UI/CupIcons/cup_icons.png
"""
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

CELL = 128
SS = 8
OUTLINE = 0.034
METALS = {
    "Gold": ((255, 205, 56), (226, 146, 22), (255, 246, 190), (92, 48, 8)),
    "Silver": ((222, 229, 238), (154, 166, 184), (255, 255, 255), (52, 60, 80)),
    "Bronze": ((226, 142, 84), (172, 88, 42), (255, 212, 170), (80, 34, 12)),
}


def _scaled(points):
    return [(x * CELL * SS, y * CELL * SS) for x, y in points]


def _curve(p0, p1, p2, n=24):
    # A quadratic curve from p0 to p2, pulled toward p1.
    out = []
    for i in range(n + 1):
        t = i / n
        out.append(tuple((1 - t) ** 2 * a + 2 * t * (1 - t) * b + t * t * c for a, b, c in zip(p0, p1, p2)))
    return out


def _bowl():
    left = _curve((0.25, 0.13), (0.26, 0.50), (0.45, 0.60))
    right = [(1 - x, y) for x, y in reversed(left)]
    return left + right


def _mask(paint):
    mask = Image.new("L", (CELL * SS, CELL * SS), 0)
    paint(ImageDraw.Draw(mask))
    return mask


def _handles(draw):
    width = 0.062 * CELL * SS
    for side in (0, 1):
        points = _curve((0.28, 0.21), (0.01, 0.17), (0.10, 0.33)) + _curve((0.10, 0.33), (0.16, 0.46), (0.34, 0.47))
        points = _scaled([(1 - x, y) if side else (x, y) for x, y in points])
        for x, y in points:
            draw.ellipse((x - width / 2, y - width / 2, x + width / 2, y + width / 2), fill=255)


def _cup(draw):
    draw.polygon(_scaled(_bowl()), fill=255)
    draw.rounded_rectangle(_scaled([(0.215, 0.085)])[0] + _scaled([(0.785, 0.175)])[0], 0.04 * CELL * SS, fill=255)
    draw.polygon(_scaled([(0.45, 0.57), (0.55, 0.57), (0.56, 0.76), (0.44, 0.76)]), fill=255)
    draw.rounded_rectangle(_scaled([(0.36, 0.71)])[0] + _scaled([(0.64, 0.80)])[0], 0.03 * CELL * SS, fill=255)
    draw.rounded_rectangle(_scaled([(0.27, 0.79)])[0] + _scaled([(0.73, 0.925)])[0], 0.035 * CELL * SS, fill=255)


def _shade(draw):
    draw.rectangle(_scaled([(0.57, 0.0)])[0] + _scaled([(1.0, 1.0)])[0], fill=255)


def _glint(draw):
    draw.line(_scaled(_curve((0.345, 0.225), (0.35, 0.40), (0.43, 0.50))), fill=255, width=int(0.055 * CELL * SS),
              joint="curve")


def _cell(metal):
    face, shade, glint, outline = METALS[metal]
    handles, cup = _mask(_handles), _mask(_cup)
    whole = ImageChops.lighter(handles, cup)
    grown = whole.filter(ImageFilter.GaussianBlur(OUTLINE * CELL * SS * 0.8)).point(lambda v: 255 if v > 14 else 0)
    cell = Image.new("RGBA", whole.size, outline + (0,))
    cell.paste(outline + (255,), mask=grown)
    cell.paste(shade + (255,), mask=handles)
    cell.paste(face + (255,), mask=cup)
    cell.paste(shade + (255,), mask=ImageChops.darker(cup, _mask(_shade)))
    cell.paste(glint + (255,), mask=ImageChops.darker(cup, _mask(_glint)))

    # The rim stands off the bowl by a line of the shaded metal under it.
    line = _mask(lambda d: d.rectangle(_scaled([(0.0, 0.175)])[0] + _scaled([(1.0, 0.20)])[0], fill=255))
    cell.paste(outline + (255,), mask=ImageChops.darker(cup, line).point(lambda v: v * 5 // 10))
    return cell.resize((CELL, CELL), Image.LANCZOS)


def main():
    atlas = Image.new("RGBA", (CELL * len(METALS), CELL), (0, 0, 0, 0))
    for i, metal in enumerate(METALS):
        atlas.paste(_cell(metal), (i * CELL, 0))

    path = Path(sys.argv[1])
    path.parent.mkdir(parents=True, exist_ok=True)
    atlas.save(path)


if __name__ == "__main__":
    main()
