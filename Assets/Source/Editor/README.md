# Editor

Shared editor tooling — drawer infrastructure, custom inspectors, bake pipelines, and menu tools. Nothing in this folder is referenced at runtime — it compiles only in Editor builds.

## Contents

| File | What it does |
|---|---|
| `PropertyDrawerHelper` | `internal static` utility class — shared constants (`LineHeight`, `Spacing`) and drawing primitives used by every custom drawer. `DrawCommonFields` iterates a serialized type's direct children via `SerializedProperty`, skipping a caller-supplied exclusion set, and renders each with a nicified display name. `DrawNamedField` and `DrawSectionHeader` handle individual named fields and bold group labels. `CountCommonFields` mirrors `DrawCommonFields` for height calculation |
| `SceneDrawingHelper` | `public static` utility class — shared Scene-view drawing primitives via `Handles`. `DrawWorldRect` draws an axis-aligned rectangle from center/width/height. `DrawWorldRectFromLimits` draws from explicit top/right/bottom/left edges (clockwise `Vector4` convention). Used by `GameDisplayConfigurationEditor` and `MapLimitsSceneOverlay` |
| `AutoFieldPropertyDrawer` | Abstract base class for `PropertyDrawer`s that want common fields rendered automatically. Seals `GetPropertyHeight` and `OnGUI` and exposes four override points |
| `EnumIndexedDrawer` | Drawer for `[EnumIndexed(typeof(SomeEnum))]` (attribute in `Shared/`) — for an array indexed by an enum's ordinal, labels each element with the enum value's name ("Default", "Return", …) instead of "Element 0, 1, …". Reads the element index from the property path and relabels the default field draw |
| `SortingLayerNameDrawer` | Drawer for `[SortingLayerName]` string fields — renders a popup of the project's sorting layers instead of a plain text field |
| `UnitCircleDrawer` | Drawer for `[UnitCircle]` `Vector2` fields — click-or-drag disc picker for aiming a normalized direction, with an editable numeric row above for exact values |
| `LevelRangeEntryDrawer` | Drawer for `LevelRangeEntry` (debug preset) array elements — labels each "Preset N" (or "Level N" / "Level N–M" for a positive entry) instead of "Element 0, 1, …" |
| `LevelThresholdOverrideDrawer` | Drawer for `LevelThresholdOverride` array elements — labels each element "Level N" or "Level N–M" instead of "Element 0, 1, …" |
| `ScriptReferenceRemap` | `internal static` — context menu tool for remapping script GUIDs in prefab/scene files after class renames. Available from the Inspector component "⋮" menu (`CONTEXT/MonoBehaviour`) |
| `ScriptSearchPopup` | `internal sealed EditorWindow` — searchable popup for picking a `MonoScript`, similar to Unity's "Add Component" search. Used by `ScriptReferenceRemap` |
| `TexturePreviewBox` | Reusable texture preview box for editor windows — HelpBox container with a toolbar (background toggle + custom actions) and a centred preview over a selectable background (checkerboard/black/white). Used by `BushBakerWindow` |
| `GradientTextureDrawer` | `MaterialPropertyDrawer` for `[GradientTexture]` shader properties — replaces the texture slot with Unity's gradient picker and bakes the gradient to a `Texture2D` sub-asset embedded in the material (gradient definition persisted in the importer's `userData`) |
| `CloudNoiseTextureGenerator` | Menu tool (**Tools > BalloonParty > Generate Cloud Noise Texture**) — regenerates the tileable noise texture `PuffCloud.shader` samples: periodic Perlin (seamless by construction), histogram-matched to the original procedural simplex, written as a 16-bit PNG so the smoothstepped cloud gradients can't band. The period must match the material's `_NoisePeriod` |
| `BalloonIdleSwayBaker` | Menu tool (**Tools > BalloonParty > Balloons > Bake Idle Sway**) — copies the plain balloon's idle sway out of its Animator controller (the two clips' Z curves as the Animator plays them, their length, the four transitions' times) into `BalloonsConfiguration`'s Idle Sway block, which `BalloonSwayTicker` plays in place of an Animator on each balloon. Bakes the controller already on record there; the first time, the one selected in the Project window. Refuses, listing why, a controller that does anything the ticker doesn't play (more layers or states, exit times, interruptions, clips animating anything but one child's Z rotation). Run it after changing `Balloon.controller` or its clips. See `Balloon/README.md`, *Idle sway* |
| `UnusedAssetsWindow` | Menu tool (**Tools > BalloonParty > Unused Assets**) — lists assets no root reaches (candidates, not verdicts), sorted by size, click-to-ping + copy-paths. Roots: every scene, `Resources/`, `Assets/Settings/` (ProjectSettings references aren't walkable), preloaded assets. Scripts/docs/editor/plugins excluded — their usage isn't asset-reference shaped. Anything code-loaded by name (`Shader.Find` fallbacks etc.) can be a false positive; review before deleting |
| `LevelPacingWindow` | Menu tool (**Tools > BalloonParty > Level Pacing**) — view of `LevelPacingConfiguration`: a "Level Generation" foldout (the generation settings), a "Generated Levels" preview table (per level: threat/aid budget, board lines, colours, balloons, items, actors, new pieces starred, a play button) drawn by `LevelGenerationPreview`, and a spreadsheet-style debug-preset table (one preset per row, one parameter per column; "+ Add Preset" picks the next free negative ID) |
| `SceneCaptureServiceEditor` | Custom inspector for `SceneCaptureService` — live play-mode preview of the shared scene-capture RT, for judging the downscale by eye |
| `ScreenSpaceLightServiceEditor` | Custom inspector for `ScreenSpaceLightService` — live play-mode preview of the light buffer in two views (RGB = bounce color, A = shadow amount) |
| `ColorableBalloonVariantEditor` | Custom inspector for `ColorableBalloonVariant` — adds a palette color picker (via `EditorUI/PaletteColorPicker`) to preview the variant in any palette color without entering Play mode |
| `LaserViewEditor` | Custom inspector for `LaserView` — adds an `EffectViewPreviewPlayer` (via `EffectPreview/LaserPreviewModule`) to preview the laser animation clip frame-by-frame in edit mode |
| `RainbowBalloonVariantEditor` | Custom inspector for `RainbowBalloonVariant` — replaces the inherited single-colour preview with an allowed-colours mask preview: pick a set of palette colors and push them into the banded shader the way a level's `AllowedColorsMask` would |
| `EditorUI/` | Reusable UI building blocks for editor windows — `SortableHeader` (sortable column with ▲/▼), `SelectionTracker` (`ISelectable` + toggle-all + per-row checkbox + count + get-selected), `AssetLinkLabel` (clickable ping-to-select), `StyledRow` (bold label + highlighted row), `SearchFilterToolbar` (search + enum filter + refresh), `EditorAnimationLoop` (play/pause/stop loop driven by `EditorApplication.update`), `PaletteColorPicker` (palette dropdown + swatches over `ConfigAssetCache<GamePalette>`). See `EditorUI/README.md` |
| `EffectPreview/` | Reusable editor-time preview system for `EffectView` subclasses — `IEffectPreviewModule` (interface for pluggable rendering logic), `EffectViewPreviewPlayer` (animation loop, color picker, config caches, inspector GUI), `EditorGridHelper` (slot grid position math without a runtime `SlotGrid`), `PaintSplashPreviewModule` (blob flight preview), `ChainLightningPreviewModule` (line renderer bolt preview), `LaserPreviewModule` (animation-clip frame preview). See `EffectPreview/README.md` |
| `Bush/` | Bush Baker tooling — fractal branch-map generation, Gielis leaf baking, leaf atlas packing, `BushVariantData` export, all behind the **Tools > Bush Baker** window. See `Bush/README.md` |
| `ShadowBake/` | `SpriteShadowBakerEditor` — bakes a prefab's blurred union sprite silhouette into a single shadow sprite, replacing per-frame shader blur. See `ShadowBake/README.md` |
| `SpriteCombine/` | `SpriteLayerCombinerEditor` — flattens a prefab's rigid sprite layers into one baked sprite to cut draws/overdraw. See `SpriteCombine/README.md` |
| `Maps/` | `GameRenderMapsWindow` — unified play-mode preview of the project's shared render-target "maps" (disturbance field, GI light buffer, …) with per-channel RGBA isolation, behind **Tools > BalloonParty > Game Render Maps**. See `Maps/README.md` |
| `Staging/` | `SceneStage` — puts a still scene together in Play mode (hold the world, clear slots, place balloons, set the time of day, pop a balloon or freeze its pop at a moment, render the camera to a PNG), driven one call at a time through the Unity CLI by `Tools/stage/stage.py`. See `Staging/README.md` |
| `FrameDump/` | Dumps the Frame Debugger's captured event list to a diff-friendly text file, for comparing batch composition before/after a rendering change. Two menu items under **Tools > BalloonParty**. See `FrameDump/README.md` |
| `ShotSolver/` | `ShotSolverWindow` — play-mode-only tool that sweeps aim angle against the live board and reports which windows reach a target score, behind **Tools > BalloonParty > Shot Solver**. See `ShotSolver/README.md` |
| `ShieldChains/` | `ShieldChainWindow` — play-mode-only tool behind **Tools > BalloonParty > Shield Chains**: counts how many opening angles collect every shield placed on the live board and steps through them one at a time, drawn in the Scene view — a chain still looks like ordinary items on a hex lattice, so this is the only practical way to see whether a level actually holds one. See `Item/README.md`'s *Shield chains* section. No README |
| `GameOverLayoutBuilder` | **Tools > BalloonParty > Game Over > Rebuild Layout** — rebuilds the game-over screen in the UI theme, with layout groups so the card sizes to its content: the title plaque, the result, Retry as the one green primary button, the offers row (the bonus retry tile, with a corner ribbon), and Start Over in red. Also creates the theme's text materials under `Assets/Fonts/Materials/` and clears the stale rect overrides `GameCanvas.prefab` keeps for the screen. Keeps the Retry and bonus retry buttons (their clicks and sounds) and re-creates the base popup's Restart button, which a variant can't move. Running it again rebuilds the panel. See `UI/GameOver/README.md` |
| `PrefabRebuild` | Shared by the two UI builders: finds the prefab whose root carries a component, then rebuilds one named child on it (asking before replacing an existing one) and saves |
| `HeadsUpBuilder` | **Tools > BalloonParty > HeadsUp > Build Heads-Up Layer** — builds the `HeadsUpLayer` into the world-space `HeadsUps` prefab, with the one inactive `Line` it clones for every heads-up: a small `TextMeshPro` in the tooltip's font and write-on, with a `HandwrittenHeadsUp` and a hidden `PencilTip` sprite (`Assets/Sprites/UI/pencil-tip.png`) that `WriteOnText` moves along the line. Also removes the retired `ReloadHeadsUp` / `BounceHeadsUp` lines and makes sure the Game scene has the prefab. Running it again rebuilds the layer. The line's `Underline` (a `LineRenderer` on `Assets/Materials/UI/PencilUnderline.mat`) comes with it. **Pencil the Strikethrough** redraws the `HeartTrail` prefab as a pencil: the tip for its head, `PencilStrikethrough.mat` (vermilion) for its ribbon, at an even width. Both materials are on `BalloonParty/Sprite/PencilLine`, made if missing and otherwise left with their tuned values; running it again resets the trail's width and point spacing on the prefab. See `UI/HeadsUp/README.md` |
| `PencilFontBuilder` | **Tools > BalloonParty > HeadsUp > Build Pencil Font** — makes the heads-ups' pencil font: the Patrick Hand TMP font asset (`Assets/Fonts/PatrickHand-Regular SDF.asset`, created by TMP's own "Font Asset > SDF" command) with its material on the `BalloonParty/Text/Pencil` shader, then sets it on the tooltip's label. Running it again reuses the asset, keeps the material's tuned values, and only re-assigns it. See `UI/HeadsUp/README.md` |
| `PencilTextShaderGUI` | The material inspector for `BalloonParty/Text/Pencil`: TMP's own SDF panels, with a Pencil panel on top for the grain and the ragged write-on edge |
| `UpgradeCardSlotBuilder` | **Tools > BalloonParty > Level Up > Build Upgrade Card Slots** — builds the level-up popup's three upgrade card slots, a row under its panel copied from the Continue button, and assigns them to `LevelUpPopUp._cardViews`. A starting layout to restyle by hand; running it again rebuilds the row. See `UI/LevelUp/README.md` |
| `TelemetryLogMenu` | Three menu items under **Tools > BalloonParty > Telemetry** — Open Log Folder, Open Latest Log (warns if the file is empty), Log Path To Console — shortcuts to the JSON Lines log `JsonLinesTelemetrySink` writes under `Application.persistentDataPath`, which differs per platform and per company/product name. See `Game/Telemetry/README.md` |
| `MetricBindingDrawer` | `[CustomPropertyDrawer(typeof(MetricBinding))]` — two popups (which snapshot, then which value) that let a `MetricLabel` be authored without code; the value list is generated from `MetricCatalog`/`TimerCatalog`, so a new metric is selectable here with no edit to this file. See `UI/Telemetry/README.md` |
| `TestRunner/` | `EditModeTestRunner` — runs the EditMode suite inside the open editor (no batchmode project-lock) via **Tools > BalloonParty > Run EditMode Tests**, writing the same `Tools/last-test-run.md` the headless runner produces. No README |

