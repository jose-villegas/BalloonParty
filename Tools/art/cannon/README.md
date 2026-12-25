# Cannon and pencil

From the project root in PowerShell, with Blender 5.2:

```powershell
& "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --python-exit-code 1 -P Tools/art/cannon/bake.py
```

Blender's bundled Python and NumPy are enough. Append `-- Logs/cannon/check` to write the same
seven PNGs under a scratch directory instead of `Assets/Sprites`. Unity keeps the GUIDs, pivots,
scale and import settings in the existing `.meta` files.

## Model and camera

`turn` connects cross sections around Blender Z. `cannon` runs a closed profile from the
breech through the two raised bands and down the inside of the barrel. `pencil` intersects
a cone with six flats to get the curved edges of the sharpened wood. The lead is separate
and overlaps the cut so a tinted point can't open a gap. Both models lean 15 degrees toward
the orthographic camera. It looks down +Y with Z up the board. All measurements are in game
world units; only the baked projection goes to Unity.

The barrel is rendered once. `barrel_layers` cuts at the projected near edge of the bore,
with a two-texel overlap for filtering. The rear sprite contains the bore and far lip.
The foreground hides the bottom of the loaded pencil. Keep `BORE`, `LIP_HEIGHT` and `PITCH`
in step with the profile. The pencil slides on the existing aim axis; its centre reaches
the original spawn point at +0.5. No part of the bake drives collision.

## Outputs

- `Thrower/thrower_caparace_{back,front}.png`: 120×240, 220 pixels per unit, centred.
- `Thrower/muzzle_contact.png`: 32×24, one third of the shaft's effective pixels per unit
  (148.75287). Its centre is 15 source texels below the spawn point (local Y 0.4663872).
  Cycles renders the shaft again with the barrel visible to occlusion rays only. Subtracting
  that value from the free shaft isolates the contact shadow. It draws as one small black
  sprite over the loaded pencil, under the near lip.
- `Projectile/pen.png` and `pen-tip.png`: 96×240, 37.5 pixels per unit, centred. At the
  prefab's 0.08403199 scale these have the same 0.215×0.538 frame as 256×640 at 100 PPU.
- `Baked/Combined/Prefabs/Projectile/Projectile_Combined.png`: neutral shield icon.
- `Baked/Shadows/Prefabs/Projectile/Projectile_Shadow.png`: the same silhouette with three
  box blurs of radius 0.06. Both derivatives retain their own framing and pivots.

The four gameplay sprites use the pushpin's Cycles surface pass and edge bleed. RG is
`0.5 + 0.5 * normal.xy` (right, up), B is the material value shaded by local occlusion,
A is straight coverage. B blends from the material's base colour to the renderer tint:
black to blue on the barrel, black to the live tint on the lead, bare wood to golden
lacquer on the pencil. Keep the sources and `Thrower.spriteatlas` linear RGBA32, bilinear,
without mipmaps, alpha-as-transparency processing, atlas dilation or block compression.
The uncompressed atlas is 256×512 (512 KiB). `Sprite/LitSurface` reads one surface texel
per fragment and the scene's field and colour maps per vertex. The sprite renderer supplies
the tint. All three materials take the full light direction. `LitSurface.mat` and
`PencilTip.mat` use 60% of the local tint change and `Pencil.mat` 40% to leave room for
the shot's glow. `PencilTip.mat` uses `_HdrBoost` (1.7) for a white point. The pickup
uses `_TintedHdrBoost` (1.08) and a more saturated tint so PBR Neutral preserves its colour.
The glint is elongated along the shaft so it stays visible when the sun crosses the
pitched barrel. Check the result in play with the prediction
trace both on and off: the trace casts its own coloured light while aiming.
