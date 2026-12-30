"""Rebuild Lucky Wrap sprites with Python 3, numpy and Pillow. No external artwork."""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

DEST = Path(__file__).resolve().parents[3] / "Assets/Sprites/Balloons/LuckyWrap"
SIZE = 768
Y, X = (np.arange(SIZE) + .5) / SIZE * 2.19 - 1.095, (np.arange(SIZE) + .5) / SIZE * 2.19 - 1.095
x, y = np.meshgrid(X, Y)
r = np.hypot(x, y)


def mix(a, b, t):
    return a + (b - a) * np.clip(t, 0, 1)[..., None]


def bell(t, width):
    return np.exp(-((t / width) ** 2))


def colour(code):
    return np.array(list(bytes.fromhex(code)), float) / 255


def save(name, values, pixels=192):
    image = Image.fromarray(np.uint8(np.clip(values * 255 + .5, 0, 255)))
    image.resize((pixels, pixels), Image.Resampling.LANCZOS).save(DEST / (name + ".png"))


def surface(angle, radius):
    u = (x * np.cos(angle) + y * np.sin(angle)) / radius
    v = (y * np.cos(angle) - x * np.sin(angle)) / radius
    z = np.sqrt(np.clip(1 - (r / radius) ** 2, 0, 1))
    return u, v, z


def foil(u, v, gold, raised):
    # Broad sky reflection with a narrow horizon, crimped edges and a rolled lip.
    stops = (.0, .08, .19, .23, .27, .47, .51, .55, .72, .74, .81, 1.)
    tones = ("784117 914713 ffd044 fff3aa ffca42 d47223 9f5019 f69c20 ffe681 fff6c0 f6b327 895227"
             if gold else "334167 6679a4 c2e8ff ffffff d6eeff 96acdf 5f72a6 9fb5df e1f6ff ffffff adcaed 556d99")
    ramp = np.array([colour(s) for s in tones.split()])
    a = (u + 1) * .5 + .025 * v
    face = np.stack([np.interp(a, stops, channel) for channel in ramp.T], axis=-1)
    if not raised:
        face = mix(face, ramp[5], .37)
    # Keep a low-contrast reflected environment. The shader lights both lips and casts the shadow.
    return mix(face, ramp[5], .28)


def gift():
    turns = [(.14, -1.47, .245, True), (-.13, 1.16, .33, False),
             (-.31, -1.07, .23, False), (.35, .67, .23, True),
             (.22, -.78, .24, True), (-.24, .39, .24, False),
             (-.22, -.45, .205, False), (.22, .024, .20, True),
             (.14, -.12, .174, True), (-.135, -.258, .106, False),
             (np.pi / 4, -.21, .18, False), (-np.pi / 4, -.21, .18, True)]
    body = np.broadcast_to(colour("592385"), (SIZE, SIZE, 3)).copy()
    mask = r <= 1
    normals = np.stack((x, -y, np.zeros_like(x)), axis=-1)
    for i, (angle, latitude, width, gold) in enumerate(turns):
        raised = i >= 10
        radius = 1.052 + .026 * (i - 10) if raised else 1.002 + i * .003
        u, across, z = surface(angle, radius)
        tilt = .21 if raised else .26 + .095 * np.cos(i * 3.1)
        lat = np.arcsin(np.clip(across * np.cos(tilt) - z * np.sin(tilt), -1, 1))
        offset = 0 if raised else .011 * np.sin(7 * u + i * 4) + .007 * np.sin(12 * u + i * 1.7)
        v = (lat - latitude + offset) / (width if raised else width * 1.09 * (1 + .067 * np.sin(6 * u + i)))
        active = (r < radius) & (abs(v) < 1)
        mask |= active
        body = mix(body, colour("1b0c2b"), .17 * bell(abs(v) - 1, .11) * (r < radius))
        crease = u - (.59 if i % 2 else -.61) + (.09 if gold else -.085) * v
        fold = np.clip((abs(v) - .18) * 1.44, 0, 1)
        face = foil(u + (.06 * np.sin(4 * u + 2 * i) if not raised else 0), v, gold, raised)
        body[active] = face[active] * (1 if raised else .85)
        # Tip the normal independently at each overlapping edge; blue holds peel order.
        lean = .16 * v + .72 * np.sign(v) * np.clip((abs(v) - .6) / .35, 0, 1)
        ridge = .28 * fold * (bell(crease, .02) - bell(crease - .027, .02))
        nx = x / radius - lean * np.sin(angle) + ridge * np.cos(angle)
        ny = y / radius + lean * np.cos(angle) + ridge * np.sin(angle)
        length = np.sqrt(nx * nx + ny * ny + z * z + 1e-6)
        normals[active] = np.stack((nx / length, -ny / length, np.full_like(x, (i + 1) / 14)), -1)[active]

    body = mix(body, colour("1b0b2a"), .18 * bell(r - .24, .014))
    body = mix(body, foil(x * 3.4, y * 3.5, True, True), r < .24)
    body = mix(body, colour("371759"), r < .19)
    body = mix(body, colour("fffbd3"), abs(x) ** .61 + abs(y) ** .61 < .46)
    normals[r < .24] = np.stack((x * 3.6, -y * 3.6, np.ones_like(x)), -1)[r < .24]
    normals[:, :, :2] = .5 + .5 * normals[:, :, :2]
    save("gift", np.dstack((body, mask)))
    save("relief", normals)