## AutoFieldPropertyDrawer

Subclasses declare one required property and up to three optional overrides:

| Member | Required | What to provide |
|---|---|---|
| `ExcludedFields` | Yes | `HashSet<string>` of serialized field names to skip in the auto pass. These must be handled in `DrawPinnedFields` or `DrawSpecialFields` |
| `DrawPinnedFields` / `GetPinnedFieldsHeight` | No | Fields drawn **above** the auto section — intended for discriminator enums that should always appear at the top (e.g. `_appliesTo` in `NudgeOverride`, `_type` in `ItemSettings` when ordering demands it) |
| `DrawSpecialFields` / `GetSpecialFieldsHeight` | Yes | Fields drawn **below** the auto section — variable-height arrays, conditional fields, and anything needing custom controls |
| `BuildFoldoutLabel` | No | Override to append contextual text to the foldout header (e.g. `Element 0  [Deflect]`, `Element 2  [Bomb]`) |

### Draw order when expanded

```
1. Foldout header        ← BuildFoldoutLabel
2. Pinned fields         ← DrawPinnedFields   (default: nothing)
3. Auto common fields    ← DrawCommonFields via PropertyDrawerHelper
4. Special fields        ← DrawSpecialFields
```

### Adding new fields to a type

- **New common field** — add it to the data class. It appears in the Inspector automatically with a nicified name derived from the field name. No drawer changes needed.
- **New field needing custom layout** — add its serialized name to `ExcludedFields` and handle it in `DrawPinnedFields` or `DrawSpecialFields` (with the matching height method).

