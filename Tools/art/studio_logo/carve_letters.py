"""Carves the signs' painted lettering into their wood.

The generated signs have their letters painted on in dark red. Here the letters become a recess cut into the board:
the wood is filled in again under them along its grain (mirrored across each letter from the wood either side, so the
streaks run on), and the letters' shape becomes a height field, sloped walls down to a flat floor. Its normals, lit
from the upper left, light the walls facing the light and shade the ones facing away; the lip on the light's side
casts a shadow across the floor; and the floor is the wood stained dark, its grain still showing.

Reads pieces/<name>_painted.png; writes pieces/<name>.png, for each sign below.

    python carve_letters.py
"""
import pathlib

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = pathlib.Path(__file__).resolve().parent
# Each sign, with the way its grain runs.
SIGNS = {"top_sign": "across", "counter": "across", "left_sign": "down", "right_sign": "down"}

# The letters' red: redder and darker than the frames' browns.
LETTER_RED_MIN = 100
LETTER_GREEN_MAX = 32
LETTER_BLUE_MAX = 20
# Painted pieces of that red smaller than this are flecks, not letters (the smallest accent is about 2600 pixels).
MIN_LETTER = 2000
# Brush streaks inside a stroke that missed the red are filled in, up to this size; a letter's own holes (the inside
# of an O or a D) are bigger.
MAX_STREAK = 1500
# The letters' dark outline, up to this far out, is carved away with them, and this much past it of soft edge.
OUTLINE_REACH = 10
OUTLINE_LUMA = 70
SOFT_EDGE = 2
# The cut: walls this wide sloping down to the floor, this deep (both in picture pixels).
WALL = 18
DEPTH = 9
# The letters' hard edge is softened this much before the cut is shaped from it, so the walls run smooth.
EDGE_SMOOTH = 2.5
# The light, from the upper left and in front (x right, y down, z out of the board).
LIGHT = np.array([-0.45, -0.65, 0.62])
# The floor: the wood stained this dark (per channel), and shadowed this much where the lip hides it from the light.
STAIN = np.array([0.55, 0.32, 0.24])
# The grain shows stronger on the cut floor, as end grain takes stain darker: its streaks are deepened this much.
GRAIN = 2.2
SHADOW = 0.45
# A thin line where the cut leaves the face, as the rest of the art is outlined.
LIP_LINE = 2.5
LIP_DARK = 0.55
# Each side of a letter, the wood is read from this many pixels in, mirrored, to fill the letter's place.
SAMPLE_SOFTEN = 1.5


def letters(rgba):
    """The lettering: its red, the brush streaks inside it, its outline and soft edge."""
    r, g, b, a = (rgba[..., i].astype(int) for i in range(4))
    red = (a > 200) & (r > LETTER_RED_MIN) & (g < LETTER_GREEN_MAX) & (b < LETTER_BLUE_MAX)
    parts, count = ndimage.label(red)
    sizes = ndimage.sum(red, parts, range(1, count + 1))
    red = np.isin(parts, 1 + np.nonzero(sizes >= MIN_LETTER)[0])
    red = ndimage.binary_closing(red, iterations=2)
    holes = ndimage.binary_fill_holes(red) & ~red
    parts, count = ndimage.label(holes)
    sizes = ndimage.sum(holes, parts, range(1, count + 1))
    red |= np.isin(parts, 1 + np.nonzero(sizes <= MAX_STREAK)[0])
    luma = 0.299 * r + 0.587 * g + 0.114 * b
    outline = (luma < OUTLINE_LUMA) & ndimage.binary_dilation(red, iterations=OUTLINE_REACH)
    shape = red | outline
    return ndimage.binary_dilation(shape, iterations=SOFT_EDGE) & (a > 200), shape


