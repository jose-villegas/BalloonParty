"""Closes the sleeve opening on the capybara body's right shoulder, so the tag arm can sit behind the body.

The opening stands out from the body as a stub. It is cut back to a rounded shoulder running from the top of the
shoulder into the body's side below, painted over with the jacket's orange (with the seam shading beside it), and
outlined again along the new edge. Writes pieces/capybara_body.png from pieces/capybara_body_open.png.

    python close_shoulder.py
"""
import pathlib

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = pathlib.Path(__file__).resolve().parent
SRC = HERE / "pieces" / "capybara_body_open.png"
DST = HERE / "pieces" / "capybara_body.png"

# The shoulder's new edge, body pixels: a cubic from the top of the shoulder to the body's side, leaving each along
# the body's own edge there.
EDGE = ((613, 600), (661, 660), (626, 750), (655, 830))
# The opening, and the seam shading down its left side.
LEFT, TOP, BOTTOM = 598, 600, 830
SEAM_LEFT, SEAM_TOP, SEAM_BOTTOM = 584, 676, 800
JACKET = (252, 75, 8)
INK = (58, 14, 2)
OUTLINE = 15


def edge_x(height):
    """The new edge's x on each row from the first point's row to the last's."""
    t = np.linspace(0, 1, 2000)[:, None]
    p = np.array(EDGE, float)
    curve = ((1 - t) ** 3 * p[0] + 3 * (1 - t) ** 2 * t * p[1] + 3 * (1 - t) * t ** 2 * p[2] + t ** 3 * p[3])
    rows = np.arange(height)
    return np.interp(rows, curve[:, 1], curve[:, 0], left=np.inf, right=np.inf)


def main():
    image = np.array(Image.open(SRC).convert("RGBA"))
    h, w = image.shape[:2]
    ys, xs = np.mgrid[0:h, 0:w]
    alpha = image[..., 3] >= 128
    alpha &= ~((xs > edge_x(h)[:, None]) & (xs >= LEFT))
    region = alpha & (xs >= LEFT) & (ys >= TOP) & (ys <= BOTTOM)
    region |= alpha & (xs >= SEAM_LEFT) & (ys >= SEAM_TOP) & (ys <= SEAM_BOTTOM)
    # Distance from each body pixel to the outside, so the outline follows the new edge.
    inside = ndimage.distance_transform_edt(alpha)
    out = image.copy()
    out[region, :3] = JACKET
    out[region & (inside <= OUTLINE), :3] = INK
    out[..., 3] = np.where(alpha, np.maximum(out[..., 3], region * 255), 0)
    Image.fromarray(out).save(DST)


if __name__ == "__main__":
    main()