## Current drawers using this base

| Drawer | Location | What it customises |
|---|---|---|
| `ItemSettingsDrawer` | `Configuration/Editor/` | `BuildFoldoutLabel` appends `[ItemType]`; special section for Bomb/Laser/Lightning/Paint type-specific fields with section headers. Paint section draws flight duration, arc curve, scale curve, shadow scale curve, sprite scale curve, and spin speed. `_damage` is drawn only for damaging types (hidden for Paint and Shield) |
| `BalloonPrefabEntryDrawer` | `Configuration/Editor/` | Special section handles `_nudgeOverrides` and `_hitVfxOverrides` (variable-height arrays) |
| `HitVfxOverrideDrawer` | `Configuration/Editor/` | `BuildFoldoutLabel` appends `[HitOutcome]`; `_appliesTo` pinned to top |
| `NudgeOverrideDrawer` | `Nudge/Editor/` | `BuildFoldoutLabel` appends `[NudgeType]`; `_appliesTo` pinned to top via `DrawPinnedFields` using `EnumFlagsField`; `_falloff` conditional on Shockwave flag |

## Standalone drawers

These drawers extend `PropertyDrawer` directly and handle their own rendering without the auto-field pattern:

| Drawer | Location | What it customises |
|---|---|---|
| `PaletteColorMaskDrawer` | `Configuration/Editor/` | Renders a bitmask `int` as labeled per-color checkboxes from `GamePalette` |
| `PaletteColorNameDrawer` | `Configuration/Editor/` | Renders a `string` field as a popup of `GamePalette` color names with a color swatch |
| `PaintProfileDrawer` | `Configuration/Editor/` | Renders a `PaintProfile` struct with a foldout (labelled by `PaintSource` flags); conditionally shows Palette Color dropdown or Custom Color field based on `PaintColorMode` |
| `SortingLayerNameDrawer` | `Editor/` | Renders a `[SortingLayerName]` string field as a popup of the project's sorting layers |
| `UnitCircleDrawer` | `Editor/` | Renders a `[UnitCircle]` `Vector2` field as a click-or-drag disc for aiming a normalized direction |
| `LevelRangeEntryDrawer` | `Editor/` | Relabels `LevelRangeEntry` (debug preset) array elements as "Preset N" |
| `LevelGenerationPreview` | `Editor/` | Draws the Level Pacing window's generation settings foldout and read-only "Generated Levels" table (calls `ParametersForLevel` per level; piece lists in tooltips; ▶ plays from that level) |
| `LevelThresholdOverrideDrawer` | `Editor/` | Relabels `LevelThresholdOverride` array elements as "Level N" / "Level N–M" |
| `MetricBindingDrawer` | `Editor/` | Two popups for a `MetricBinding` — which snapshot, then which value out of it — generated from `MetricCatalog`/`TimerCatalog` |