def fill_along_grain(rgb, hole):
    """Fills the hole in each row from the wood either side, mirrored across its edges and blended across it."""
    out = rgb.copy()
    width = rgb.shape[1]
    for y in range(rgb.shape[0]):
        row = hole[y]
        if not row.any():
            continue
        edges = np.diff(np.concatenate([[0], row.astype(int), [0]]))
        for x0, x1 in zip(np.nonzero(edges == 1)[0], np.nonzero(edges == -1)[0] - 1):
            xs = np.arange(x0, x1 + 1)
            li = np.clip(2 * x0 - 1 - xs, 0, width - 1)
            ri = np.clip(2 * x1 + 1 - xs, 0, width - 1)
            t = ((xs - x0 + 1) / (x1 - x0 + 2))[:, None]
            plain = out[y, max(x0 - 1, 0)] * (1 - t) + rgb[y, min(x1 + 1, width - 1)] * t
            # Where a mirrored read lands in another letter, the plain blend across stands in.
            left = np.where(hole[y, li][:, None] & (li >= x0)[:, None], plain, out[y, li])
            right = np.where(hole[y, ri][:, None], plain, rgb[y, ri])
            out[y, x0:x1 + 1] = left * (1 - t) + right * t
    return out


def carve(rgba, grain):
    rgb = rgba[..., :3].astype(float)
    hole, shape = letters(rgba)
    if grain == "down":
        wood = fill_along_grain(rgb.transpose(1, 0, 2), hole.T).transpose(1, 0, 2)
    else:
        wood = fill_along_grain(rgb, hole)
    # Soften the fill across the grain a little, so the blended rows read as paint rather than lines.
    axis = 0 if grain == "across" else 1
    soft = np.dstack([ndimage.gaussian_filter1d(wood[..., c], SAMPLE_SOFTEN, axis=axis) for c in range(3)])
    wood = np.where(hole[..., None], soft, wood)

    # The cut: the depth below the face, from the letters' edge in.
    inside = ndimage.distance_transform_edt(shape) - ndimage.distance_transform_edt(~shape)
    inside = ndimage.gaussian_filter(inside, EDGE_SMOOTH)
    u = np.clip(inside / WALL, 0, 1)
    depth = DEPTH * u * u * (3 - 2 * u)
    height = -depth
    gy, gx = np.gradient(height)
    normal = np.dstack([-gx, -gy, np.ones_like(gx)])
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    light = LIGHT / np.linalg.norm(LIGHT)
    lit = np.clip(normal @ light, 0, None) / light[2]

    # The lip on the light's side hides the floor next to it: a point is in shadow where the face, stepped towards the
    # light by as far as the cut's depth throws a shadow, is still standing above it.
    reach = DEPTH * np.hypot(light[0], light[1]) / light[2]
    step = light[:2] / np.hypot(light[0], light[1])
    raised = ndimage.shift(depth, (-step[1] * reach, -step[0] * reach), order=1, mode="nearest")
    shadow = np.clip((depth - raised) / DEPTH, 0, 1)
    shadow = ndimage.gaussian_filter(shadow, 2)

    luma = wood @ np.array([0.299, 0.587, 0.114])
    mean = ndimage.gaussian_filter(luma, 6)
    grain = np.clip(1 + GRAIN * (luma - mean) / np.maximum(mean, 1), 0.4, 1.6)
    stained = wood * (1 - u[..., None] * (1 - STAIN * grain[..., None]))
    carved = stained * lit[..., None] * (1 - SHADOW * shadow[..., None])
    lip = np.clip(1 - np.abs(inside - 0.5) / LIP_LINE, 0, 1)
    carved *= 1 - (1 - LIP_DARK) * lip[..., None]
    out = np.where(hole[..., None], carved, rgb)
    result = rgba.copy()
    result[..., :3] = np.clip(out, 0, 255).astype(np.uint8)
    return result


def main():
    for name, grain in SIGNS.items():
        rgba = np.array(Image.open(HERE / "pieces" / f"{name}_painted.png").convert("RGBA"))
        Image.fromarray(carve(rgba, grain)).save(HERE / "pieces" / f"{name}.png")
        print(name)


if __name__ == "__main__":
    main()
