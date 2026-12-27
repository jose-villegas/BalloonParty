"""Model and bake the thrower and its shot in Blender 5.2. See README.md."""
import math
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "balloon_pop"))
import bake_pops
from bake_pin import bled

PITCH = math.radians(15)
LIP_HEIGHT = 0.465
BORE = 0.154
BARREL_PPU = 220
PENCIL_PPU = 37.5 / 0.08403199
SPAWN_HEIGHT = 0.5
STEPS = 120


def surface(tone):
    """Keep the pin's normal encoding; reserve some of blue for the enamel, trim and wood values."""
    mat = bake_pops.surface_material()
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    ao = next(n for n in nodes if n.type == "AMBIENT_OCCLUSION")
    ao.inputs["Distance"].default_value = 0.095
    pack = next(n for n in nodes if n.type == "COMBXYZ")
    value = nodes.new("ShaderNodeMath")
    value.operation = "MULTIPLY_ADD"
    links.new(ao.outputs["AO"], value.inputs[0])
    value.inputs[1].default_value = 0.75 * tone
    value.inputs[2].default_value = 0.25 * tone
    links.new(value.outputs[0], pack.inputs["Z"])
    return mat


def turn(name, profile):
    """Rings (radius, axial height, tone up to next ring). Arrays allow a non-circular section."""
    angles = np.arange(STEPS) * math.tau / STEPS
    vertices, faces, tones = [], [], []
    previous = None
    for radius, height, tone in profile:
        ring = []
        for x, y, z in zip(*np.broadcast_arrays(radius * np.cos(angles), radius * np.sin(angles), height)):
            ring.append(len(vertices))
            vertices.append((x, y, z))
            if x == y == 0:
                ring *= STEPS
                break
        if previous is not None:
            for i in range(STEPS):
                face = (previous[i - 1], previous[i], ring[i], ring[i - 1])
                faces.append(tuple(dict.fromkeys(face)))
                tones.append(previous_tone)
        previous, previous_tone = ring, tone

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    slots = sorted(set(tones))
    for tone in slots:
        mesh.materials.append(surface(tone))
    for face, tone in zip(mesh.polygons, tones):
        face.use_smooth = True
        face.material_index = slots.index(tone)
    mesh.set_sharp_from_angle(angle=math.radians(35))
    obj = bpy.data.objects.new(name, mesh)
    obj.rotation_euler.x = PITCH
    bpy.context.collection.objects.link(obj)
    return obj


def cannon():
    # From the rounded breech, over the reinforcing band and rolled lip, then back down the bore.
    body, trim, seam, inside = 0.72, 1.0, 0.49, 0.36
    return turn("Barrel", [
        (0, -.372, body), (.035, -.367, body), (.059, -.355, body), (.078, -.333, body),
        (.205, -.085, body), (.222, -.045, body), (.225, -.02, seam),
        (.225, -.009, trim), (.233, -.006, trim), (.238, .003, trim), (.238, .027, trim),
        (.235, .034, trim), (.226, .038, seam), (.225, .047, body),
        (.225, .053, body), (.223, .2, body), (.219, .353, body), (.219, .369, seam),
        (.219, .38, trim), (.234, .385, trim), (.241, .395, trim), (.243, .407, trim),
        (.243, .443, trim), (.24, .455, trim), (.231, .463, trim), (.219, LIP_HEIGHT, trim),
        (.172, LIP_HEIGHT, trim), (.162, .463, trim), (.156, .458, trim), (BORE, .451, inside),
        (BORE, .12, inside), (0, .12, 0),
    ])


def pencil():
    # Intersect the sharpener's cone with the hexagonal shaft. Each flat ends in a shallow arch.
    angle = np.arange(STEPS) * math.tau / STEPS
    section = np.cos(math.pi / 6) / np.cos(angle % (math.pi / 3) - math.pi / 6)
    radius = .103 * section
    # Leave enough lacquer showing above the muzzle to read the colour while loaded.
    edge = .149 - (radius - .032) * 1.45
    lacquer, wood = 1, 0
    shaft = turn("Pencil", [
        (0, -.25, lacquer), (.094 * section, -.25, lacquer), (.101 * section, -.247, lacquer),
        (radius, -.24, lacquer), (radius, -.23, lacquer), (radius, edge - .006, lacquer),
        (radius, edge, wood), (.032, .149, wood), (.027, .154, wood), (0, .154, 0),
    ])
    # Keep a white base so the glow renderer can give the point the full stolen colour.
    point = turn("Lead", [
        (0, .143, 1), (.033, .143, 1), (.033, .15, 1), (.013, .226, 1),
        (.009, .235, 1), (.005, .239, 1), (0, .24, 0),
    ])
    return shaft, point


def render(scene, path, width, ppu):
    height = 240
    scene.camera.data.ortho_scale = height / ppu
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(str(path))
    image.colorspace_settings.name = "Non-Color"
    pixels = np.array(image.pixels[:], dtype=np.float32).reshape(height, width, 4)
    bpy.data.images.remove(image)
    return pixels