def wrap(gold):
    # RG and BA hold coverage and signed distance across each turn. No baked shadow or light.
    passes = []
    for direction in (-1, 1):
        radius = 1.02 if not gold else (1.053 if direction < 0 else 1.018)
        u, across, z = surface(direction * .23, radius)
        lat = np.arcsin(np.clip(across * .97 - z * .243, -1, 1))
        lon = np.arctan2(u, z * .97 + across * .243)
        v = ((lat + .135 - direction * .99 * lon / (2 * np.pi)) % .99 - .495) / (.103 if gold else .133)
        active = (r < radius) & (abs(lat) < 1.18)
        passes.extend([active & (abs(v) < 1), np.clip(v * .5 + .5, 0, 1)])
    # Resize independently: none of the channels is an image alpha.
    packed = [Image.fromarray(np.uint8(np.clip(p * 255 + .5, 0, 255))).resize((128, 128), Image.Resampling.LANCZOS)
              for p in passes]
    Image.merge("RGBA", packed).save(DEST / ("gold.png" if gold else "silver.png"))


def ribbon(index, orbit=False):
    """Project a loose coil of foil. Paint the far turns first so it can fold over itself."""
    rng = np.random.default_rng(128 + index)
    gold = index % 2 == 0
    scale = 512
    tile = Image.new("RGBA", (scale, scale))
    draw = ImageDraw.Draw(tile)
    t = np.linspace(0, 1, 481)
    turns = (.86, 1.37, 1.84, 2.38)[index // 4]
    phase = (turns * t + rng.random()) * (2 * np.pi) + .25 * np.sin(t * 7)
    amplitude = rng.uniform(.12, .19) * (1 + .24 * np.cos(t * 8))
    depth = np.cos(phase)
    along = t + depth * amplitude * rng.uniform(.66, 1.04)
    across = amplitude * np.sin(phase) + rng.uniform(-.14, .14) * np.sin(t * np.pi) + .28 * t
    center = np.column_stack((along, across))
    center -= (center.max(axis=0) + center.min(axis=0)) / 2
    center *= .83 / np.ptp(along)
    tangent = np.gradient(center, axis=0)
    normal = np.column_stack((-tangent[:, 1], tangent[:, 0]))
    normal /= np.linalg.norm(normal, axis=1)[:, None]

    twist = phase * .82 + rng.uniform(0, np.pi)
    width = rng.uniform(.021, .034) * (.18 + .82 * np.abs(np.cos(twist)))
    if orbit:
        # A quick moving curl loses its narrow edge at phone size. Keep the same
        # silhouette and folds, but leave more foil showing even on the twists.
        width = .009 + width * 1.8
    width *= np.minimum(1, .2 + np.minimum(t, 1 - t) * 32)
    side = normal * width[:, None]
    # A bias cut and a small notch leave two uneven points at each torn end.
    cut = np.exp(-np.minimum(t, 1 - t) * 40)
    tangent = np.column_stack((normal[:, 1], -normal[:, 0]))
    inset = tangent * ((1 - 2 * t) * cut)[:, None]
    paths = [(center + .5 + side * v + inset * (.034 * (1 - abs(v)) + .014 * v)) * scale
             for v in (-1, -.76, 0, .76, 1)]
    face = foil(.86 * np.sin(twist), depth, gold, True)
    face *= (.86 + .24 * depth + .35 * bell(np.sin(twist) - .44, .17))[:, None]
    for i in np.argsort(depth[:-1]):
        for j, light in enumerate((1.45, 1.12, 1, .57)):
            color = tuple(np.uint8(np.clip(face[i] * light * 255, 0, 255)))
            a, b = paths[j:j + 2]
            draw.polygon([tuple(p) for p in (a[i], b[i], b[i+1], a[i+1])], color)
    pixels = 64 if orbit else 128
    return tile.resize((pixels, pixels), Image.Resampling.LANCZOS)


def pollen(gold, pixels):
    # Keep a bright centre and a soft, metal-coloured fringe at only a few screen pixels.
    y, x = np.mgrid[:pixels, :pixels]
    d = np.hypot(x + .5 - pixels / 2, y + .5 - pixels / 2) / (pixels / 2)
    tint = colour("ffb537" if gold else "91c9ff")
    rgb = mix(tint, np.ones(3), bell(d, .32))
    alpha = np.clip(1.05 * bell(d, .48) + .16 * bell(d, .73) - .035, 0, 1)
    return Image.fromarray(np.uint8(np.dstack((rgb, alpha)) * 255 + .5))


def pop(orbit=False):
    pixels = 64 if orbit else 128
    sheet = Image.new("RGBA", (4 * pixels, 4 * pixels))
    for i in range(16):
        # UV row 3, columns 2 and 3: a grain of each metal, drawn with the same mesh as the curls.
        tile = pollen(i == 2, pixels) if orbit and i in (2, 3) else ribbon(i, orbit)
        sheet.paste(tile, (pixels * (i % 4), pixels * (i // 4)))
    sheet.save(DEST / ("slivers.png" if orbit else "ribbons.png"))


if __name__ == "__main__":
    DEST.mkdir(parents=True, exist_ok=True)
    gift()
    wrap(False)
    wrap(True)
    pop()
    pop(orbit=True)
