# Sprites

Sprite textures and atlases, grouped into per-domain folders (they were previously all
dumped flat here). References — prefabs, materials, atlases — are all by **GUID**, so
sprites can be moved between folders freely; only the `.png` + its `.png.meta` must move
together.

## Folder layout

| Folder | Contents |
|---|---|
| `Balloons/` | Balloon body/shine/spec/blur; `Unbreakable/` holds the chrome-sphere parts and the shatter sheets `unbreakable_parts`, `tough_parts` and `tougher_parts`; `Golden/` holds `golden_parts`, the golden balloon's; `Disco/` holds `disco_parts`, the disco ball's mirror tiles; `Nuke/` holds `nuke_parts`, the nuke's lead plates; all baked by `Tools/art/shatter/make_shatter_sheet.py` (material-only, so not atlased) |
| `Thrower/` | Barrel front and back (`thrower_caparace_*`), loaded pencil contact mask, shadow and aim |
| `Projectile/` | Pencil shaft and point (`pen`, `pen-tip`), `bullet`, `bullet_blur` |
| `Items/` | Item effect art — bomb, laser, lightning, spark, shield-lose (bomb/laser/lightning/shield) |
| `UI/` | Shield counter/fill/fx, HUD counter backing; the UI theme's shapes, drawn by `Tools/art/make_ui_shapes.py` from distance fields so every edge is evenly soft: `rounded_panel`, `rounded_gradient` (9-slice rounded rectangles, border 80), `rounded_glow` and `rounded_shadow` (the same with room for their falloff, borders 96 and 112), for a see-through card `rounded_smear` (a blurred hollow edge) and `rounded_drop_shadow` (nothing of them under the card's body), `gloss` (a face's sheen), and the icons `card_plus`, `play` and `cog` (round bubble teeth about a ring), with `cog_shine`, its shine, a layer of its own that turns to face the scene light. `CardIcons/` holds the upgrade cards' hand-drawn icons (`make_card_icons.py`), a plain texture outside the atlas: TextMeshPro draws it through the `CardIcons` sprite asset in its `Resources/Sprite Assets/`. `CupIcons/` holds the gold, silver and bronze cups of the launch screen's top-score ribbons (`make_cup_icons.py`), drawn the same way through `CupIcons`. `Flags/` holds the scoreboard's country flags, one rounded 64×48 sprite per country with a board, named by its code (`br.png`), rendered by `Tools/art/make_flags.py` from flag-icons' SVGs (MIT, its licence beside them) |
| `VFX/` | Ambient particle art — circle/dust/smoke/star/glow/gradient workhorses |
| `Trails/` | TrailRenderer / LineRenderer textures (`trail`, `score_trail`, `score_trail_shadowed`) — see the atlas note below |
| `Scenario/` | `background` (full-screen; intentionally un-atlased) |
| `Heart/` | Heart icon + motion-blur trail |
| `Noise/` | Shader noise textures (cloud noise) — not atlased |
| `Baked/` | `SpriteShadowBaker` / `SpriteLayerCombiner` output (mirrors prefab paths); the pencil icon and shadow come from `Tools/art/cannon` |

## Sprite atlases

Four atlases batch sprites that draw together, reducing texture binds. They pack sprites
**by GUID** (not by folder), so the folder move above left them intact.

| Atlas | Packs (domains) |
|---|---|
| `Balloons.spriteatlas` | `Balloons/` |
| `Thrower.spriteatlas` | Four barrel and pencil surfaces and the small `muzzle_contact` mask. Keep the sources and atlas linear, uncompressed and free of alpha dilation. `Tools/art/cannon` bleeds the surface values outside coverage. The thrower's ground shadow stays separate |
| `UI.spriteatlas` | `UI/` |
| `VFX.spriteatlas` | particle/beam art from `VFX/`, `Projectile/`, `Items/` (minus the material-only textures noted below) |

`Scenario/`, `Noise/`, `Baked/`, and `Trails/` are deliberately un-atlased.
`Trails/` in particular: a Trail/LineRenderer material references its texture directly as
`_MainTex`, not as an atlased `Sprite`, so atlasing a trail texture gives no batching
benefit and just duplicates it (standalone for the material + a copy in the atlas). Same
reasoning applies to any texture consumed only as a material `_MainTex` rather than by a
`SpriteRenderer`/UI `Image`.

## Adding sprites

Drop the `.png` in the matching domain folder, then add its GUID to that atlas's
`packables` list (the atlases currently list sprites individually).

Folder packing (pointing an atlas at a whole folder instead of a GUID list) is *not*
a clean fit here: the VFX atlas spans three folders, and a few textures inside atlased
folders are deliberately excluded (line/trail material textures — see below). Folder
packing would re-include those. So the GUID-list approach stays.

## Project settings

Sprite packing is enabled via `m_SpritePackerMode: 2` (Sprite Atlas V1 — Always Enabled)
in `ProjectSettings/EditorSettings.asset`.
