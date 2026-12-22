"""Record the glory shot at 60 Hz and compose one screen of synchronized maps and draw stages."""

import argparse
import base64
import subprocess
import tempfile
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from compose import MAPS, STEPS, added, font

ROOT = Path(__file__).resolve().parents[2]
CAPTURE = ROOT / "Logs/frame/glory60"
OUTPUT = ROOT / "Docs/frame-overview.mp4"
SIZE = (1920, 1080)
FPS = 60
TILE = (156, 278)
HERO = (552, 982)
HERO_X = 776
TOP = 20
PITCH = (180, 352)
BACKGROUND = "#10131a"
INK = "#f6f7fc"
MAP_INK = "#8ae3de"
STAGE_INK = "#ffc895"

FIELDS = [
    "disturbance-field", "scene-light-field", "scene-light-colour", "background-field",
    "scene-capture", "scene-capture-alpha", "gi-light-buffer", "gi-light-buffer-alpha",
    "smoke-field", "effects-clearing-mask", "main-effects-map", "hud-effects-map",
]
TITLES = {**dict(MAPS), "scene-capture-alpha": "Scene alpha", "gi-light-buffer-alpha": "GI shadow"}
LAYERS = ["Backdrop", "Specks", "Shadows", "Bodies", "Shines", "Board", "Effects", "Lighting", "Post-processing"]


def record(directory, project):
    import frame_doc

    setup = frame_doc.load_setup(Path(__file__).with_name("glory.json"))
    stage = frame_doc.Stage(str(project), verbose=False)
    if stage.status() != "off":
        raise SystemExit("Leave Play mode before recording")
    directory.mkdir(parents=True, exist_ok=False)
    try:
        # Settle the same board at the setup's original cadence. EditorApplication.Step follows
        # fixedDeltaTime, even when captureFramerate is set. Play mode owns this temporary change.
        frame_doc.build(stage, setup)
        stage.editor.eval(f"UnityEngine.Time.fixedDeltaTime = 1f / {FPS}f; return UnityEngine.Time.fixedDeltaTime;")
        angle, reason = frame_doc.solve(stage, setup)
        if angle is None:
            raise RuntimeError(reason)
        stage.step(1)
        blast = None
        tail = setup["timeline"]["blast_frames"] + setup["timeline"]["after_frames"]
        tail_frames = round(tail * frame_doc.SETTLE_FRAME_SECONDS * FPS)
        with (directory / "clock.txt").open("w", encoding="utf-8") as clock:
            for i in range(10 * FPS):
                folder = directory / f"{i:03d}"
                stage.step(1, folder / "screen.png")
                state = stage.nuke()
                if state == "blast" and blast is None:
                    blast = i
                stamp = stage.editor.eval('return System.FormattableString.Invariant('
                                          '$"{UnityEngine.Time.frameCount} {UnityEngine.Time.unscaledTimeAsDouble:R}");')
                clock.write(f"{i} {stamp} {state}\n")
                maps = stage.call("Maps", folder.as_posix())
                (folder / "maps.txt").write_text(maps, encoding="utf-8")
                stage.breakdown(folder / "steps", scale=0.5, flat=False)
                if i == 0:
                    frame_doc.fire(stage, setup, angle)
                if blast is not None and i - blast >= tail_frames:
                    break
            else:
                raise RuntimeError("The shot did not complete the blast")
        (directory / "done.txt").write_text(f"{i + 1} {blast}")
    finally:
        stage.end()


def face(size, bold=False):
    try:
        result = ImageFont.truetype("bahnschrift.ttf", size)
        result.set_variation_by_name("SemiBold SemiCondensed" if bold else "Regular")
        return result
    except OSError:
        return font(size, bold)


def caption(sheet, x, y, text, size, colour, bold=False, limit=172):
    # Supersample type once so thin stems and the multiplication sign survive downscaling.
    style = face(size * 3, bold)
    left, top, right, bottom = style.getbbox(text)
    mask = Image.new("L", (right - left, bottom - top))
    ImageDraw.Draw(mask).text((-left, -top), text, font=style, fill=255)
    width = min(limit, round(mask.width / 3))
    mask = mask.resize((width, round(mask.height / 3)), Image.Resampling.LANCZOS)
    sheet.paste(colour, (x - width // 2, y + round(top / 3)), mask)


def layout(sizes):
    sheet = Image.new("RGB", SIZE, BACKGROUND)
    positions = []
    for start, columns, titles, ink in (
        (32, 4, [TITLES[key] for key in FIELDS], MAP_INK),
        (1372, 3, LAYERS, STAGE_INK),
    ):
        for i, title in enumerate(titles):
            x = start + i % columns * PITCH[0]
            y = TOP + i // columns * PITCH[1]
            w, h = sizes[len(positions)]
            positions.append((x, y))
            center = x + TILE[0] // 2
            caption(sheet, center, y + TILE[1] + 6, title, 25, INK, True)
            caption(sheet, center, y + TILE[1] + 33, f"{w} × {h}", 22, ink)
    w, h = sizes[-1]
    center = HERO_X + HERO[0] // 2
    caption(sheet, center - 105, 1018, "Final frame", 36, INK, True, 225)
    caption(sheet, center + 103, 1022, f"{w} × {h}", 30, MAP_INK, limit=220)
    return sheet, positions


def corners(size, radius):
    mask = Image.new("L", (size[0] * 3, size[1] * 3))
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, mask.width - 1, mask.height - 1), radius * 3, fill=255)
    return mask.resize(size, Image.Resampling.LANCZOS)


