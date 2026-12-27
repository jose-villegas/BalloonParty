# Scenario

The shared field services and the views that render the play-area frame — the visible boundary the
projectile bounces off.

## SkyScatterService

`SkyScatterService.cs` — owns the sky-scatter backdrop: a single stationary quad rendered immediately
after the camera's flat clear colour and behind every other backdrop layer (`BackgroundCloud`, `WallNet`,
`SmokeField`) — a naive 2D stand-in for atmospheric scattering. Unlike `BackgroundFieldService` below it
bakes nothing: the look (a stack of circles sharing one tangent point toward the scene light, growing
outward from the light's own colour to an authored horizon colour, with a slow per-ring wave and
cloud-perturbed edges) lives entirely in `Shaders/BalloonParty/Display/SkyScatter.shader`, driven off
uniforms the shader already has for free — `SceneLight.cginc`'s flat globals (`_SceneLightDir`,
`_SceneLightColor`, `SceneLightAmbientMagnitude()`) and `BackgroundField.cginc`'s shared cloud-density map. The
service's only job is building and sizing the quad once: a plain-C# DI singleton (`IStartable`/
`IDisposable`, no `MonoBehaviour`) that builds the quad via the shared `Shared/Rendering/
QuadRendererBuilder`, assigns the material/sorting
layer/order from `ISkyScatterSettings`, and scales it to `BackdropScale(OverscanMultiplier)`
(`Configuration/GameDisplayExtensions`), one size that covers the view on any screen. It stays stationary and generously oversized rather
than tracking the camera, so a shake or cinematic pan never reveals an edge — the same trade
`BackgroundCloud` makes. Registered in `AppLifetimeScope` (the persistent app root, not
`GameLifetimeScope`) so the sky reads correctly from the Launch begin-screen's first frame. Tuning lives
on `SkyScatterSettings` (`ISkyScatterSettings`: the display material + overscan + sorting layer/order) —
the actual ring count/colours/wave/cloud-distortion knobs are all Properties on the material itself, not
on the settings SO (mirroring how `BackgroundFieldSettings.DensityMaterial` owns the cloud roll's
tuning).

This is the one exception in `Scenario/` to "a `Renderer` is owned by a View, never a plain-C# service":
the quad is built once and never touched again (no `Tick`, no per-frame state), so a `MonoBehaviour`
View would only exist to satisfy `RegisterComponentInHierarchy`'s requirement that the component already
sit in a prefab's serialized hierarchy — a materially riskier hand-edit than the single settings-asset
field reference this design needs instead. If a future revision gives the quad per-frame behaviour
(tracking the camera, reacting to input), split the renderer-owning half into a View at that point rather
than growing this service's Unity-API surface further.

The service also implements `ISkyBackdrop` (`SetVisible`), so the ground can hide the sky while it fully
covers it (see the next section).

## Sky and ground scenarios

`Audio/Routing/DisturbanceSoundRouter` adds a gust on sky, rustling blades on meadow
and a surge on water when a bomb or nuke blasts the board or a piercing shot discharges.
The ambient loops leave room for these sounds. Continuous flight and ordinary ripples
add no environmental impact sound.

Each level is set either in the **sky** (the backdrop above) or on the **ground**, a meadow the board rests
on, so actors that need ground under them (bushes) don't look like they float. Which one is a per-level,
seeded choice: `ILevelPacingConfiguration.ScenarioForLevel` (see `Configuration/README.md`) opens the same way
in every run, so the first ten levels show every scenario: sky on levels 1–3, a first meadow on 4–6, sky on 7
(the first bonus level, on paper, see Paper below) and water from level 8. After that first water it
alternates sky and surface stretches of a rolled length. The rolls mix in the run's seed, so each run lays
out its own, and a retry keeps the same scenario. A meadow arrives under puff clouds and
trades them for bushes as it goes: by the level's place in its stretch, the level generator thins and then
drops the board's puff-cloud actors and grows the bushes, so the meadow's clear second half is its bushiest.
Sky levels never have bushes: the catalogue marks them ground only, and the generator leaves out whatever a level's
scenario doesn't allow (`IContentPiece.AllowedOn`). The same rule keeps Tough and Tougher balloons off the meadow.
The meadow gets mushrooms in their place, 2 on a stretch's first level growing to 4 on its last, and its
unbreakables form only the snake. Today a level only carries its mushroom count: nothing places a mushroom on the
board yet (`Plans/PLAN-MeadowMushrooms.md`).
Plan: `Plans/PLAN-TerrainBiomes.md`.

- `IActiveScenario` / `ActiveScenario`: the model, the scenario the backdrop is on, as a
  `ReactiveProperty<ScenarioShift>`: the kind, and the seconds a mist reveal into it takes (0 for a cut).
  Written only by `Game/Level/ScenarioController`, which cuts to the current level's scenario on run start and
  on an immediate restart, and reveals it over the beat's own length on a level-up Ascent
  (`LevelAscendSettings.AscentSeconds`) and on the restart rise after a loss (`RestartRiseSeconds`, from
  `RestartRiseStartedMessage`, once the new scenery is placed). A saved run continued from the launch screen
  is a reveal too, over `RestartRiseSeconds`: it is told while the launch screen still shows and plays as the
  game does, so the launch screen's sky opens onto the saved meadow, water or page instead of snapping to it.
  A reveal into the scenario already showing changes nothing.
