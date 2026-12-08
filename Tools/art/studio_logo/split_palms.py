"""Splits the two palm trees out of the window scene, so the logo can swing them.

The palms are drawn with thick dark outlines over a scene of plain horizontal bands (sky, sea, sand). Everything the
outlines enclose, with the outlines themselves, is palm; the open scene is what joins up with the picture's border
without crossing an outline. The scene behind each palm is filled again row by row, blending across from the scene
on either side, and the palms' fronds where they reach past the scene's edge leave nothing behind.

Reads pieces/window_scene_palms.png; writes pieces/window_scene.png, pieces/palm_left.png and pieces/palm_right.png,
all the size of the source so they sit on it pixel for pixel.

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
