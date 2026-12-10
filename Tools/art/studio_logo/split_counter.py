"""Splits the counter's DIÀN panel off as a sign of its own, so it can flip in after the side signs.

pieces/counter_dian.png -> pieces/counter.png (the counter, its panel blank) and pieces/counter_sign.png (the panel,
outline and all, with DIÀN on it). Both keep the picture's size, so the sign sits where it was painted. The panel's
grain runs along it, so where the letters were is filled from the same row of the panel to one side of them.

    python -P split_counter.py
"""
import pathlib

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = pathlib.Path(__file__).resolve().parent
PIECES = HERE / "pieces"

# The panel in the picture: its dark outline's outer edge, and the plank inside it.
OUTLINE = (341, 239, 1827, 584)
PLANK = (362, 259, 1807, 566)
# Columns of the plank either side of the letters hold the same grain; a letter pixel takes the pixel this far along.
SHIFT = 700
# The smallest stroke, in pixels: the accent over the A is the smallest, at a few thousand.
MIN_STROKE = 800
# How far either side of the letters the fill blends into the plank, in pixels.
FEATHER = 30


def main():
    image = np.asarray(Image.open(PIECES / "counter_dian.png").convert("RGBA")).copy()
    r, g, b = (image[..., i].astype(int) for i in range(3))
    x0, y0, x1, y1 = PLANK
    plank = np.zeros(r.shape, bool)
    plank[y0:y1, x0:x1] = True
    # The letters' red, the strokes alone (the grain has flecks of a like colour), and the soft edge round them.
    red = plank & (r > 90) & (g < 80) & (b < 70)
    labels, count = ndimage.label(red)
    sizes = ndimage.sum(red, labels, range(1, count + 1))
    letters = np.isin(labels, 1 + np.nonzero(sizes >= MIN_STROKE)[0])
    letters = ndimage.binary_dilation(letters, iterations=4) & plank
    ys, xs = np.nonzero(letters)
    # The plank is shaded a little round the letters, so the whole band they stand in is filled, not the strokes
    # alone: its left half from the grain to its right, its right half from the grain to its left. The rows stay the
    # same rows, so the grain runs on across the band's top and bottom; its sides and middle are feathered.
    left, right = xs.min() - FEATHER, xs.max() + FEATHER
    middle = (left + right) // 2
    columns = np.arange(left, right)
    sources = np.where(columns < middle, columns + SHIFT, columns - SHIFT)
    if sources.min() < x0 or sources.max() >= x1 or letters[:, sources].any():
        raise SystemExit("SHIFT reaches past the plank or into the letters: measure the panel again")

    rows = slice(y0, y1)
    original = image[rows, left:right].astype(float)
    from_right = image[rows, columns + SHIFT].astype(float)
    from_left = image[rows, columns - SHIFT].astype(float)
    ramp = lambda d: np.clip(d / FEATHER, 0, 1)[None, :, None]
    # How much of the fill shows (0 at the band's edges), and how much of it comes from the right-hand grain.
    fill = ramp(np.minimum(columns - left, right - 1 - columns))
    take_right = 1 - ramp(columns - (middle - FEATHER // 2))
    filled = take_right * from_right + (1 - take_right) * from_left
    blank = image.copy()
    blank[rows, left:right] = np.round(fill * filled + (1 - fill) * original).astype(np.uint8)
    Image.fromarray(blank).save(PIECES / "counter.png")

    sign = np.zeros_like(image)
    ox0, oy0, ox1, oy1 = OUTLINE
    sign[oy0:oy1, ox0:ox1] = image[oy0:oy1, ox0:ox1]
    sign[oy0:oy1, ox0:ox1, 3] = 255
    Image.fromarray(sign).save(PIECES / "counter_sign.png")
    print(f"letters x {xs.min()}..{xs.max()}, y {ys.min()}..{ys.max()}; sign {OUTLINE}")


if __name__ == "__main__":
    main()