def barrel_layers(pixels):
    """The near half of the lip hides the sliding pencil; the far half and dark well sit behind it."""
    y, x = np.indices(pixels.shape[:2])
    x = (x + .5 - pixels.shape[1] / 2) / BARREL_PPU
    y = (y + .5 - pixels.shape[0] / 2) / BARREL_PPU
    cut = LIP_HEIGHT * math.cos(PITCH) - math.sin(PITCH) * np.sqrt(np.maximum(BORE**2 - x*x, 0))
    front, back = pixels.copy(), pixels.copy()
    # Overlap by two texels inside the solid lip so bilinear filtering can't open a seam.
    distance = (y - cut) * BARREL_PPU
    front[..., 3] *= np.clip(.5 - distance, 0, 1)
    back[..., 3] *= np.clip(distance + 2.5, 0, 1)
    return front, back


def muzzle_contact(scene, path, barrel, shaft, free):
    """Isolate the occlusion the surrounding bore adds to the pencil's lacquer."""
    # Slide the barrel back along the tilted axis. It blocks ambient rays, but
    # hiding it from the camera leaves the contact intact under the front lip.
    barrel.location = (0, SPAWN_HEIGHT * math.tan(PITCH), -SPAWN_HEIGHT)
    barrel.visible_camera = False
    barrel.hide_render = False
    shaft.hide_render = False
    for mat in shaft.data.materials:
        ao = next(n for n in mat.node_tree.nodes if n.type == "AMBIENT_OCCLUSION")
        ao.only_local = False
        ao.inputs["Distance"].default_value = .18
    held = render(scene, path, 96, PENCIL_PPU)
    shadow = np.maximum(0, free[..., 2] - held[..., 2]) * free[..., 3]
    # Centre 15 source texels below the spawn point. The small, soft mask fits
    # beside the pencil in the same atlas after a 3x3 box filter.
    mask = np.zeros((24, 32, 4))
    mask[..., 3] = shadow[69:141].reshape(24, 3, 32, 3).mean(axis=(1, 3))
    # Lose the last trace of shade gradually before the crop reaches the wood.
    mask[..., 3] *= np.clip(np.arange(23, -1, -1)[:, None] / 10, 0, 1)
    return mask


def save(path, pixels):
    path.parent.mkdir(parents=True, exist_ok=True)
    image = bpy.data.images.new(path.stem, pixels.shape[1], pixels.shape[0], alpha=True)
    image.colorspace_settings.name = "Non-Color"
    image.pixels.foreach_set(np.ascontiguousarray(pixels, dtype=np.float32).ravel())
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def resample(image, width, height, pivot, ppu):
    """Place at the existing baked sprite's pivot and scale. Blender image rows start at the bottom."""
    def axis(size, centre, source):
        return (np.arange(size) + .5 - centre * size) * PENCIL_PPU / ppu + source / 2 - .5

    x = axis(width, pivot[0], image.shape[1])
    y = axis(height, pivot[1], image.shape[0])
    rows = [np.interp(x, np.arange(len(row)), row, left=0, right=0) for row in image]
    return np.array([np.interp(y, np.arange(len(col)), col, left=0, right=0) for col in np.array(rows).T]).T


def derivatives(root, shaft, point):
    # The shield icon is a neutral tint mask on a regular material. Never flatten the normal colours.
    wood = (1 - point[..., 3]) * shaft[..., 3]
    alpha = point[..., 3] + wood
    # Resample premultiplied so partially covered edges never mix with the black background.
    shade = point[..., 3] + wood * (1 - .1 * shaft[..., 2])
    icon = np.ones((273, 112, 4))
    frame = (112, 273, (.4980396, .4998212), 500)
    icon[..., 3] = resample(alpha, *frame)
    value = np.divide(resample(shade, *frame), icon[..., 3], out=np.ones(icon.shape[:2]), where=icon[..., 3] > 0)
    icon[..., :3] = value[..., None]
    save(root / "Combined/Prefabs/Projectile/Projectile_Combined.png", icon)

    # Same 0.06 world unit, three-pass box blur and colour as the prefab's SpriteShadowBaker.
    shadow = np.full((184, 120, 4), .2)
    mask = resample(alpha, 120, 184, (.49593478, .49880692), 200)
    kernel = np.ones(25) / 25
    for _ in range(3):
        for axis in (0, 1):
            mask = np.apply_along_axis(np.convolve, axis, mask, kernel, "same")
    shadow[..., 3] = .75 * mask
    save(root / "Shadows/Prefabs/Projectile/Projectile_Shadow.png", shadow)


def main():
    root = HERE.parents[2] / "Assets/Sprites"
    if "--" in sys.argv:
        root = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bake_pops.setup_scene(240, 64)
    scene.camera.location = (0, -5, 0)
    scene.render.dither_intensity = 0
    work = HERE.parents[2] / "Logs"
    work.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=work) as temp:
        path = Path(temp) / "surface.png"
        barrel = cannon()
        front, back = barrel_layers(render(scene, path, 120, BARREL_PPU))
        barrel.hide_render = True
        shaft, point = pencil()
        point.hide_render = True
        wood = render(scene, path, 96, PENCIL_PPU)
        shaft.hide_render, point.hide_render = True, False
        lead = render(scene, path, 96, PENCIL_PPU)
        point.hide_render = True
        contact = muzzle_contact(scene, path, barrel, shaft, wood)

    for name, pixels in [("Thrower/thrower_caparace_front", front), ("Thrower/thrower_caparace_back", back),
                         ("Projectile/pen", wood), ("Projectile/pen-tip", lead)]:
        save(root / (name + ".png"), bled(pixels))
    save(root / "Thrower/muzzle_contact.png", contact)
    derivatives(root / "Baked", wood, lead)


if __name__ == "__main__":
    main()
