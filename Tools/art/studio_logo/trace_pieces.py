"""Traces each piece of the studio logo (pieces/*.png) into an SVG (svg/*.svg).

The alpha is made hard first and specks are dropped, so the tracer sees one clean shape per piece rather than a soft
fringe it would turn into stray paths. Needs Pillow and vtracer (pip install vtracer).

    python trace_pieces.py            # every piece
    python trace_pieces.py capybara_body macaw_body
"""
import pathlib
import sys

import vtracer
from PIL import Image, ImageFilter

HERE = pathlib.Path(__file__).resolve().parent
PIECES = HERE / "pieces"
OUT = HERE / "svg"
WORK = HERE / "svg" / ".work"

ALPHA_CUT = 128
# Sources for other pieces, never drawn themselves (close_shoulder.py, split_palms.py and carve_letters.py make
# pieces from them).
SOURCES = {"capybara_body_open", "window_scene_palms", "counter_painted", "left_sign_painted", "right_sign_painted",
           "top_sign_painted"}
# Pieces whose shading is subtler than the rest keep more of their colours.
FINE = {name: {"color_precision": 8, "layer_difference": 6}
        for name in ("capybara_hand", "counter", "left_sign", "right_sign", "top_sign")}


def harden(src, dst):
    image = Image.open(src).convert("RGBA")
    alpha = image.getchannel("A").point(lambda a: 255 if a >= ALPHA_CUT else 0)
    # An open (min then max) removes specks smaller than the filter without eating into the outline.
    alpha = alpha.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3))
    box = alpha.getbbox()
    image.putalpha(alpha)
    image = image.crop(box)
    image.save(dst)
    return box


def trace(name):
    WORK.mkdir(parents=True, exist_ok=True)
    hard = WORK / f"{name}.png"
    box = harden(PIECES / f"{name}.png", hard)
    config = vtracer.Config()
    config.filter_speckle = 8
    config.color_precision = 6
    config.layer_difference = 16
    config.corner_threshold = 60
    config.path_precision = 2
    for key, value in FINE.get(name, {}).items():
        setattr(config, key, value)
    svg = OUT / f"{name}.svg"
    vtracer.convert_file(str(hard), str(svg), config)
    # A viewBox, so the piece scales to whatever size it is drawn at rather than clipping.
    width, height = box[2] - box[0], box[3] - box[1]
    text = svg.read_text(encoding="utf-8")
    text = text.replace(f'width="{width}" height="{height}"',
                        f'width="{width}" height="{height}" viewBox="0 0 {width} {height}"', 1)
    svg.write_text(text, encoding="utf-8", newline="\n")
    return box


def main():
    names = sys.argv[1:] or sorted(p.stem for p in PIECES.glob("*.png") if p.stem not in SOURCES)
    OUT.mkdir(exist_ok=True)
    for name in names:
        box = trace(name)
        size = (OUT / f"{name}.svg").stat().st_size
        print(f"{name}: crop {box}, {size // 1024} KB")


if __name__ == "__main__":
    main()
