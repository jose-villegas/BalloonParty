"""Cuts svg/characters.svg (百元店) into one SVG per character, so logo.html can hang each on its own.

The three stand in a row with clear space between them; each cut falls in the middle of that space, at x 626 and
1332 of the traced art. Each piece keeps the whole drawing and shows only its own part through its viewBox, so
nothing of the art is redrawn. Run it again after retracing the characters.

    python3 Tools/art/studio_logo/split_characters.py
"""
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, "svg", "characters.svg")
CUTS = [("characters_bai", 0, 626), ("characters_yuan", 626, 1332), ("characters_dian", 1332, None)]


def main():
    with open(SOURCE, "rb") as f:
        text = f.read().decode("utf-8")
    head = re.search(r"<svg[^>]*>", text)
    width = float(re.search(r'width="([\d.]+)"', head.group(0)).group(1))
    height = float(re.search(r'height="([\d.]+)"', head.group(0)).group(1))
    body = text[head.end():]
    for name, x0, x1 in CUTS:
        x1 = width if x1 is None else x1
        w = x1 - x0
        svg = (f'<svg version="1.1" xmlns="http://www.w3.org/2000/svg" width="{w:g}" height="{height:g}" '
               f'viewBox="{x0:g} 0 {w:g} {height:g}">')
        with open(os.path.join(HERE, "svg", name + ".svg"), "wb") as f:
            f.write((svg + body).encode("utf-8"))
        print(name, f"{w:g} x {height:g}")


if __name__ == "__main__":
    main()