## Custom editors

| Editor | Target | What it does |
|---|---|---|
| `PaintSplashViewEditor` | `PaintSplashView` | Constructs an `EffectViewPreviewPlayer` with a `PaintSplashPreviewModule`. The module handles radial blob flights, arc/scale/shadow/sprite curves, spin, MPB updates, blob particle simulation, and splash particle spawning (prefab-stage-aware). The player manages the animation loop, palette color picker, and config caches. All preview logic is in `EffectPreview/PaintSplashPreviewModule` |
| `ChainLightningViewEditor` | `ChainLightningView` | Constructs an `EffectViewPreviewPlayer` with a `ChainLightningPreviewModule`. The module generates random slot positions via `EditorGridHelper`, fills jagged bolt segments into the view's `LineRenderer`s, and animates forward growth + retraction via a delta-time state machine. All preview logic is in `EffectPreview/ChainLightningPreviewModule` |
| `ProjectileFlightConfigEditor` | `ProjectileFlightConfig` | Adds "Show Limits In Scene" and "Show Aim Fan In Scene" toggles below the default inspector, controlling `MapLimitsSceneOverlay` and `AimFanSceneOverlay` respectively |
| `GameDisplayConfigurationEditor` | `GameDisplayConfiguration` | (in `Configuration/Editor/GameDisplayConfigurationDrawer.cs`) Draws reference world dimensions, the Scene Capture fields, per-aspect-ratio ortho-size previews, and a Scene-view overlay of the reference box + device frames |
| `SceneCaptureServiceEditor` | `SceneCaptureService` | Live play-mode preview of the shared scene-capture RT |
| `ScreenSpaceLightServiceEditor` | `ScreenSpaceLightService` | Live play-mode preview of the light buffer (RGB = bounce, A = shadow) |
| `ColorableBalloonVariantEditor` | `ColorableBalloonVariant` | Palette color picker to preview variant coloring outside Play mode |
| `LaserViewEditor` | `LaserView` | Constructs an `EffectViewPreviewPlayer` with a `LaserPreviewModule`. The module samples the view's animation clip frame-by-frame (`AnimationClip.SampleAnimation`, since `Animator.Update` is unreliable outside Play mode) and re-applies the picked tint after each sample |
| `RainbowBalloonVariantEditor` | `RainbowBalloonVariant` | Adds an allowed-colors mask picker (`EditorGUILayout.MaskField` over `GamePalette`) and an "Apply Bands Preview" button that pushes the mask into the banded shader the way a level's `AllowedColorsMask` would |
| `SpriteShadowBakerEditor` | `SpriteShadowBaker` | Bake button + full shadow-bake pipeline — see `ShadowBake/README.md` |
| `SpriteLayerCombinerEditor` | `SpriteLayerCombiner` | Bake button + sprite-layer flattening pipeline — see `SpriteCombine/README.md` |

