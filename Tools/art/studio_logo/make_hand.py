"""Cuts the tag hand out of the capybara reference for the logo's tag arm, mirrored to the right-facing body.

The reference holds the tag in its left-side hand, seen from the palm: the thumb up in front of the tag, the fingers
curled under it. That hand, its cuff and the tag are cut out of refs/capybara_reference.png at the cuff's sleeve-side
edge, the background flooded away from the crop's border, and the cutout mirrored. Mirroring reverses the price, so the
tag's face is painted over and "100" set on it again, reading left to right along the tag. Writes
pieces/capybara_hand.png, scaled up for the tracer.

    python make_hand.py
"""
import pathlib

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageOps
from scipy import ndimage

HERE = pathlib.Path(__file__).resolve().parent
SRC = HERE / "refs" / "capybara_reference.png"
DST = HERE / "pieces" / "capybara_hand.png"
FONT = pathlib.Path("C:/Windows/Fonts/ARLRDBD.TTF")

# The crop, in reference pixels, and the cut across the sleeve just past the cuff (two points on it, in the crop).
CROP = (20, 160, 340, 520)
CUT = ((225, 355), (308, 245))
# Darker than this is outline, which the background flood stops at.
INK_LUMA = 95
SCALE = 3
# The tag's long side is this many degrees off level in the cutout; turned level about this point (crop pixels), the
# old price sits inside the PATCH box and the new one is set to fill the TEXT box.
TAG_TILT = 40
TAG_CENTRE = (179, 137)
PATCH = (97, 94, 254, 194)
# The patch's edge fades over this many crop pixels, into the face's own shading.
PATCH_FADE = 4
TEXT = (105, 110, 237, 178)
PRICE_INK = (102, 26, 5)
# The price's strokes are thickened by this fraction of its height, to match the reference's heavy figures.
PRICE_WEIGHT = 0.05


def luma(rgb):
    return rgb[..., 0] * 0.299 + rgb[..., 1] * 0.587 + rgb[..., 2] * 0.114


def cutout():
    rgb = np.array(Image.open(SRC).convert("RGB").crop(CROP)).astype(float)
    h, w = rgb.shape[:2]
    ys, xs = np.mgrid[0:h, 0:w]
    (x0, y0), (x1, y1) = CUT
    # The side of the cut the hand is on: negative cross product, as the crop's top-left corner is.
    side = (x1 - x0) * (ys - y0) - (y1 - y0) * (xs - x0)
    keep_side = side < 0
    ink = luma(rgb) < INK_LUMA
    open_area = ~ink & keep_side
    labels, _ = ndimage.label(open_area)
    border = set(np.unique(np.concatenate([labels[0], labels[-1], labels[:, 0], labels[:, -1]]))) - {0}
    background = np.isin(labels, list(border)) | ~keep_side
    obj = ~background
    # Keep only the piece holding the tag's middle, dropping outlines of other things that touch the crop.
    parts, _ = ndimage.label(obj)
    obj = parts == parts[110, 130]
    # Holes the tag's string loop closes around show the sea through them.
    sea = (rgb[..., 2] > rgb[..., 0] + 10) & obj
    obj &= ~sea
    obj = ndimage.binary_fill_holes(obj) & ~sea
    # The cut leaves a sliver of the reference's sleeve before the cuff, with its outline; trim the cutout back to
    # where that ends, so the cuff sits straight on the logo's own sleeve.
    depth = -side / np.hypot(x1 - x0, y1 - y0)
    sleeve = obj & (rgb[..., 0] > 190) & (rgb[..., 1] > 50) & (rgb[..., 1] < 150) & (rgb[..., 2] < 90)
    trim = np.percentile(depth[sleeve], 99) + 1 if sleeve.any() else 0
    obj &= depth > trim
    print(f"trimmed {trim:.1f} crop pixels off the cut")
    return rgb, obj


def price_patch(image):
    """The tag's face with "100" on it, drawn level, then turned to lie along the tag."""
    k = SCALE
    centre = (TAG_CENTRE[0] * k, TAG_CENTRE[1] * k)
    level = np.array(image.rotate(-TAG_TILT, resample=Image.BICUBIC, center=centre).convert("RGB")).astype(float)
    x0, y0, x1, y1 = (v * k for v in PATCH)
    face = level[y0:y1, x0:x1].reshape(-1, 3)
    cream = tuple(int(v) for v in np.median(face[luma(face[None])[0] > 200], axis=0))
    shape = Image.new("L", image.size, 0)
    ImageDraw.Draw(shape).rounded_rectangle((x0, y0, x1, y1), radius=10 * k, fill=255)
    shape = shape.filter(ImageFilter.MinFilter(2 * PATCH_FADE * k + 1)).filter(ImageFilter.GaussianBlur(PATCH_FADE * k))
    patch = Image.new("RGBA", image.size, cream + (255,))
    patch.putalpha(shape)
    tx0, ty0, tx1, ty1 = (v * k for v in TEXT)
    # Size the type to the old price's height, then squeeze it to its width if it runs longer.
    font = ImageFont.truetype(str(FONT), 100)
    box = font.getbbox("100")
    scale = (ty1 - ty0) / (box[3] - box[1])
    font = ImageFont.truetype(str(FONT), round(100 * scale))
    weight = round(PRICE_WEIGHT * (ty1 - ty0))
    box = font.getbbox("100", stroke_width=weight)
    word = Image.new("RGBA", (box[2] - box[0], box[3] - box[1]), (0, 0, 0, 0))
    ImageDraw.Draw(word).text((-box[0], -box[1]), "100", font=font, fill=PRICE_INK + (255,),
                              stroke_width=weight, stroke_fill=PRICE_INK + (255,))
    width = min(word.width, tx1 - tx0)
    word = word.resize((width, ty1 - ty0), Image.LANCZOS)
    patch.alpha_composite(word, (round((tx0 + tx1 - width) / 2), ty0))
    return patch.rotate(TAG_TILT, resample=Image.BICUBIC, center=centre)


def main():
    rgb, obj = cutout()
    image = Image.fromarray(np.dstack([rgb, obj * 255.0]).astype(np.uint8))
    image = image.resize((image.width * SCALE, image.height * SCALE), Image.LANCZOS)
    image = ImageOps.mirror(image)
    patch = price_patch(image)
    # The patch lies inside the tag, so the tag's own alpha stays as it is.
    alpha = image.getchannel("A")
    image.alpha_composite(patch)
    image.putalpha(alpha)
    image.save(DST)


if __name__ == "__main__":
    main()