- The mist reveal (`GroundRevealCurve`, pure): sky to ground, a mist rolls in over the sky
  (`IGroundSettings.MistInShare`, the first third), then a hole opens from the middle of the view and grows
  until the meadow fills it. Ground to sky plays the same curve backwards: the meadow closes into the mist,
  which then clears to the sky. The edge wanders from a circle (`RevealEdgeWander`), so it opens like parting
  cloud rather than an iris. The same reveal plays the drop between the layers
  (`GroundRevealCurve.Depth`): the ground sits `RevealDepthZoom` (1.5) times deeper than the sky, and both
  scale about the camera over the beat, so going down the meadow grows into place while the clouds grow
  past, and going up the meadow shrinks away while the clouds settle. Whichever layer the beat ends on
  reaches 1 as it ends, and the one on screen at the start starts at 1, so nothing jumps.
  `GroundRevealPlanner` (pure) decides whether a change cuts, reveals or does nothing, from the shift, the
  navigation and what is showing.
- `View/GroundView.cs`: a `MonoBehaviour` the Game scope creates on a new GameObject
  (`RegisterComponentOnNewGameObject`, so no prefab edit), parented under the Game scope's transform: the
  Game scene is preloaded additively, so an unparented object would land in the Launcher and die with it.
  It builds one stationary floor quad with `QuadRendererBuilder` from `IGroundSettings` (material,
  overscan, sorting order −15: above the sky at −20, below the clouds at −10) on the **Scenario** layer, like
  the sky it replaces, so `SceneCapture` captures the meadow for the GI. Both ground shaders write
  colour only (`ColorMask RGB`): the capture's alpha is its sprite-coverage mask, and a full-screen ground
  writing it would read as one big occluder. The floor draws through its own instance of the material, so a
  reveal can switch its blend state without touching the asset. Over the quad it builds one mesh of grass
  blades (`GrassBladeMesh`, drawn through `MeshRendererBuilder` at sorting order −14) with its own material.
  At rest on ground it shows both, hides the sky (`ISkyBackdrop`, an optional lookup because the sky only
  registers when its settings are wired) and sets the global `_GroundCoverage` to 1; on sky it reverses all
  of it. During a reveal it shows the sky and the ground together, turns on the mist quad, switches the floor
  to premultiplied blending and pushes the hole and the two layers' scales each frame (`_GroundReveal`,
  `_GroundRevealShape`) on unscaled time, like the beats it rides on, and scales the board's content with
  them (`ScenarioContentRoot.SetDepth`: the incoming scenery with the incoming layer, the `Outgoing` holder
  with the outgoing one, so the bushes stay planted on their meadow); at the end it cuts to the target and
  every scale returns to 1. Entering or leaving the Launch
  begin-screen cuts (it is always sky), except that leaving it with a reveal waiting, a continued run's, plays
  that reveal; other navigation leaves a running reveal alone, since the reveal rides
  a beat of its own that navigation doesn't end. It also pushes `_GroundPatchSize` and `_GroundDirt`,
  so the floor and the blades read the same patches and dirt. The quad stays put, but the meadow scrolls with `ScenarioContentRoot`
  (the global `_GroundScroll`, the root's travel times the meadow's scale, pushed in `LateUpdate` after the
  beat moves the root): the bushes stand on
  this ground, so on the Ascent and the restart rise the whole meadow travels in with them. A still ground
  would show them sliding over it. The clouds scroll with the root too, but at a parallax, because they are
  far away. On destroy it hands the App-owned sky and clouds their sky look back and frees the blade mesh and
  the floor's material instance (the floor's quad mesh is shared, so it stays).
- `Shaders/BalloonParty/Scenario/GroundMist.shader`: the reveal's mist, on a second overscanned quad that
  `GroundView` turns on only while a reveal runs, at sorting order −9 (over the cloud backdrop, under the
  paint and the board) on the **Default** layer, which `SceneCapture` leaves out, so the GI never reads
  it as a bright bounce. Thick outside the hole, it thins inward over `MistReach` (1.6 world units), frayed by
  two drifting taps of the shared cloud noise, and it is never thinner than the sky showing through the
  ground's soft edge, so no seam shows. At its thickest it is still see-through (`MistOpacity`, 0.6), so the
  sky shows faintly behind it. Lit by the scene light, so it dims at night.
- `View/GrassBladeMesh.cs`: builds the blade mesh, at the start and when the screen changes shape, from a `GrassBladeLayout` (tile size, spacing,
  seed). A jittered grid over the camera's view plus a margin (`BladeTileMargin`); each blade is a tapered
  five-vertex strip whose vertices all sit on its root, with per-blade randoms for lean, length, shade and sway
  phase. A jittered grid repeats without a seam, so the shader can wrap the roots across the tile as the
  meadow scrolls. Vertices are packed to 12 bytes (root UNorm16, corner SNorm8, randoms UNorm8) and the
  blade count is capped so 16-bit indices always fit: about 9,000 blades (45k vertices) in one draw on a
  9:16 phone at the default spacing.
- `Shaders/BalloonParty/Scenario/GrassBlades.shader`: places, bends and wraps every blade in the vertex
  stage; the fragment stage only writes the interpolated colour. Seen from above, a standing blade shows a
  short stroke leaning one way, swaying in gust waves that roll across the meadow. Each blade reads the grass
  wake once at its root (`_GrassWakeTex`, below): where a ball, a pop, a bomb or a laser stamped the
  disturbance field, the blade turns toward the push and lies down, so it shows its full length, curving from
  its root, and its tip catches the sun. The response saturates (`_WakeBend`, "Wake Response"), so a blade
  answers the first light touch of the wake instead of waiting for the push to build. One
  patch-noise tap per blade turns the tips drier on the floor's lighter patches; a second, the dirt mask,
  dries, shortens and drops out blades across a dirt patch's fade (each at its own point, so the grass frays
  into the dirt). Lit by the scene-light field at its root (`SceneLightTintAtLOD`), like the sprites' VTF
  light: the time of day, plus the local light of pops and items.