## Scene overlays

| Overlay | What it draws |
|---|---|
| `MapLimitsSceneOverlay` | `[InitializeOnLoad]` static class — draws the `ProjectileFlightConfig.LimitsClockwise` map boundary as an orange rectangle with edge-value labels in the Scene view. Active in both edit and play mode regardless of inspector selection. Uses an `EditorAssetCache<ProjectileFlightConfig>` to locate the asset. Toggle persisted via `EditorPrefs` and controllable from the `ProjectileFlightConfigEditor` inspector |
| `AimFanSceneOverlay` | `[InitializeOnLoad]` static class (in `Configuration/Editor/ProjectileFlightConfigEditor.cs`, alongside `MapLimitsSceneOverlay`) — draws one ray per angle the quantized aim can actually reach, from the thrower's spawn point, clipped to the map limits (`WallLimits.TryFindCrossing`). Angles come from the exact `AimAngleGrid.ResolveSweepSampleCount`/`ResolveSweepAngle` helpers (`Shared/`) the Shot Solver and Fire Best Shot cheat sweep with, over the same config-sourced range (`IProjectileFlightConfig.AimAngleMinDegrees`/`AimAngleMaxDegrees`) the thrower itself clamps to, so the picture can't diverge from what those tools — and the player's own aim — consider reachable. Exists to make visible that a portrait board fired up its long axis does NOT map equal angular steps to equal board spacing — near-vertical rays run long and land far apart near the top, side rays hit the near walls and bunch up; the clipping is what shows this, an unclipped equal-length fan would hide it. Off by default; draws nothing when `AimAngleStepDegrees` is 0 (continuous aim has infinitely many reachable angles, so there is no finite fan to draw). Active in both edit and play mode. Toggle persisted via `EditorPrefs` and controllable from the `ProjectileFlightConfigEditor` inspector |

