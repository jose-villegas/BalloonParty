"""Splits the two palm trees and the sun out of the window scene, so the logo can swing the palms and set the sun.

The palms are drawn with thick dark outlines over a scene of plain horizontal bands (sky, sea, sand). Everything the
outlines enclose, with the outlines themselves, is palm; the open scene is what joins up with the picture's border
without crossing an outline. The scene behind each palm is filled again row by row, blending across from the scene
on either side, and the palms' fronds where they reach past the scene's edge leave nothing behind.

The sun is a flat yellow disc with fine horizontal streaks, its bottom under the horizon. The sky behind it is filled
again from the sky either side, mirrored across the sun's edge so its streaks run on; the sun becomes a whole disc of
its own, its painted part kept and the rest (under the horizon, and its soft edge) tiled from the paint inside it.

Reads pieces/window_scene_palms.png; writes pieces/window_scene.png, pieces/palm_left.png, pieces/palm_right.png and
pieces/sun.png, all the size of the source so they sit on it pixel for pixel.

    python split_palms.py
"""
import pathlib

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = pathlib.Path(__file__).resolve().parent
SRC = HERE / "pieces" / "window_scene_palms.png"

# Darker than this is outline (the trunk's ring lines included).
INK_LUMA = 80
# The palms take this much of the soft edge round their outline with them, and the scene is filled again under a
# little more, so no ghost of the outline stays behind when a palm swings.
PALM_GROW = 2
FILL_GROW = 4
# Each side of a gap, the scene is averaged over this many pixels to take the colour it blends from.
SAMPLE = 6
# Outline pieces smaller than this are flecks in the paint, not palm (the base's grass leaves are bigger).
MIN_PIECE = 300
# The palms stand within this far of the picture's sides; nothing nearer the middle is palm.
PALM_REACH = 0.38
# The filled rows are softened up and down by this much, so the blend reads as paint rather than streaks.
FILL_SOFTEN = 2.5
# The view is widened past its painted edges, so it fills the window however wide the storefront's opening is: its
# rounded corners and edge are trimmed by EDGE_TRIM, and it is mirrored outward from there by WIDEN (left and right,
# top, bottom), which keeps the sky, sea and sand bands running on.
EDGE_TRIM = 8
WIDEN = (90, 40, 30)
# The sun: its circle (centre x, y and radius, fitted to the painted disc), the first row of sea under it, and a patch
# well inside the painted disc whose paint is tiled over the parts of the disc that were not painted.
SUN = (761.2, 539.4, 151.9)
SEA_ROW = 510
SUN_PATCH = (680, 430, 840, 505)
# The sky is filled again a little past the sun's edge, over the soft edge it blended into the sky with.
SUN_GROW = 4
# A sky pixel this blue or bluer is a cloud, which the sky behind the sun does not take.
CLOUD_BLUE = 90


def fill_rows(rgb, hole, scene):
    """Fills the hole in each row of the scene from the scene either side of it."""
    out = rgb.copy()
    for y in range(rgb.shape[0]):
        known = scene[y] & ~hole[y]
        gaps = hole[y] & scene[y]
        if not gaps.any() or not known.any():
            continue
        xs = np.nonzero(known)[0]
        for x0, x1 in runs(gaps):
            left = xs[xs < x0][-SAMPLE:]
            right = xs[xs > x1][:SAMPLE]
            a = rgb[y, left].mean(axis=0) if len(left) else None
            b = rgb[y, right].mean(axis=0) if len(right) else None
            a = b if a is None else a
            b = a if b is None else b
            t = np.linspace(0, 1, x1 - x0 + 3)[1:-1, None]
            out[y, x0:x1 + 1] = a * (1 - t) + b * t
    return out


def fill_mirrored(rgb, hole):
    """Fills the hole in each row from the row either side, mirrored across the hole's edges and blended across it,
    so the paint's own texture runs on into the hole. Clouds either side are left out."""
    out = rgb.copy()
    width = rgb.shape[1]
    for y in range(rgb.shape[0]):
        for x0, x1 in runs(hole[y]):
            xs = np.arange(x0, x1 + 1)
            left = rgb[y, np.clip(2 * x0 - 1 - xs, 0, width - 1)]
            right = rgb[y, np.clip(2 * x1 + 1 - xs, 0, width - 1)]
            t = ((xs - x0 + 1) / (x1 - x0 + 2))[:, None]
            plain = rgb[y, max(x0 - 1, 0)] * (1 - t) + rgb[y, min(x1 + 1, width - 1)] * t
            left = np.where(left[:, 2:3] > CLOUD_BLUE, plain, left)
            right = np.where(right[:, 2:3] > CLOUD_BLUE, plain, right)
            out[y, x0:x1 + 1] = left * (1 - t) + right * t
    return out


def mirror_into(v, lo, hi):
    """Folds v back and forth into [lo, hi]."""
    span = hi - lo
    v = np.mod(v - lo, 2 * span)
    return lo + np.where(v > span, 2 * span - v, v)