- `View/GrassWakeBuffer.cs` + `Shaders/BalloonParty/Scenario/GrassWake.shader`: the grass's own short memory
  of the disturbance field (`Shared/Disturbance/README.md`), owned by `GroundView` and stepped in its
  `LateUpdate` while the ground shows. The shared field holds a push for seconds and spreads it, which suits
  the clouds' slow drift but made the grass feel sluggish. The wake keeps only what the field gained since
  last frame and lets it go on its own recovery (`IGroundSettings.BladeRecoverySeconds`, 0.35 s), so the
  blades snap down as the ball passes and stand back up quickly behind it. Field-sized, in the field's UV
  space, half-float (the push is signed): one small blit and one copy a frame. Restarted each time the ground
  appears, so a push the field still holds doesn't land on the blades at once.
- `Shaders/BalloonParty/Scenario/Ground.shader`: the floor under the blades, five taps per pixel: soft
  darker and lighter patches from the shared tileable cloud noise, and a few large bare-dirt clusters (a
  coarse tap for the cluster, a finer one to fray its outline) that fade into the grass, all over granular
  microdetail (`Include/FloorDetail.cginc`, two taps) that the scene light rakes and a few grains glint in.
  Muted mid-tones, so the saturated balloons stand off the ground and the scene light carries the time of
  day across it; lit per pixel by the scene-light field (`SceneLightTintAt`), so pops and items light it
  locally too. It writes premultiplied colour times the coverage at the pixel: opaque at rest (coverage 1),
  blended over the sky during a reveal. The blades shorten by the same coverage at their root, so outside the hole they collapse and
  draw nothing, and the opaque blades need no blending.
- `Shaders/BalloonParty/Include/Ground.cginc`: the ground's shared globals, all pushed by `GroundView`:
  coverage, scroll, patch size and the dirt settings (`_GroundDirt`), with `GroundPatchUV`, `GroundDirtUV`
  and `GroundDirtMask` so the floor and the blades read the same patches. `GroundCoverageAt(worldPos)` is
  `_GroundCoverage` at rest; while a reveal runs (a uniform branch, so rest pays almost nothing) it is the
  hole: 1 inside, 0 outside, soft over `RevealEdgeSoftness`, from `GroundRevealDistance`, a signed distance
  from the hole's wandering edge built from two sine waves, with no texture so every reader can afford it.
  Every reader follows the hole during a reveal with no change of its own.
  `GroundSceneryAt(worldPos)` is the same hole for the meadow's own scenery, the bushes (`BushLeaf` per leaf,
  `BushBranch` per pixel): through a reveal a bush shows only where its ground does, so going up to the sky the
  outgoing bushes close into the mist with the meadow instead of sliding out over the mist and the sky, and
  coming down the incoming ones open out of it with the meadow. At rest it is 1 whatever the scenario, so a
  bush a debug preset places on a sky level still draws.
  `GroundRevealGroundScale` and `GroundRevealSkyScale` give the two layers' scales (1 at rest), and
  `GroundPointAt` the ground point a world position shows through the meadow's scroll and scale. The floor
  and the blades read their patches, dirt and gusts through it; the blades keep their world spacing so the
  tile still covers the view and only shorten with the scale. `BackgroundCloud` samples its cloud bodies at
  the sky's scale, which is never below 1, so the taps stay inside the view-sized cloud field; the shadows
  it casts on the meadow stay unscaled for the same reason. The puff clouds (`_RestScale`) and the bushes
  (their offset matrix) follow the content root's scale.
  `BackgroundCloud` multiplies its cloud bodies by `1 − coverage × _GroundBodyFade` and keeps the drop
  shadows, so on the ground the clouds read as overhead and out of frame, their shadows drifting over the
  grass. With the bodies fully faded it takes a shadow-only branch that skips the body's lighting.
  `SpriteLightDriven` and `PaintBlob` also read it: their drop shadows normally fade where there is no cloud
  or smoke to land on (`_CLOUD_FADE_ON`), and on the ground they land on the grass instead, so the balloon,
  projectile and paint shadows stay. The GI smear (`ScreenSpaceLightSmear`) gates its shadow the same way.

### Water

The third scenario: the surface stretch right after the first meadow is always **water**
(`ScenarioKind.Water`), so every run meets it on level 8, right after the first bonus level; each surface stretch after that is a
meadow or water by a coin flip. Water levels have no puff clouds or bushes, and nothing on them bounces shots but the
unbreakable balloon; the longer a water level runs, the more of each spawn line is bubble clusters
(`Balloon/Spawner/BalloonSpawner`), except on an extra-colour level, which brings none. Plan: `Plans/PLAN-WaterScenario.md`.

Water is a surface like the meadow, so everything above about reveals, depth, coverage and scrolling
applies to it unchanged; the planner and the curve treat any kind but sky as a surface. Sky always sits
between two surfaces, so a reveal never goes from meadow to water. `GroundView` draws water on the same floor quad
through its own instance of `IGroundSettings.WaterMaterial` (no blades, no grass wake), and swaps the GI's
bounce reference to `WaterBounceReference`.