## Menu tools

| Tool | Menu path | What it does |
|---|---|---|
| `CloudNoiseTextureGenerator` | `Tools > BalloonParty > Generate Cloud Noise Texture` | Regenerates `Assets/Textures/Grid/CloudNoiseTileable.png` — the tileable 16-bit noise texture `PuffCloud.shader` fetches per octave |
| `BalloonIdleSwayBaker` | `Tools > BalloonParty > Balloons > Bake Idle Sway` | Re-bakes the plain balloon's idle sway from its Animator controller into `BalloonsConfiguration` |
| `BushBakerWindow` | `Tools > Bush Baker` | Bush branch-map + leaf-atlas baking window (see `Bush/README.md`) |
| `SetMobileTextureSize` | `Assets > Texture > Set Mobile Max Size > {size}` | Sets platform-specific max texture size overrides for iPhone and Android on all selected textures. Sizes: 64, 128, 256, 512, 1024, 2048. "Reset to Default" removes the mobile overrides. Only appears when the selection contains `Texture2D` assets |
| `TextureAuditWindow` | `Assets > Texture > Texture Audit Window` | Opens an editor window pre-populated with all textures from the selected folder(s) or individual texture selection. Shows a sortable table (Name, Source size, Default/iPhone/Android max, Override status). Filters: All, No Override, With Override. Text search by name. Rows without mobile overrides are highlighted orange. Click a name to ping it in the Project view. Select rows → choose a size → Apply/Reset from the bottom bar |
| `ScriptReferenceRemap` | `CONTEXT/MonoBehaviour/Remap Script References` | Remaps script GUID references in a prefab/scene file. From the Inspector "⋮" menu: parses the selected asset's file, finds broken script GUIDs, opens `ScriptSearchPopup` to pick the replacement, and replaces the GUID within that asset file. Designed for class renames that break serialized references |
| `ScriptSearchPopup` | (internal — opened by `ScriptReferenceRemap`) | Searchable dropdown popup similar to Unity's "Add Component" search. Filters all `MonoScript` assets by class name and namespace. Supports keyboard navigation (↑/↓/Enter/Escape) and multi-term search |
| `LevelPacingWindow` | `Tools > BalloonParty > Level Pacing` | Generation settings, generated-level preview, and a spreadsheet-style debug-preset table for `LevelPacingConfiguration` |
| `GameRenderMapsWindow` | `Tools > BalloonParty > Game Render Maps` | Unified play-mode preview of the project's shared render-target "maps" with per-channel RGBA isolation — see `Maps/README.md` |
| `FrameDebuggerDumper` | `Tools > BalloonParty > Dump Frame Debugger`, `Dump Frame Debugger With Step Screenshots` | Dumps the Frame Debugger's captured event list to a diff-friendly text file — see `FrameDump/README.md` |
| `ShotSolverWindow` | `Tools > BalloonParty > Shot Solver` | Play-mode-only tool that sweeps aim angle against the live board and reports which windows reach a target score — see `ShotSolver/README.md` |
| `ShieldChainWindow` | `Tools > BalloonParty > Shield Chains` | Play-mode-only tool that counts how many opening angles collect every shield on the live board and steps through them one at a time in the Scene view — see `Item/README.md`'s *Shield chains* section |
| `GameOverLayoutBuilder` | `Tools > BalloonParty > Game Over > Rebuild Layout` | Rebuilds the game-over screen's panel — see `UI/GameOver/README.md` |
| `HeadsUpBuilder` | `Tools > BalloonParty > HeadsUp > Build Heads-Up Layer`, `Pencil the Strikethrough` | Builds the `HeadsUpLayer` and the line it clones, with its pencil tip and underline, into the `HeadsUps` prefab; redraws the heart trail as a pencil — see `UI/HeadsUp/README.md` |
| `PencilFontBuilder` | `Tools > BalloonParty > HeadsUp > Build Pencil Font` | Makes the Patrick Hand TMP font asset on the pencil shader and sets it on the tooltip — see `UI/HeadsUp/README.md` |
| `LaunchBalloonsBuilder` | `Tools > BalloonParty > Launch > Build Balloons` | Builds the launch screen's three drifting balloons and the settings menu in the Launcher scene, replacing any built before: the big balloon's line and ribbon (taking the label off the `GameStarter` prefab), with its press going through `LaunchChoiceView.Main`, the small Start over balloon with its own, the small Settings balloon whose press opens the menu, every ribbon made its balloon's banner, and the menu (`LaunchSettingsView`) as the launch canvas's last child; call the static `Build()` from automation — see `Game/README.md` |
| `MushroomWallBaker` | `Tools > BalloonParty > Bake Mushroom Wall Catalogue` | Bakes the layouts a meadow level's mushroom walls are dealt from (`Slots/README.md`, *Mushroom placement*): reads the board, the cannon, the aim grid and the mushroom settings as they ship, draws up to 6000 candidate boards for each count of walls, turns away the ones that crowd the cannon (`CannonViewOf`), flies each of the rest from every aim angle with the shot simulator, keeps up to 64 of the ones well inside the settings' band (8 arming angles and 2 angles of window to spare, more than the drift the tests allow a layout between runtimes), and writes `Slots/Actor/MushroomWallCatalogue.Generated.cs`. Run it after changing any of those numbers; `MushroomAimGridTests` fails until it is. `Measure`, `CannonViewOf`, `Stamp` and `Bake` are plain code the tests call, so a bake can also be run outside the Editor. `ShippedBoard` stops with a message naming the scene, the prefab and the axis when it cannot find the thrower's place in the Game scene |
| `MushroomPrefabBuilder` | `Tools > BalloonParty > Meadow > Build Mushroom Prefab` | Builds what a meadow mushroom needs to appear in play, or brings it up to date: the `Mushroom` material, the quad it is drawn on (sized by `Slots/Actor/MushroomQuadRoom` from the mushroom settings on the Level Pacing asset and the material's own swell: the cap swollen and breathed in, the furthest lean and rocking, how far a cut cap's pieces fly, and the shadow at its furthest), the `MushroomSpore` material and the `Spores` particle system the specks are emitted into (a child on the `Effects` layer, over the balloons), the `Mushroom` prefab (on the `Grid` layer, at the bottom of the `Balloons` sorting layer) and the `Mushroom` entry of the grid actor configuration. Shows no dialog and is safe to run again; run it again after changing the mushroom's radius, its furthest lean or how far a cut's pieces go — see `Slots/README.md`, *The mushroom on the board* |
| `UpgradeCardSlotBuilder` | `Tools > BalloonParty > Level Up > Build Upgrade Card Slots` | Builds and wires the level-up popup's upgrade card slots — see `UI/LevelUp/README.md` |
| `TelemetryLogMenu` | `Tools > BalloonParty > Telemetry > Open Log Folder`, `Open Latest Log`, `Log Path To Console` | Shortcuts to the JSON Lines telemetry log under `Application.persistentDataPath` — see `Game/Telemetry/README.md` |
| `ReleaseUploadWindow` | `Tools > BalloonParty > Upload Release` | Builds all three APK variants (release, release+cheats, development), checksums them, then publishes a tagged GitHub release with the APKs attached. `ReleasePublisher` does the API half in C# — no `bash`, `curl`, `jq` or `gh` needed, so it runs the same on Windows as on macOS. Paste the token into the window; it is never written to disk, a log, or a process command line |

