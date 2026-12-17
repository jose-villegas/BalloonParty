# Plans

Working design plans and roadmaps. Plans whose work is fully done are deleted from the
repo (git history preserves them); everything listed here has open work, a live trigger,
or a pending evaluation.

## Contents

| File | Description | Status |
|------|-------------|--------|
| `PLAN-ColorBalance.md` | Keeping the eight key colours crisp in every scene at every time of day — research-based targets (CIEDE2000, colour-blind pairs, contrast with the backdrop), measured on the rendered frame; PBR Neutral tonemapper, no lift, balloons keep their hue and fade their colour at night, a darker red; rims for the weakest pairs open | active |
| `PLAN-BubbleClusterHitFeedback.md` | Soap Cluster hit VFX position, spin impulse, and `IBalloonHitHandler` cleanup — not yet actioned | active |
| `PLAN-ContentProduction.md` | Asset and content work required before Phase 8.3 — Deflector, Absorber, Gatekeeper art/prefab/config remaining | active |
| `PLAN-FutureIdeas.md` | Unscheduled backlog of deferred features, improvement concepts, and speculative designs — items graduate into dedicated plans | active |
| `PLAN-GridActorExpansion.md` | Grid actor Phase 8+ — archetypes done; 8.3 procedural placement (blocked on content) and 8.4 difficulty coupling open | active |
| `PLAN-HDR.md` | HDR rendering in the current Gamma pipeline — audit of targets, shaders and materials, effects ranked by payoff against risk, mobile cost, grade re-tune; decided: 32-bit, gated bloom, pops and glitter first; Phase 1 switched in the Editor (Neutral tonemapping, the HUD on its own overlay camera), the device cost open | active |
| `PLAN-HDRColorPipeline.md` | Gamma→Linear color space (Wave A); its HDR wave is replaced by `PLAN-HDR.md` | conditional |
| `PLAN-TerrainBiomes.md` | Seeded biome terrain under the board — hex-bound types, noise-blended, disturbance-reactive, GI-fed; baked-composite architecture with per-task agent assignments | active |
| `PLAN-GameplayTelemetry.md` | Gameplay metrics subsystem — four nested scopes, enum-keyed metric registry, in-game read model for the level-up/game-over popups, decorator-composed export to external analytics; waved with per-task agent assignments | active |
| `PLAN-LightPackage.md` | The 2D lighting (light field and screen-space bounce) as a Unity package of its own, and finishing it for the Asset Store — what the game gives it, what other games need (a moving camera, Linear colour), phases with a go/no-go first, and the store rules that shape it | in progress (the game runs on the package; Phase 3 is next) |
| `Plans.md` | Doxygen index page linking all plans | — |