SMALL_MASK = corners(TILE, 7)
LARGE_MASK = corners(HERO, 12)


def check_clock(directory):
    count, blast = map(int, (directory / "done.txt").read_text().split())
    clocks = (directory / "clock.txt").read_text().splitlines()
    if len(clocks) != count or not 0 <= blast < count or clocks[blast].split()[-1] != "blast":
        raise ValueError("Incomplete recording")
    _, first, *_, start, _ = clocks[0].split()
    for i, line in enumerate(clocks):
        index, frame, *_, unscaled, _ = line.split()
        if int(index) != i or int(frame) != int(first) + i:
            raise ValueError(f"Missed a Unity frame at {i}")
        if abs(float(unscaled) - float(start) - i / FPS) > 0.0001:
            raise ValueError(f"Frame {i} is off the {FPS} Hz clock")
    return count


def resolutions(directory, count):
    # Lens maps can be missing before launch. Collect native sizes over the whole recording.
    maps = {}
    for i in range(count):
        folder = directory / f"{i:03d}"
        for entry in (folder / "maps.txt").read_text().split("|"):
            name, value = entry.split("=")
            if value != "none":
                size = tuple(map(int, value.split(",")[0].split("x")))
                if maps.setdefault(name, size) != size:
                    raise ValueError(f"{name} changed size during the shot")
    sizes = [maps[key.removesuffix("-alpha")] for key in FIELDS]
    for name in [f"steps/{key}.png" for key, _ in STEPS] + ["screen.png"]:
        with Image.open(directory / "000" / name) as image:
            sizes.append(image.size)
    return sizes


def recorded(directory, count):
    sizes = resolutions(directory, count)
    template, positions = layout(sizes)
    for i in range(count):
        folder = directory / f"{i:03d}"
        sheet = template.copy()
        for j, key in enumerate(FIELDS):
            name = key.removesuffix("-alpha")
            suffix = "rgb" if name == key else "a"
            path = folder / f"{name}-{suffix}.png"
            if not path.exists() and f"{name}=none" in (folder / "maps.txt").read_text():
                tile = Image.new("RGB", TILE)
            else:
                with Image.open(path) as image:
                    if image.size != sizes[j]:
                        raise ValueError(f"Unexpected map size {image.size} at {path}")
                    mode = Image.Resampling.NEAREST if image.width < TILE[0] else Image.Resampling.LANCZOS
                    tile = image.convert("RGB").resize(TILE, mode)
            sheet.paste(tile, positions[j], SMALL_MASK)
        previous = None
        for j, (name, _) in enumerate(STEPS, len(FIELDS)):
            with Image.open(folder / "steps" / f"{name}.png") as image:
                if image.size != sizes[j]:
                    raise ValueError(f"Unexpected stage size in {folder}")
                current = image.convert("RGB")
            layer = added(previous, current, current.width) if previous is not None else current
            sheet.paste(layer.resize(TILE, Image.Resampling.LANCZOS), positions[j], SMALL_MASK)
            previous = current
        with Image.open(folder / "screen.png") as screen:
            if screen.size != sizes[-1]:
                raise ValueError(f"Unexpected screen size in {folder}")
            sheet.paste(screen.convert("RGB").resize(HERO, Image.Resampling.LANCZOS), (HERO_X, TOP), LARGE_MASK)
        yield sheet


def portable_page():
    page = OUTPUT.with_suffix(".html").read_text(encoding="utf-8")
    data = base64.b64encode(OUTPUT.read_bytes()).decode("ascii")
    path = ROOT / "Logs/frame/BalloonParty-frame.html"
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(page.replace(f'src="{OUTPUT.name}"', f'src="data:video/mp4;base64,{data}"'), encoding="utf-8")
    print(path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--capture", type=Path, default=CAPTURE, help="recording directory (default: Logs/frame/glory60)")
    parser.add_argument("--record", action="store_true", help="record a fresh shot in a new directory before composing")
    parser.add_argument("--project", type=Path, default=ROOT, help="open Unity project for --record")
    args = parser.parse_args()
    directory = args.capture.resolve()
    if args.record:
        record(directory, args.project)
    if not (directory / "done.txt").exists():
        parser.error(f"No completed recording in {directory}. Use --record with a fresh directory.")
    count = check_clock(directory)
    with tempfile.TemporaryDirectory(dir=OUTPUT.parent) as temp:
        path = Path(temp) / OUTPUT.name
        command = ["ffmpeg", "-v", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", "%dx%d" % SIZE,
                   "-framerate", str(FPS), "-i", "-", "-c:v", "libx264", "-pix_fmt", "yuv420p",
                   "-preset", "slow", "-crf", "24", "-movflags", "+faststart", str(path)]
        with subprocess.Popen(command, stdin=subprocess.PIPE) as encoder:
            for sheet in recorded(directory, count):
                encoder.stdin.write(sheet.tobytes())
        if encoder.returncode:
            raise SystemExit(f"ffmpeg failed ({encoder.returncode})")
        path.replace(OUTPUT)
    print(OUTPUT)
    portable_page()


if __name__ == "__main__":
    main()