def sun_piece(image):
    """The sun as a whole disc: the painted part where it is clear of the edge and the horizon, the rest tiled from
    the patch inside it."""
    cx, cy, radius = SUN
    h, w = image.shape[:2]
    ys, xs = np.mgrid[0:h, 0:w]
    dist = np.hypot(xs - cx, ys - cy)
    x0, y0, x1, y1 = SUN_PATCH
    tiled = image[mirror_into(ys, y0, y1), mirror_into(xs, x0, x1)]
    painted = (dist < radius - SUN_GROW) & (ys < SEA_ROW - 3)
    piece = np.where(painted[..., None], image, tiled)
    piece[..., 3] = (np.clip(radius - dist + 0.5, 0, 1) * 255).astype(np.uint8)
    return piece


def runs(mask):
    """The [start, end] of each run of True in a row."""
    edges = np.diff(np.concatenate([[0], mask.astype(int), [0]]))
    return zip(np.nonzero(edges == 1)[0], np.nonzero(edges == -1)[0] - 1)


def main():
    image = np.array(Image.open(SRC).convert("RGBA"))
    rgb = image[..., :3].astype(float)
    opaque = image[..., 3] >= 128
    luma = rgb[..., 0] * 0.299 + rgb[..., 1] * 0.587 + rgb[..., 2] * 0.114
    ink = opaque & (luma < INK_LUMA)
    labels, _ = ndimage.label(~ink)
    border = np.unique(np.concatenate([labels[0], labels[-1], labels[:, 0], labels[:, -1]]))
    open_scene = np.isin(labels, border[border > 0])
    palms = opaque & ~open_scene
    # Flecks of outline out in the scene are not palm: keep the pieces of some size, out at the sides.
    parts, count = ndimage.label(palms)
    sizes = ndimage.sum(palms, parts, range(1, count + 1))
    palms = np.isin(parts, 1 + np.nonzero(sizes > MIN_PIECE)[0])
    columns = np.arange(image.shape[1])
    sides = (columns < image.shape[1] * PALM_REACH) | (columns > image.shape[1] * (1 - PALM_REACH))
    palms &= sides[None, :]
    # The grass at the palms' feet has gaps in its outline, so its green can join the open scene; but the scene has no
    # green of its own, so leaf colour out at the sides is palm too: green up to yellow-green, with little blue (the
    # sea and the foam have plenty; the sand, sun and sky are redder).
    green = opaque & (rgb[..., 1] >= rgb[..., 0] - 10) & (rgb[..., 1] > rgb[..., 2] + 60)
    palms |= green & sides[None, :]
    # Flecks of that colour out in the scene are not palm either.
    parts, count = ndimage.label(palms)
    sizes = ndimage.sum(palms, parts, range(1, count + 1))
    palms = np.isin(parts, 1 + np.nonzero(sizes > MIN_PIECE)[0])
    palms_grown = ndimage.binary_dilation(palms, iterations=PALM_GROW) & opaque
    hole = ndimage.binary_dilation(palms, iterations=FILL_GROW) & opaque
    # The scene proper is the rectangle the open scene fills (the rows and columns with some open scene in them; past
    # it only palm reaches); past it, the palms leave nothing.
    open_paint = opaque & ~hole
    rows = np.nonzero(open_paint.mean(axis=1) > 0.1)[0]
    cols = np.nonzero(open_paint.mean(axis=0) > 0.1)[0]
    ys, xs = rows, cols
    scene = np.zeros_like(opaque)
    scene[rows.min():rows.max() + 1, cols.min():cols.max() + 1] = True
    scene &= opaque | hole
    filled = fill_rows(rgb, hole, scene)
    soft = np.dstack([ndimage.gaussian_filter1d(filled[..., c], FILL_SOFTEN, axis=0) for c in range(3)])
    filled = np.where((hole & scene)[..., None], soft, filled)
    cx, cy, radius = SUN
    ys_, xs_ = np.mgrid[0:image.shape[0], 0:image.shape[1]]
    sun_hole = (np.hypot(xs_ - cx, ys_ - cy) < radius + SUN_GROW) & (ys_ < SEA_ROW)
    filled = fill_mirrored(filled, sun_hole)
    Image.fromarray(sun_piece(image)).save(HERE / "pieces" / "sun.png")
    top, bottom = rows.min() + EDGE_TRIM, rows.max() - EDGE_TRIM
    left, right = cols.min() + EDGE_TRIM, cols.max() - EDGE_TRIM
    side, above, below = WIDEN
    view = filled[top:bottom + 1, left:right + 1]
    view = np.pad(view, ((above, below), (side, side), (0, 0)), mode="symmetric")
    out = np.zeros_like(image)
    out[top - above:bottom + 1 + below, left - side:right + 1 + side, :3] = view
    out[top - above:bottom + 1 + below, left - side:right + 1 + side, 3] = 255
    Image.fromarray(out).save(HERE / "pieces" / "window_scene.png")
    middle = image.shape[1] // 2
    for name, side in (("palm_left", np.arange(image.shape[1]) < middle),
                       ("palm_right", np.arange(image.shape[1]) >= middle)):
        mask = palms_grown & side[None, :]
        piece = image.copy()
        piece[..., 3] = np.where(mask, image[..., 3], 0)
        Image.fromarray(piece).save(HERE / "pieces" / f"{name}.png")
        py, px = np.nonzero(mask)
        print(f"{name}: x {px.min()}-{px.max()}, y {py.min()}-{py.max()}")
    print(f"scene: x {xs.min()}-{xs.max()}, y {ys.min()}-{ys.max()}")


if __name__ == "__main__":
    main()