- `Shaders/BalloonParty/Scenario/Water.shader`: one pass, drawn as a body of water over a sandy bottom.
  The bottom's depth drifts across the level from the shared noise, from sandbanks to deep channels,
  blurred over a few world units (`_DepthBlur`) so the banks fade into the channels with no edge
  between them. It is seen as from a camera above the middle of the screen: a deeper bottom shrinks
  toward the middle and slides slower when the board scrolls, and the surface's slope bends the view of
  it more over deep water.
  The sand carries ripple bands, lit grains (`Include/FloorDetail.cginc`, read nearly unbent by the surface:
  bent fully, grains this fine smear into contour lines) and the caustic net (below), shaded around the
  sand's own colour, never added past it. The water over it absorbs each colour by its own rate per world unit (red first, blue
  last) and scatters its own colour back, so shallows read as sand and deep water as teal. Each simulated
  wave throws a bright band and a dark band on the sand (light focused under its trough, spread under its
  crest) and sheens the surface, whatever the sun's angle; crests read a little lighter and troughs darker.
  On top, slopes facing the sun catch a soft highlight and crests turned just so between the sun and the eye
  glint, and the simulation's foam is drawn as a lace of noise that it fills more of the thicker it is, so
  fading foam breaks into islands and specks. Lit by
  the scene-light field: its brightness in full, so night darkens the pale water as much as the balloons
  over it, and its hue at 0.7 (a warm evening tints the water rather than turning it olive), with
  light above full eased in so a pop's glow doesn't clip to white; premultiplied by `GroundCoverageAt`,
  like the floor.
  Where the simulated surface is pressed far below rest, which only a blast's crater does (below), the
  water is gone and the sand shows bare. The water thins from a trough `_BareFrom` (0.9) rest depths down
  and is gone at `_BareAt` (1.4), whatever the bottom's depth there: a deep channel lies 4.5 world units
  down, far below any trough (a rest depth draws as 0.4), so the column is faded between the two heights,
  not subtracted from. Everything of the surface fades with it: absorption and the water's colour, the
  veil, the bend of the bottom, the caustics and the waves' focus bands, crest shade, sheen, highlight,
  glints and foam. What is left is the sand, `_BareShade` (0.12) darker for being wet. Ordinary impacts
  never reach the first height (a ball's wake dips about 0.45), and every term is multiplied by the share
  of water left or loses a share of what is gone, so anywhere outside a crater each value is exactly what
  it was without craters. It costs about 25 arithmetic statements a pixel (the compiled fragment program
  grew by 5%) and no texture read (37 before and after): the height it works from is already sampled.
- `Shaders/BalloonParty/Include/WaterSurface.cginc`: the surface's slope: a slow swell of two noise layers
  on different headings (the smaller slower, as shorter waves are), travelling with the board, plus the
  simulated waves (below). The slope is what bends the bottom and catches the light.
- `View/WaterRippleBuffer.cs` + `Shaders/BalloonParty/Scenario/WaterRipple.shader`: the water's motion, a
  shallow-water simulation on the GPU over the disturbance field's bounds (`IGroundSettings.
  WaterRippleTexelsPerUnit`, 16; about 86×154 cells on a phone), published as `_WaterRippleTex` (r = height
  above rest, g/b = the flow across each cell's right and top edges, a = foam). Each fixed step (120 a
  second of game time, at most 4 a frame, so a pause holds it) flow runs from high water to low and the
  heights follow, so a dip travels out as a wave. The screen's edges are walls: waves reflect and the water
  sloshes between them. Surface tension pulls on curvature, so short ripples outrun long ones and a splash
  spreads into a train of wavelets; viscosity smooths the flow at the grid's own scale. A face steeper than
  the break slope loses some of the flow climbing it (flow running down it is never held back, or a
  crater's wall would stand as a dam). Foam shows only where a crest (past the foam height) folds
  over sharply in its sharpest direction (past the foam fold), where the normal turns suddenly, and lasts
  a tenth of a second, so it sits on the fold and moves with the crest. Every
  impact the game reports to `Shared/ImpactEventBus` (each step of a ball's flight, pops, bombs, balloons
  gliding in) presses the water for 0.12 s, eased in and out, and drags it along the impact's heading
  (`Impact.Direction`), so a ball leaves a V-shaped wake. The presses
  are splatted as soft quads into a force target once a frame (pass 0), then the steps run (pass 1). Both
  cells on an edge compute its flow from the same texels, so no water appears or leaves. It restarts calm
  whenever water appears. `WaterImpactCollector` (Game scope, `IPostTickable`) copies the bus after Update,
  because the bus clears in VContainer's LateTick, which runs before `GroundView`'s LateUpdate. The tuning
  (wave speed, tension, fade, push, drag, break slope, foam) is on the ripple material.
  The audio router reads the same frame's impacts for large round craters. A piercing wake
  moves water throughout flight, but the sound comes from the discharge at the shattered line.
  **Blasts dig craters.** A press only leans on the water for a moment, and a bomb's is too wide and brief
  to move it. So the bomb and the nuke report a blast with their impact
  (`ImpactEventBus.Blast`: a radius, a strength, seconds), and the water answers it by moving a volume
  (`View/WaterCrater`). While the blast
  lasts, the step shader's `BLASTS_ON` variant carries water across each cell edge by the difference of a
  potential centred on the blast, on top of whatever the flow is doing. The potential,
  `(1 + 2u/3 + u²/6)·e^-u` with `u` the distance in spreads squared, is chosen for what that leaves: a
  crater flat over its inner half, a wall, and past the edge (`_BlastRadius` times the blast's radius) a
  rim a third as tall as the crater is deep. What leaves the middle is what stands in the rim, so no water
  is made or lost, walls included (nothing crosses them, and each blast is mirrored in the four walls and
  corners so its water piles up short of a wall as if thrown back, not all in the last cell). The dig takes
  `_BlastDepth` (3) rest depths per unit of strength out of the middle, fastest at the start and easing to
  nothing over the blast's seconds: the crater opens in the first tenth of a second and is then held open
  against the water flooding back. All along the water answers by its own rules: the rim runs off as a
  wave, and when the dig tires the crater closes from its edge at the wave speed and overshoots into a
  dome in the middle. Where a blast piles water up it foams (`_BlastFoam`). A bomb (radius 1.25, strength
  1, 0.6 s) bares a disc about 0.8 world units in radius for half a second; the nuke (3.5, 1.5, 1 s) bares
  some 4 world units across, to the nearer side of the board, and closes about 2 s after it goes off.
  **A lance leaves a wake.** A piercing shot (a Snipe lance, or a cruise-earned pierce, which is the same
  state on the shot) parts the water under it for its whole flight, from where it is armed to the wall its
  charge ends at (`Projectile/Controller/PierceWake`). Each fixed step it reports two blasts with a line:
  the stretch it flew that step. A blast with a line digs a furrow, not a crater: the same potential runs
  the line from end to end at a steady pace, digging in proportion to the way run, so stretch after stretch
  makes one unbroken furrow, as deep down its middle however the path is cut up, and a shot that stalls
  digs nothing. The furrow opens in the order the lance flew and floods back behind it in the same order.
  One furrow can't both throw a wave and bare only a sliver, since one deep enough to bare the floor bares
  most of its width, so the wake is two: a wide weak one (radius 1.75, strength 0.133: 0.4 of a rest depth
  down, well short of where the water thins) whose water leaves to both sides as two fronts, about as tall
  as a bomb's wave; and a narrow strong one (0.35, 0.5) that bares a sliver of sand about 0.3 world units
  wide under the shot for a tenth of a second. A lance outruns the simulation (up to 93 world units a
  second, 0.75 a step, against a sliver 0.2 wide), so a furrow's dig is given the time to run its stretch
  no faster than 0.8 of its own spreads a step: the sliver follows up to a tenth of a second behind the
  lance instead of breaking into a row of holes. The stretches one straight flight reports in a frame are
  joined into one furrow (`WaterCrater.TryJoin`), so a long frame, which runs many fixed steps at once,
  asks for two digs and not two a step: the fastest lance has about eight going at a time, under the twelve
  the step shader takes, and a hitch can't push stretches out and leave gaps. At the wall where the charge ends (the lance shatters
  what it plowed there, or dies) the wall stamp every shot already leaves carries one small round blast
  (0.75, 0.35, 0.3 s), the wake's full stop: a crater smaller than a bomb's every way, whose ring leaves
  from the wall. A wall a lance only bounces off, still armed, gets none: the wake turns with it.
  The potential is evaluated in the step shader
  from up to 12 blasts handed over as uniforms, not drawn into the force target: the water moved is the
  small difference of two large values, which half floats are too coarse for. `WaterRippleBuffer` gives
  each step the share of the dig its ease came on since the last steps ran, so a crater is as deep at any
  frame rate. The height clamp (8 rest depths either way, from 2) is only a guard: a crater in a corner,
  twice mirrored, reaches 6 down, and clamping what the water really reaches would lose water.
  Three earlier versions failed. Rings drawn straight from the field's push (`sin(k·push + ωt)`) stayed in
  the push's shape and wobbled in place like gel. A wave equation over the height alone, driven by the
  field, sloshed in board-wide blobs, and driven by the impacts its rings interfered into a chop. Rings
  drawn one by one from each impact travelled but never met anything: no flow, tension or resonance, no
  height or breakup (owner).
- `View/WaterCausticBuffer.cs` + `Shaders/BalloonParty/Scenario/WaterCaustics.shader`: the caustics. Each
  frame on water, one blit draws a tile of the moving caustic net into a 256² R8 target that wraps, with
  mips, published as `_WaterCausticTex`. The net is the borders between drifting cells, warped so they
  curve. The water shader lays the tile twice, at two scales and angles (the second varies the first's
  brightness along its lines, so no tiling shows), shifts it away from the sun, splits it into colour
  fringes along the sun and blurs it where the water is deep. The tile is not tied to the view, so it costs
  the same on any screen.

### Paper

Bonus (extra-colour, purple) levels play on a fourth scenario, **paper** (`ScenarioKind.Paper`): a papyrus-like
page the balloons cast their shadows on and every pop leaves a blot of ink on. It is a backdrop, not a place in the
schedule: `LevelBackdrop.BackdropForLevel` (`Configuration/Level/`) is paper wherever
`ILevelPacingConfiguration.IsExtraColorLevel` rolls one and the scheduled scenario everywhere else, and
`ScenarioController` writes that to `ActiveScenario`. The level's content still follows the schedule: a bonus
level in a meadow stretch keeps its meadow's bushes, now drawn standing on the page.

Paper is a surface like the meadow and the water, so at rest everything above applies: `_GroundCoverage` is 1,
the sky is hidden, the clouds fade, and the sprites' drop shadows land on it. The clouds' own shadows don't:
a page lies indoors, and their drifting shadows read as grime on it. `GroundView` publishes how much of the
surface is paper (`BackdropMix.PaperShareOfSurfaces`, the global `_GroundPaper`), and `BackgroundCloud` takes
that share off its ground shadows. It draws on a
quad of its own (`IGroundSettings.PaperMaterial`, sorting order −13: over the floor and the blades, under the
smoke and the clouds), not on the floor quad, because it can arrive straight from the meadow or the water: a bonus
level in a surface stretch has no sky on either side.

- From or to the **sky**, paper comes and goes through the mist reveal, depth and all, like any surface.
- From or to the **meadow or the water** it is a paper swap (`GroundRevealPlanner.IsPaperSwap`): no mist, no
  depth. The floor stays at rest under it, showing the surface arriving or leaving, and the paper quad draws in
  the same wandering hole the mist reveal uses, growing over the beat (`GroundRevealCurve.SwapOpening`): inside
  the hole on the way in, the page spreading out from the middle; outside it on the way out, the page opening
  onto the meadow. `GroundView` keeps `_GroundReveal`'s flag at 0 and passes the hole's radius in it anyway, with
  the swap in `_PaperReveal`, so every other coverage reader stays at rest (both layers cover the screen) and only
  the paper reads the hole. `BackdropMix` carries both surfaces (`Under`), so the grade turns with the hole.

- `Shaders/BalloonParty/Scenario/Paper.shader`: the page, from one baked tile, `Assets/Textures/Scenario/
  PaperTileable.png` (R the paper's tone, GB its slope, A the sheet's smooth undulation), drawn by
  `Tools/art/make_paper.py` (numpy): two layers of pressed strips across each other, long streaks along them,
  loose fibres mostly along the strips, fine grain, a few specks, and a slow undulation of the sheet. No noise
  runs per frame. Six taps: the tile, a second turned and larger tap of it so the repeat never shows, three of
  its undulation read very large for the swells (A holds the undulation alone: the fine relief, magnified that
  much, drew dark streaks), and one of the floors' speckle map (`DetailNoiseTileable`, as in
  `FloorDetail.cginc`) that flags a very sparse share of grains (`_GlintShare`, 0.6%) as specular glints: each is
  a tiny facet with its own tilt and flashes only when it faces the light. The scene light lights it per pixel:
  its relief and its swells shade toward the light field's direction at the pixel, so a pop rakes the fibres from
  where it burst, and the time of day and local light tint it (`SceneLightTintAt`). The tone pulls between
  `_PaperColor` and `_FibreColor`, so a retint needs no rebake. In a swap its edge frays along the fibres (the
  tile's slope), browns a little just inside, and casts a soft shadow on the surface under it, away from the
  light. Premultiplied by its coverage, opaque at rest, writing colour only, like the floor.
- The ink is drawn into the page by the same shader: it reads `SmokeFieldService`'s ink field (`_InkFieldTex`,
  four taps with the colour weighted by opacity, so the empty texels round a blot don't darken its edge) and
  glazes the ink in before the relief and the light, so a blot takes the page's fibres, swells and time of day
  and soaks in rather than lying on top. It is watercolour, not paint: the page is multiplied by a light wash of
  the blot's colour (`_InkWash`), so the paper shows through and a balloon over a blot of its own colour still
  reads. One colour per blot out to a soft edge about a set opacity (`_InkThreshold`, blurred by `_InkBlur`),
  with a stronger dried line just inside the edge (`_InkRim`) and the pigment settling deeper in the fibres'
  darker hollows (`_InkGranulation`). The border wanders: two taps of the cloud noise (`_InkNoiseTex`) push
  the edge about a little (`_InkEdgeWarp`) and lift or drop its level (`_InkEdgeNoise`). It covers the screen
  wherever the page does, and, writing colour only, never reads as a caster to the GI. The ink's taps run only
  while the level inks (`_InkFieldActive`).

The smoke on paper is the same smoke as anywhere; pops and the Paint item ink the page. See
`SmokeFieldService` below.

Shader changes are checked in the editor only; `dotnet build` doesn't compile them.

### Colour grade

The sky, the meadow, the water and the paper each light the board differently, so the same balloon can look a
different colour on each. `ScenarioGradeView` grades the whole frame per scenario to bring them closer.
Each scenario has a grade in `ScenarioGradeSettings` (`IScenarioGradeSettings`): exposure, contrast,
saturation, white balance (temperature and tint), a colour filter, tints for the shadows and the
highlights, and a lift for the shadows. The view builds one global URP Volume with a runtime profile
and writes the grade into it every frame, so edits to the asset show live in Play mode.

All three grades are neutral today. An earlier tuning matched the meadow and the water to the sky's mean
brightness with a shadow lift and less saturation, and it washed the meadow out: a lift adds the same
amount to every channel, which is what haze does, so it costs contrast and colour together. The
backdrops are meant to differ in brightness; what has to stay the same from scene to scene is the
balloons. `Plans/PLAN-ColorBalance.md` has the targets and the measurements: tune a grade against those,
on the balloons, not on the frame's mean.

The grade follows the backdrop, not the schedule. `GroundView` writes `BackdropMix` as it cuts or
reveals: the surface it is on and how much of the screen that surface covers (0 is all sky, 1 all
surface). The view blends from the grade of the layer under it (the sky, or the meadow or the water under
opening paper) to that surface's by that amount, so during a reveal the grade turns with the hole. The Launch screen, which always shows sky, gets the sky's grade.

The pipeline renders in HDR with post-processing always on (see `Plans/PLAN-HDR.md`), and the base look
lives in the URP default volume profile (`Assets/DefaultVolumeProfile.asset`): Neutral tonemapping,
which the game's own grading-LUT shader turns into Khronos PBR Neutral (it leaves colours below 0.76
alone and keeps their hue above; see `Plans/PLAN-ColorBalance.md`), plus +15 contrast and −10
saturation in Color Adjustments. It applies everywhere, the launcher included. The same profile holds the bloom: its threshold sits
above anything a gameplay balloon reaches, so only the emitters that go past white glow (the lightning,
the laser beam, a stacked shield; see `Plans/PLAN-HDR.md`, Phase 2).
The grade's volume sits on top and replaces the base's Color Adjustments, so the view adds the grade's
exposure, contrast and saturation to the base's and multiplies the filters: a grade's numbers are
relative to the base. With `Enabled` off, or the Scenario Grade cheat off, the view disables its volume
and the base look remains. The URP volume stack copies the default profile when it starts, so an edit to
that profile in Play mode shows only after `VolumeManager.instance.OnVolumeProfileChanged(profile)`,
except its Color Adjustments, which the grade view reads every frame.

The HUD canvases render through the HUD overlay camera (`Display/HudCamera`), after post-processing,
so neither the tonemapping nor the grade touches them. The GI's scene capture has its own camera with
post-processing off, so the grade never feeds back into the lighting it is correcting.

## BackgroundFieldService

`BackgroundFieldService.cs` — owns the shared cloud field: an RT (`_BackgroundDensityTex`) blitted from
the `BackgroundFieldDensity` material on a cadence timer rather than every frame (`ICadencedEffect`,
weight 1 — see `Shared/Cadence/README.md`), with the disturbance field baked in so clouds part around a
wall hit or a pop. The cadence gate is bypassed while the scenario root is moving (launch ascend,
level-up, game-over descent), so the density texture never visibly lags the scrolling camera during a
transition. It publishes the RT plus its world bounds as global shader properties, so
every consumer reads the SAME clouds with a single tap rather than each running its own noise. It is
the ONE cloud generator in the project; consumers only sample, never roll their own — currently the
`BackgroundCloud` backdrop, sprite drop-shadows (`SpriteLightDriven`), the GI light smear
(`ScreenSpaceLightSmear`), and the wall net below. The map reaches `EdgeMargin` past the view on every side: a
cloud's drop shadow is read from where the cloud is, `_ShadowDistance` toward the light (on `CloudsBG.mat`), which
near an edge is off the screen. With a margin shorter than that distance, the shadows stretch along the edges.
`BackgroundFieldSettingsTests` holds the two together. When the screen changes shape the map is rebuilt for the new
view (see `Display/README.md`).

It is a **plain-C# DI singleton** — `IStartable/ITickable/IDisposable`, no `MonoBehaviour` and no scene
GameObject — exactly like its siblings `DisturbanceFieldService` / `LightField`. Its bounds
come from `IGameDisplayConfiguration` via the shared `DisturbanceFieldCoordinates` (origin-centered, so
it aligns with the disturbance/light fields and needs no camera). It is registered in `AppLifetimeScope`
— the persistent app root, not the per-run `GameLifetimeScope` — so it exists before either scene loads,
which is what makes the launch begin-screen's clouds live from the first frame rather than depending on
the Game scene's preload. Its tuning lives on `BackgroundFieldSettings` (`IBackgroundFieldSettings`: the
density blit material + resolution + transition parallax). The GPU-side tap is
`Assets/Shaders/BalloonParty/Include/BackgroundField.cginc`; generation is `BackgroundFieldGen.cginc` +
the `BackgroundFieldDensity` blit shader. See `Shared/Disturbance/README.md`.

## SmokeFieldService

`SmokeFieldService.cs` — the smoke trail field: a persistent screen-space RT that accumulates
palette-colored capsule stamps and decays them into animated smoke wisps. The 4th field service
alongside Disturbance, SceneLight, and Background.

**Profile-based stamping:** every stamp originates from a `PaintSource` (`ProjectileTrail`,
`ToughPop`, `ToughBreathing`, `ToughDeflect`, `SnipeSkyLight`: the white trail of the Sharpshooter's falling
light, see `Thrower/README.md`; `MushroomSpores`: the pale dust a meadow mushroom lets go when its cap is hit,
cut or blown off). The service resolves the source to a `PaintProfile`
(via `ISmokeFieldSettings.GetProfile`) that defines radius, opacity, and how color is chosen
(`PaintColorMode.Dynamic` — caller supplies a palette index, `Palette` — profile names a fixed
palette entry, `Custom` — profile carries a fixed RGB color). The public API is:

- `Paint(PaintSource, Vector3, int paletteIndex = -1)` — single stamp.
- `Paint(PaintSource, Vector3 to, Vector3 from, float radius, float opacityScale)` — a capsule with a radius of
  the caller's and the profile's opacity scaled: for a source whose stamps differ in size. `MushroomSpores` is
  the one that uses it: a meadow mushroom's puff is a cone of three or four such capsules, each wider than the
  last (`Slots/Actor/Archetype/MushroomSporeRouter`).
- `PaintScatter(PaintSource, Vector3, int count, float scatterRadius, int paletteIndex = -1)` —
  multiple stamps scattered in a random ring.

**Pipeline:** each frame the projectile is moving, `ProjectileView` calls `Paint` with
`PaintSource.ProjectileTrail` (capsule from previous → current position). The service batches up to
32 stamps per blit pass into `SmokeFieldStamp.shader`, then runs a decay pass
(`SmokeFieldDecay.shader`) that advects, expands, erodes, and fades the accumulated paint. The
result is published as the global `_SmokeTex`, sampled by the display shader.

**Decay model:** wind advection (swinging direction via sin oscillation), turbulent perturbation,
radius expansion, noise erosion, and linear alpha decay — all driven by `_SmokeTime` (which
respects `TimeScaleService` pause/slow-mo). Fresh stamps resist wind (age-based bias); fast projectile
stamps get dampened wind so they don't smear.

**Lifecycle:** clears the RT on `LevelUpDismissedMessage` (new level = blank canvas), on
`GameOverMessage` (descend/game-over = blank canvas) and on `RunResetMessage` (a restart).

**Ink on paper:** while `IActiveScenario` is on paper (and `InkOnPaper` is on), a second field runs beside the
smoke: the ink, its own pair of RTs (`SmokeFieldResources("_InkFieldTex")`) over the same bounds, drawn by the
paper (see Paper above). A source's profile picks its layer (`PaintProfile.Layer`): `Smoke` sources (the trail,
the tough balloon's puffs, the Sharpshooter's light) smoke as they do on any level; `Ink` sources stamp the ink
field, and only on paper. Two do: every pop (`BalloonPopPresenter`, `PaintSource.BalloonPop`, in the balloon's
colour) and the Paint item's blobs (`PaintItemHandler`, `PaintSource.PaintSplash`, in the holder's colour). Both
call `Smear`, which drags the stamp back the way the shot or the blob came for the profile's `Smear` length,
thinning toward the tail, so a blot smears; a pop with no shot behind it (a board clear) leaves a round one.
The ink never decays, and it outlives the smoke: the level-up dismissal and a game over clear only the smoke,
and leaving paper only stops the stamping, so the page keeps its colours through the ascent and the swap out
(and under the game-over screen). The ink clears once the ascent settles (`LevelTransitionCompletedMessage`),
when the page has gone or, on a second paper level in a row, turns to a fresh one, and on a restart
(`RunResetMessage`). Its stamp material overwrites (`_StampOverwrite`): a new blot covers the
colour under it instead of mixing, and its opacity is the strongest stamp's, not their sum, so overlapping
capsules don't swell its edge into scallops. Its stamps measure round (`_StampAspect`; the smoke keeps the
vertical stretch its look was tuned with), ramp their edge over a few texels (the field is coarse, and a short
ramp would step along its grid), and stamp wider than their profile (`PaperStrokeScale`, 1.6).

### SmokeFieldResources

`SmokeFieldResources.cs` — owns the GPU resources: two `ARGBHalf` ping-pong RTs and the stamp +
decay materials (instantiated from the shaders on `ISmokeFieldSettings`). Handles blit-and-swap;
separated from the service so resource lifecycle is testable independently.

### SmokeFieldView

`View/SmokeFieldView.cs` — a `MonoBehaviour` that renders the smoke field RT as visible smoke
behind the cloud backdrop. Builds a quad at startup that covers the view on any screen (`BackdropScale`), assigns the `SmokeTrailDisplay`
material, and sits on the Default sorting layer at order −1 (behind the clouds at 0). Registered via
`RegisterComponentInHierarchy<SmokeFieldView>()`.

### Shaders

| Shader | Role |
|---|---|
| `SmokeFieldStamp` | Capsule SDF batched blit (32 stamps/pass) |
| `SmokeFieldDecay` | Smoke dispersion: wind + turbulence + expansion + erosion + decay |
| `SmokeTrailDisplay` | Display: curl-noise swirl, 5-tap bleed, sigmoid edges, wisp noise, paper grain, sky transmission, shadow lift, scene-light integration |
| `SmokeField.cginc` | Consumer include — exposes global `_SmokeTex` and the field's bounds (`SmokeFieldUV`, which the paper's ink reuses) |

### Configuration

`ISmokeFieldSettings` / `SmokeFieldSettings` SO — stamps shader, decay shader, texels-per-unit,
decay rate, decay tick interval, wind speed/influence/age-bias/direction/swing, and a `PaintProfile[]`
array (each entry maps `PaintSource` flags → radius, opacity, `PaintColorMode`, palette name / custom
color, `Layer`, `Smear`), and the paper's ink: `InkOnPaper`, `PaperStrokeScale`. `GetProfile(PaintSource)`
resolves the active profile for a given source.

## WallNetView

`View/WallNetView.cs` — a `MonoBehaviour` that builds the four **net-strip** meshes framing the play
area, one per edge of the logical play rectangle. It reads that rectangle from the injected
`IProjectileFlightConfig.LimitsClockwise` (unpacked via `WallLimits`), so the visible frame is sourced from
the same rectangle the projectile billiard reflects off — no hand-syncing a separate visual frame.

Each strip is a flat quad band laid **outward** from its wall by `_stripWidth` (away from the play area,
so its reveal never covers the balloons), tessellated into a quad grid (`_cellsPerUnitAlong` ×
`_cellsAcross`) fine enough to deform smoothly. The meshes are built once in `Start` and never rewritten
from C#: all motion lives in the shared net material's vertex stage, so there is zero per-frame CPU. Per
vertex the view bakes:

- **normal** = the edge's outward direction, so the shader can un-extrude each strip to a thin line at
  rest and billow it back out along that same direction.
- **UV0** = `(across 0→1, along 0→1)` — normalised, for the band-edge feather and the unfurl/billow maths.
- **UV1** = the net-pattern tiling (cells kept square: the across cell size sets the along tiling).

The strips render through generated child `MeshRenderer`s sharing `_netMaterial`, on the configured
sorting layer. Registered with `RegisterComponentInHierarchy<WallNetView>()` in `GameScopeRegistration`
so its `IProjectileFlightConfig` injection resolves; the GameObject lives as a static child of the Scenario
prefab (identity transform, so mesh world coordinates map straight through).

The net's motion and look now read two shared fields, not just one:

- **Disturbance** — the material samples the shared `_DisturbanceTex` in the vertex stage (the `BushLeaf`
  precedent): the projectile's existing wall-contact stamp unfurls the strip from a thin resting line to
  its full depth and billows it along the impact direction, and the same disturbance amount shifts the
  net's colour toward a "struck" gradient and pushes its visibility toward `_DisturbVisibilityTarget` —
  no wall-hit event, no CPU sim.
- **Cloud field** — the net's baseline visibility and idle breathing both read `BackgroundFieldService`'s
  shared field via `BackgroundField.cginc`: it fades in only where there's cloud (so it reads as part of
  the clouds rather than a separate frame) and its idle undulation is phase-warped by the cloud noise
  instead of a rigid marching sine.

`WallNetView` also drives a `_TransitionFade` on the material, independent of the fields above: the net
starts hidden, fades in on the first shot (`ProjectileFiredMessage`), and fades back out on a Game
transition (`ScoreLevelUpMessage`, `RunResetMessage`) until the next run's first shot.

See `Assets/Source/Shared/Disturbance/README.md` for the disturbance field.

## Shader

`Assets/Shaders/BalloonParty/Scenario/WallNet.shader` — the shared world-space net material: a
procedural tennis-net pattern (grid lines from UV1, feathered band edges, HDR-emissive tint so bloom
carries the glow) driven by the disturbance-field unfurl/billow/colour-gradient, the cloud-field
visibility/breathing, and the scene-light tint described above. Shader/visual changes are validated
in-editor, not by `dotnet build`.
