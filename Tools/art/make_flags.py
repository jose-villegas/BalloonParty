"""Renders the scoreboard's country flags: Tools/art/flags/source/<cc>.svg to Assets/Sprites/UI/Flags/<cc>.png.

usage: python Tools/art/make_flags.py

The sources are flag-icons' 4:3 flags (MIT licence, by Panayiotis Lipiridis, github.com/lipis/flag-icons at commit
be7326a805e1b9fbcc0afcce17cbe4fc5782ec57), one per country with a board of its own in LeaderboardSettings. Adding a
country is its SVG from that repository's flags/4x3 folder put beside the others, and a rerun. Chrome renders the
SVGs (headless, all on one page), four times larger than the sprite; each is cut out, its corners rounded, a faint
edge drawn round it so a white flag (Japan, Finland) still shows on a pale tab, and scaled down. A new sprite gets a
.meta of the UI sprites' import settings; an existing one keeps its own, so its GUID holds. The licence goes beside
the sprites.
"""
import os
import shutil
import subprocess
import tempfile
import uuid
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Tools" / "art" / "flags" / "source"
OUT = ROOT / "Assets" / "Sprites" / "UI" / "Flags"
LICENCE = "LICENSE-flag-icons.txt"

WIDTH, HEIGHT = 64, 48
SCALE = 4
CORNER = 0.16
EDGE_ALPHA = 56
COLUMNS = 6

CHROME = [
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    "google-chrome",
    "chromium",
]

SPRITE_META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 5e97eb03825dee720800000000000000
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

TEXT_META = """fileFormatVersion: 2
guid: {guid}
TextScriptImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def chrome():
    for candidate in CHROME:
        found = shutil.which(candidate) or (candidate if os.path.isfile(candidate) else None)
        if found:
            return found
    raise SystemExit("make_flags: Chrome (or Edge) is needed to render the SVGs and wasn't found")


def render(codes, work):
    cell_w, cell_h = WIDTH * SCALE, HEIGHT * SCALE
    rows = (len(codes) + COLUMNS - 1) // COLUMNS
    cells = "".join(
        f'<img src="{(SOURCE / (code + ".svg")).as_uri()}" style="position:absolute;'
        f'left:{(i % COLUMNS) * cell_w}px;top:{(i // COLUMNS) * cell_h}px;width:{cell_w}px;height:{cell_h}px">'
        for i, code in enumerate(codes))
    page = work / "flags.html"
    page.write_bytes(f"<!DOCTYPE html><html><body style=\"margin:0;background:#fff\">{cells}</body></html>"
                     .encode("utf-8"))
    shot = work / "flags.png"
    subprocess.run([chrome(), "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files",
                    f"--window-size={COLUMNS * cell_w},{rows * cell_h}", "--force-device-scale-factor=1", "--virtual-time-budget=2000",
                    f"--screenshot={shot}", page.as_uri()], check=True, timeout=120,
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    return Image.open(shot).convert("RGBA"), cell_w, cell_h


def finish(flag):
    w, h = flag.size
    radius = round(h * CORNER)
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, w - 1, h - 1), radius, fill=255)
    edge = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(edge).rounded_rectangle((0, 0, w - 1, h - 1), radius, outline=(0, 0, 0, EDGE_ALPHA), width=SCALE)
    flag = Image.alpha_composite(flag, edge)
    flag.putalpha(mask)
    return flag.resize((WIDTH, HEIGHT), Image.LANCZOS)


def write_meta(path, template):
    meta = path.with_name(path.name + ".meta")
    if not meta.exists():
        meta.write_bytes(template.format(guid=uuid.uuid4().hex).encode("utf-8"))


def main():
    codes = sorted(p.stem for p in SOURCE.glob("*.svg"))
    OUT.mkdir(parents=True, exist_ok=True)
    folder_meta = OUT.with_name(OUT.name + ".meta")
    if not folder_meta.exists():
        folder_meta.write_bytes(("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n"
                                 "  externalObjects: {}\n  userData: \n  assetBundleName: \n"
                                 "  assetBundleVariant: \n" % uuid.uuid4().hex).encode("utf-8"))
    with tempfile.TemporaryDirectory() as temp:
        sheet, cell_w, cell_h = render(codes, Path(temp))
    for i, code in enumerate(codes):
        x, y = (i % COLUMNS) * cell_w, (i // COLUMNS) * cell_h
        target = OUT / (code + ".png")
        finish(sheet.crop((x, y, x + cell_w, y + cell_h))).save(target)
        write_meta(target, SPRITE_META)
    licence = OUT / LICENCE
    licence.write_bytes((SOURCE / LICENCE).read_bytes().replace(b"\r\n", b"\n"))
    write_meta(licence, TEXT_META)
    print(f"make_flags: {len(codes)} flags to {OUT.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
