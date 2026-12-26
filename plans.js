var plans =
[
    [ "Plans", "plans.html#autotoc_md1128", null ],
    [ "Unbreakable Formations", "plan_unbreakable_formations.html", [
      [ "Unbreakable Formations", "plan_unbreakable_formations.html#autotoc_md1080", [
        [ "Goals", "plan_unbreakable_formations.html#autotoc_md1082", null ],
        [ "How unbreakables move today", "plan_unbreakable_formations.html#autotoc_md1084", null ],
        [ "What makes an unbreakable red", "plan_unbreakable_formations.html#autotoc_md1086", null ],
        [ "The glitter effect", "plan_unbreakable_formations.html#autotoc_md1088", null ],
        [ "Design", "plan_unbreakable_formations.html#autotoc_md1090", [
          [ "Rules", "plan_unbreakable_formations.html#autotoc_md1091", null ],
          [ "Shapes on the hex grid", "plan_unbreakable_formations.html#autotoc_md1092", null ],
          [ "Architecture", "plan_unbreakable_formations.html#autotoc_md1093", null ],
          [ "Settings (IUnbreakableFormationSettings)", "plan_unbreakable_formations.html#autotoc_md1094", null ]
        ] ],
        [ "Open questions", "plan_unbreakable_formations.html#autotoc_md1096", null ],
        [ "Decisions", "plan_unbreakable_formations.html#autotoc_md1097", null ],
        [ "As built", "plan_unbreakable_formations.html#autotoc_md1099", [
          [ "Second pass: several formations and reinforcements (2026-11-13)", "plan_unbreakable_formations.html#autotoc_md1100", null ]
        ] ],
        [ "Phases", "plan_unbreakable_formations.html#autotoc_md1101", [
          [ "Phase 1: Formation logic", "plan_unbreakable_formations.html#autotoc_md1102", null ],
          [ "Phase 2: Visuals", "plan_unbreakable_formations.html#autotoc_md1103", null ],
          [ "Phase 3: Docs and playtest", "plan_unbreakable_formations.html#autotoc_md1104", null ]
        ] ],
        [ "Risks", "plan_unbreakable_formations.html#autotoc_md1106", null ]
      ] ]
    ] ],
    [ "Bubble Cluster Hit Feedback", "plan_bubble_cluster_hit_feedback.html", [
      [ "Bubble Cluster Hit Feedback", "plan_bubble_cluster_hit_feedback.html#autotoc_md387", [
        [ "Goals", "plan_bubble_cluster_hit_feedback.html#autotoc_md389", null ],
        [ "Root cause of the existing laser rotation bug", "plan_bubble_cluster_hit_feedback.html#autotoc_md391", null ],
        [ "New interface — IBalloonHitHandler", "plan_bubble_cluster_hit_feedback.html#autotoc_md393", null ],
        [ "Discovery and caching", "plan_bubble_cluster_hit_feedback.html#autotoc_md395", [
          [ "Root components — cache at Bind() time", "plan_bubble_cluster_hit_feedback.html#autotoc_md396", null ],
          [ "Item visual components — register via ItemDisplayService", "plan_bubble_cluster_hit_feedback.html#autotoc_md397", null ],
          [ "What goes away", "plan_bubble_cluster_hit_feedback.html#autotoc_md398", null ]
        ] ],
        [ "BalloonView changes", "plan_bubble_cluster_hit_feedback.html#autotoc_md400", [
          [ "New methods", "plan_bubble_cluster_hit_feedback.html#autotoc_md401", null ],
          [ "Removed", "plan_bubble_cluster_hit_feedback.html#autotoc_md402", null ],
          [ "Internal", "plan_bubble_cluster_hit_feedback.html#autotoc_md403", null ]
        ] ],
        [ "BalloonController changes", "plan_bubble_cluster_hit_feedback.html#autotoc_md405", null ],
        [ "SoapBubbleClusterVariant — implements IBalloonHitHandler", "plan_bubble_cluster_hit_feedback.html#autotoc_md407", [
          [ "C# mirror of shader bubble layouts", "plan_bubble_cluster_hit_feedback.html#autotoc_md408", null ],
          [ "GetVfxWorldPosition", "plan_bubble_cluster_hit_feedback.html#autotoc_md409", null ],
          [ "OnHit — spin impulse", "plan_bubble_cluster_hit_feedback.html#autotoc_md410", null ],
          [ "OnPrePop", "plan_bubble_cluster_hit_feedback.html#autotoc_md411", null ]
        ] ],
        [ "LaserItemRotation — migrates to IBalloonHitHandler", "plan_bubble_cluster_hit_feedback.html#autotoc_md413", null ],
        [ "File summary", "plan_bubble_cluster_hit_feedback.html#autotoc_md415", null ],
        [ "Open questions", "plan_bubble_cluster_hit_feedback.html#autotoc_md417", null ]
      ] ]
    ] ],
    [ "Grid Actor Expansion — Phase 8+", "plan_grid_actor_expansion.html", [
      [ "Grid Actor Expansion — Phase 8+", "plan_grid_actor_expansion.html#autotoc_md688", [
        [ "Orientation", "plan_grid_actor_expansion.html#autotoc_md690", null ],
        [ "Actor Vocabulary — Design Reference", "plan_grid_actor_expansion.html#autotoc_md692", [
          [ "Balloon archetypes", "plan_grid_actor_expansion.html#autotoc_md693", null ],
          [ "Grid actor archetypes", "plan_grid_actor_expansion.html#autotoc_md694", null ],
          [ "Hit controller pattern for non-balloon actors", "plan_grid_actor_expansion.html#autotoc_md695", null ]
        ] ],
        [ "Phases", "plan_grid_actor_expansion.html#autotoc_md697", [
          [ "✅ Phase 8.0 — Spawner Coordination", "plan_grid_actor_expansion.html#autotoc_md699", [
            [ "What was built", "plan_grid_actor_expansion.html#autotoc_md700", null ]
          ] ],
          [ "✅ Phase 8.1a — Absorb Routing", "plan_grid_actor_expansion.html#autotoc_md702", [
            [ "What was built", "plan_grid_actor_expansion.html#autotoc_md703", null ]
          ] ],
          [ "✅ Phase 8.1b — DamageContext API Migration", "plan_grid_actor_expansion.html#autotoc_md705", [
            [ "What was built", "plan_grid_actor_expansion.html#autotoc_md706", null ]
          ] ],
          [ "Phase 8.1c — UnbreakableBalloonModel + BalloonModelBase Cleanup", "plan_grid_actor_expansion.html#autotoc_md708", [
            [ "UnbreakableBalloonModel", "plan_grid_actor_expansion.html#autotoc_md709", null ],
            [ "ScoreValue on BalloonModelBase", "plan_grid_actor_expansion.html#autotoc_md710", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md711", null ]
          ] ],
          [ "Phase 8.2a — Structural Actors (Puff + Bush)", "plan_grid_actor_expansion.html#autotoc_md713", [
            [ "Folder structure", "plan_grid_actor_expansion.html#autotoc_md714", null ],
            [ "Files", "plan_grid_actor_expansion.html#autotoc_md715", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md716", null ]
          ] ],
          [ "Phase 8.2b — Indestructible Hitable Actors (Deflector + Absorber)", "plan_grid_actor_expansion.html#autotoc_md718", [
            [ "Files", "plan_grid_actor_expansion.html#autotoc_md719", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md720", null ]
          ] ],
          [ "Phase 8.2c — Gatekeeper + GridActorHitController", "plan_grid_actor_expansion.html#autotoc_md722", [
            [ "Files", "plan_grid_actor_expansion.html#autotoc_md723", null ],
            [ "GatekeeperActorModel", "plan_grid_actor_expansion.html#autotoc_md724", null ],
            [ "GridActorHitController", "plan_grid_actor_expansion.html#autotoc_md725", null ],
            [ "NudgeOverrides cleanup on BalloonModelBase", "plan_grid_actor_expansion.html#autotoc_md726", null ],
            [ "NudgeService decoupling (done alongside 8.2c)", "plan_grid_actor_expansion.html#autotoc_md727", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md728", null ]
          ] ],
          [ "Phase 8.3 — Procedural Placement Engine", "plan_grid_actor_expansion.html#autotoc_md730", [
            [ "Design", "plan_grid_actor_expansion.html#autotoc_md731", null ],
            [ "Migration path", "plan_grid_actor_expansion.html#autotoc_md732", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md733", null ]
          ] ],
          [ "Phase 8.4 — Difficulty + Level Coupling", "plan_grid_actor_expansion.html#autotoc_md735", [
            [ "Design", "plan_grid_actor_expansion.html#autotoc_md736", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md737", null ]
          ] ]
        ] ],
        [ "Open Questions", "plan_grid_actor_expansion.html#autotoc_md739", null ],
        [ "Current State", "plan_grid_actor_expansion.html#autotoc_md741", null ]
      ] ]
    ] ],
    [ "Content Production Plan — Pre-8.3 Assets", "plan_content_production.html", [
      [ "Content Production Plan — Pre-8.3 Assets", "plan_content_production.html#autotoc_md457", [
        [ "Context", "plan_content_production.html#autotoc_md459", null ],
        [ "Asset status overview", "plan_content_production.html#autotoc_md461", null ],
        [ "Shared infrastructure needed", "plan_content_production.html#autotoc_md463", [
          [ "IHasScoreColor — score attribution ✅ Complete", "plan_content_production.html#autotoc_md464", null ],
          [ "GridActorConfiguration ScriptableObject", "plan_content_production.html#autotoc_md466", null ],
          [ "GridActorView prefab root pattern", "plan_content_production.html#autotoc_md467", null ]
        ] ],
        [ "Per-actor detail", "plan_content_production.html#autotoc_md469", [
          [ "Soap Cluster ✅ Done", "plan_content_production.html#autotoc_md471", null ],
          [ "Puff ✅ Done", "plan_content_production.html#autotoc_md473", null ],
          [ "Bush ✅ Done", "plan_content_production.html#autotoc_md475", null ],
          [ "Deflector", "plan_content_production.html#autotoc_md477", null ],
          [ "Absorber", "plan_content_production.html#autotoc_md479", null ],
          [ "Gatekeeper", "plan_content_production.html#autotoc_md481", null ]
        ] ],
        [ "Suggested production order", "plan_content_production.html#autotoc_md483", null ],
        [ "Asset folder conventions", "plan_content_production.html#autotoc_md485", null ],
        [ "Open questions for art direction", "plan_content_production.html#autotoc_md487", null ]
      ] ]
    ] ],
    [ "Future Ideas & Improvements", "plan_future_ideas.html", [
      [ "Future Ideas & Improvements", "plan_future_ideas.html#autotoc_md556", [
        [ "1 — VFX Improvements", "plan_future_ideas.html#autotoc_md558", [
          [ "1.1 Unbreakable Pop VFX — Falling Debris", "plan_future_ideas.html#autotoc_md559", null ],
          [ "1.2 Soap Cluster Pop VFX", "plan_future_ideas.html#autotoc_md560", null ],
          [ "1.3 Deflector Bounce VFX", "plan_future_ideas.html#autotoc_md561", null ],
          [ "1.4 Absorber Consume VFX", "plan_future_ideas.html#autotoc_md562", null ],
          [ "1.5 Gatekeeper Hit + Break VFX", "plan_future_ideas.html#autotoc_md563", null ]
        ] ],
        [ "2 — Spawn Weights, Pity System & Streak Balancing", "plan_future_ideas.html#autotoc_md565", [
          [ "2.1 Per-Level Balloon & Item Weights", "plan_future_ideas.html#autotoc_md566", null ],
          [ "2.2 Pity System for Weight Randoms", "plan_future_ideas.html#autotoc_md567", null ],
          [ "2.3 Color Streak Balancing", "plan_future_ideas.html#autotoc_md568", null ],
          [ "2.4 Full Grid Clear-Out Calculation", "plan_future_ideas.html#autotoc_md569", null ]
        ] ],
        [ "3 — Custom Level Editor", "plan_future_ideas.html#autotoc_md571", [
          [ "3.1 Level Sequence Model", "plan_future_ideas.html#autotoc_md572", null ],
          [ "3.2 LevelDefinition ScriptableObject", "plan_future_ideas.html#autotoc_md573", null ],
          [ "3.3 Custom Level Editor Window (Unity Editor)", "plan_future_ideas.html#autotoc_md574", null ],
          [ "3.4 Level Sequence Integration", "plan_future_ideas.html#autotoc_md575", null ]
        ] ],
        [ "4 — Tutorial System & Pacing", "plan_future_ideas.html#autotoc_md577", [
          [ "4.1 Tutorial Trigger System", "plan_future_ideas.html#autotoc_md578", null ],
          [ "4.2 Tutorial Sequence Definition", "plan_future_ideas.html#autotoc_md579", null ],
          [ "4.3 Pacing — Suggested Actor Introduction Order", "plan_future_ideas.html#autotoc_md580", null ],
          [ "4.4 Tutorial UI", "plan_future_ideas.html#autotoc_md581", null ],
          [ "4.5 Persistence", "plan_future_ideas.html#autotoc_md582", null ]
        ] ],
        [ "5 — Relocated Future Ideas", "plan_future_ideas.html#autotoc_md584", [
          [ "5.1 Soap Cluster Merge (from PLAN-ContentProduction + PLAN-GridActorExpansion)", "plan_future_ideas.html#autotoc_md585", null ],
          [ "5.2 Unbreakable Roam (from PLAN-ContentProduction) — ✅ SHIPPED 2026-07-12", "plan_future_ideas.html#autotoc_md586", null ],
          [ "5.3 New Balloon Archetypes (from PLAN-GridActorExpansion)", "plan_future_ideas.html#autotoc_md587", null ],
          [ "5.4 New Grid Actor Archetypes (from PLAN-GridActorExpansion)", "plan_future_ideas.html#autotoc_md588", null ],
          [ "5.5 IPassThrough Behaviour Extensions (from PLAN-GridActorExpansion)", "plan_future_ideas.html#autotoc_md589", null ],
          [ "5.6 Spider Web Obstacle (from PLAN-SpiderWeb)", "plan_future_ideas.html#autotoc_md590", null ]
        ] ],
        [ "6 — Puff Cloud Polish & Performance", "plan_future_ideas.html#autotoc_md592", [
          [ "6.1 Visual Polish", "plan_future_ideas.html#autotoc_md593", null ],
          [ "6.2 Performance & Device Scaling", "plan_future_ideas.html#autotoc_md594", null ],
          [ "6.3 Edge Cases", "plan_future_ideas.html#autotoc_md595", null ]
        ] ],
        [ "7 — Vertical Cloud Drift", "plan_future_ideas.html#autotoc_md597", null ],
        [ "8 — Timed Release: Balloon Pass-Through Delay", "plan_future_ideas.html#autotoc_md599", [
          [ "8.1 Current Behaviour", "plan_future_ideas.html#autotoc_md600", null ],
          [ "8.2 Proposed Flow", "plan_future_ideas.html#autotoc_md601", null ],
          [ "8.3 Model Sketch", "plan_future_ideas.html#autotoc_md602", null ],
          [ "8.4 Balancer Changes", "plan_future_ideas.html#autotoc_md603", null ],
          [ "8.5 Visual Feedback", "plan_future_ideas.html#autotoc_md604", null ],
          [ "8.6 Relationship to Existing Pass-Through Ideas", "plan_future_ideas.html#autotoc_md605", null ],
          [ "8.7 Open Questions", "plan_future_ideas.html#autotoc_md606", null ]
        ] ],
        [ "Open Questions", "plan_future_ideas.html#autotoc_md608", null ],
        [ "9 — Quality Settings System", "plan_future_ideas.html#autotoc_md610", [
          [ "9.1 Architecture", "plan_future_ideas.html#autotoc_md611", null ],
          [ "9.2 Parameter Inventory", "plan_future_ideas.html#autotoc_md612", [
            [ "Shader Keywords (GPU cost)", "plan_future_ideas.html#autotoc_md613", null ],
            [ "Disturbance Field (GPU + memory)", "plan_future_ideas.html#autotoc_md614", null ],
            [ "Unbreakable Balloon GrabPass (GPU — single highest-cost operation)", "plan_future_ideas.html#autotoc_md615", null ],
            [ "Particle VFX (GPU fill rate + CPU simulation)", "plan_future_ideas.html#autotoc_md616", null ],
            [ "Projectile Trail (GPU fill rate)", "plan_future_ideas.html#autotoc_md617", null ],
            [ "Procedural Shader Octave Count", "plan_future_ideas.html#autotoc_md618", null ],
            [ "Animation Quality", "plan_future_ideas.html#autotoc_md619", null ],
            [ "Pool Sizes", "plan_future_ideas.html#autotoc_md620", null ]
          ] ],
          [ "9.3 Suggested Tier Thresholds", "plan_future_ideas.html#autotoc_md621", null ],
          [ "9.4 Implementation Priorities", "plan_future_ideas.html#autotoc_md622", null ],
          [ "9.5 Open Questions", "plan_future_ideas.html#autotoc_md623", null ]
        ] ],
        [ "10 — Baked Noise Texture for Puff Clouds", "plan_future_ideas.html#autotoc_md625", null ],
        [ "11 — Runtime Bush Baking at Preload", "plan_future_ideas.html#autotoc_md627", null ],
        [ "12 — Losing Conditions", "plan_future_ideas.html#autotoc_md629", [
          [ "12.1 Grid encroachment — the natural fit (Puzzle Bobble lineage)", "plan_future_ideas.html#autotoc_md630", null ],
          [ "12.2 Resource economy — make the existing Shield item matter", "plan_future_ideas.html#autotoc_md631", null ],
          [ "12.3 Clock / turn pressure — score-attack flavor", "plan_future_ideas.html#autotoc_md632", null ],
          [ "12.4 Lockout / soft-lock (safety net, not a headline mechanic)", "plan_future_ideas.html#autotoc_md633", null ],
          [ "12.5 How these compose", "plan_future_ideas.html#autotoc_md634", null ]
        ] ],
        [ "13 — Roguelike Run Modifiers (Unlockables)", "plan_future_ideas.html#autotoc_md636", [
          [ "13.1 Concept", "plan_future_ideas.html#autotoc_md637", null ],
          [ "13.2 When unlocks are offered", "plan_future_ideas.html#autotoc_md638", null ],
          [ "13.3 Model sketch", "plan_future_ideas.html#autotoc_md639", null ],
          [ "13.4 Passive modifier ideas", "plan_future_ideas.html#autotoc_md640", null ],
          [ "13.5 Active \"spawn now\" + grid-effect ideas", "plan_future_ideas.html#autotoc_md641", null ],
          [ "13.6 Integration points (existing systems)", "plan_future_ideas.html#autotoc_md642", null ],
          [ "13.7 Card presentation (the open visual question)", "plan_future_ideas.html#autotoc_md643", null ],
          [ "13.8 Open questions", "plan_future_ideas.html#autotoc_md644", null ]
        ] ],
        [ "14 — Level Pacing Follow-ups (post-ship)", "plan_future_ideas.html#autotoc_md646", [
          [ "14.1 Jump-to-level cheat — ✅ SHIPPED", "plan_future_ideas.html#autotoc_md647", null ],
          [ "14.2 Extract a shared LevelPacingValidator — ✅ SHIPPED", "plan_future_ideas.html#autotoc_md648", null ],
          [ "14.3 Escalate LevelDifficultyResolver.FallbackParameters to a hard failure", "plan_future_ideas.html#autotoc_md649", null ]
        ] ],
        [ "15 — Level-Up Point Carry-Over (2026-07-18)", "plan_future_ideas.html#autotoc_md650", null ],
        [ "16 — Grand Antiprism: the 100 denomination (2026-07-19)", "plan_future_ideas.html#autotoc_md651", null ],
        [ "Bush Visual Polish", "plan_future_ideas.html#autotoc_md653", null ]
      ] ]
    ] ],
    [ "HDR Rendering", "plan_hdr.html", [
      [ "HDR rendering — where the range goes, and how to switch it on", "plan_hdr.html#autotoc_md742", [
        [ "What HDR buys this game", "plan_hdr.html#autotoc_md744", null ],
        [ "The pipeline today (verified 2026-11-10)", "plan_hdr.html#autotoc_md746", [
          [ "Offscreen cameras and render targets", "plan_hdr.html#autotoc_md747", null ]
        ] ],
        [ "Where the range goes — the asset sweep", "plan_hdr.html#autotoc_md749", [
          [ "Tier 1 — large payoff, little or no new authoring", "plan_hdr.html#autotoc_md750", null ],
          [ "Tier 2 — good payoff, needs authoring or a small shader change", "plan_hdr.html#autotoc_md751", null ],
          [ "Tier 3 — leave alone, or watch for damage", "plan_hdr.html#autotoc_md752", null ]
        ] ],
        [ "Cost and trade-offs", "plan_hdr.html#autotoc_md754", [
          [ "Format", "plan_hdr.html#autotoc_md755", null ],
          [ "Fixed cost of HDR", "plan_hdr.html#autotoc_md756", null ],
          [ "Bloom", "plan_hdr.html#autotoc_md757", null ],
          [ "On-tile post-processing", "plan_hdr.html#autotoc_md758", null ],
          [ "Platforms", "plan_hdr.html#autotoc_md759", null ],
          [ "Gamma colour space", "plan_hdr.html#autotoc_md760", null ],
          [ "What happens to the scenario grade", "plan_hdr.html#autotoc_md761", null ]
        ] ],
        [ "Phases", "plan_hdr.html#autotoc_md763", [
          [ "Phase 0 — prep that changes nothing on screen", "plan_hdr.html#autotoc_md764", null ],
          [ "Phase 1 — switch the pipeline (Editor, with the user)", "plan_hdr.html#autotoc_md765", [
            [ "Findings from the Editor (2026-11-11)", "plan_hdr.html#autotoc_md766", null ]
          ] ],
          [ "Phase 2 — the effects that should glow", "plan_hdr.html#autotoc_md767", null ],
          [ "Phase 3 — bloom on device", "plan_hdr.html#autotoc_md768", null ],
          [ "Phase 4 — optional follow-ups", "plan_hdr.html#autotoc_md769", null ]
        ] ],
        [ "Decisions (2026-11-10)", "plan_hdr.html#autotoc_md771", [
          [ "What ACES meant for this plan (superseded by Neutral)", "plan_hdr.html#autotoc_md772", null ]
        ] ]
      ] ]
    ] ],
    [ "Colour Balance", "plan_color_balance.html", [
      [ "Colour balance — crisp gameplay colours over every scene", "plan_color_balance.html#autotoc_md440", [
        [ "The eight colours", "plan_color_balance.html#autotoc_md442", null ],
        [ "What the research says", "plan_color_balance.html#autotoc_md444", null ],
        [ "Targets", "plan_color_balance.html#autotoc_md446", null ],
        [ "Phases", "plan_color_balance.html#autotoc_md448", [
          [ "Phase 1 — a hue-preserving tonemapper, and no lift · done", "plan_color_balance.html#autotoc_md449", null ],
          [ "Phase 2 — night darkens the backdrop, not the balloons · balloon body done", "plan_color_balance.html#autotoc_md450", null ],
          [ "Phase 3 — palette · red done", "plan_color_balance.html#autotoc_md451", null ],
          [ "Phase 4 — glow only on emitters", "plan_color_balance.html#autotoc_md452", null ]
        ] ],
        [ "Measurements", "plan_color_balance.html#autotoc_md454", null ],
        [ "References", "plan_color_balance.html#autotoc_md456", null ]
      ] ]
    ] ],
    [ "HDR Color Pipeline", "plan_hdr_color_pipeline.html", [
      [ "HDR Color Pipeline — migration plan", "plan_hdr_color_pipeline.html#autotoc_md773", [
        [ "Decision & scope", "plan_hdr_color_pipeline.html#autotoc_md775", null ],
        [ "Verified inventory (2026-07-11)", "plan_hdr_color_pipeline.html#autotoc_md776", null ],
        [ "Task plan", "plan_hdr_color_pipeline.html#autotoc_md777", [
          [ "Dependency graph", "plan_hdr_color_pipeline.html#autotoc_md778", null ],
          [ "Wave A — Linear color space (the foundation, and the cost gate)", "plan_hdr_color_pipeline.html#autotoc_md779", [
            [ "A0 — Baseline captures · P0 · S", "plan_hdr_color_pipeline.html#autotoc_md780", null ],
            [ "A1 — Flip to Linear · P0 · S (mechanical) — do NOT merge without A2", "plan_hdr_color_pipeline.html#autotoc_md781", null ],
            [ "A2 — Look re-tune · P0 · L — art-driven, art-led", "plan_hdr_color_pipeline.html#autotoc_md782", null ],
            [ "A-gate — parity/quality sign-off + perf sanity", "plan_hdr_color_pipeline.html#autotoc_md783", null ]
          ] ],
          [ "Wave B — HDR rendering + post + bloom", "plan_hdr_color_pipeline.html#autotoc_md784", [
            [ "B1 — HDR target + post scaffold · P0 · S", "plan_hdr_color_pipeline.html#autotoc_md785", null ],
            [ "B2 — Tonemapping · P0 · S", "plan_hdr_color_pipeline.html#autotoc_md786", null ],
            [ "B3 — Emissive authoring path · P1 · M", "plan_hdr_color_pipeline.html#autotoc_md787", null ],
            [ "B4 — Bloom · P1 · S–M", "plan_hdr_color_pipeline.html#autotoc_md788", null ],
            [ "B5 — Tooling: Render Maps HDR view · P2 · S (parallel after B1)", "plan_hdr_color_pipeline.html#autotoc_md789", null ],
            [ "B6 — GI/capture chain under HDR · P1 · M", "plan_hdr_color_pipeline.html#autotoc_md790", null ],
            [ "B-gate — device sign-off", "plan_hdr_color_pipeline.html#autotoc_md791", null ]
          ] ],
          [ "Wave C — HDR display output · deferred, own trigger", "plan_hdr_color_pipeline.html#autotoc_md792", null ]
        ] ],
        [ "Open questions (answer at execution time)", "plan_hdr_color_pipeline.html#autotoc_md793", null ]
      ] ]
    ] ],
    [ "Terrain & Biomes", "plan_terrain_biomes.html", [
      [ "Terrain & Biomes: sky and ground scenarios", "plan_terrain_biomes.html#autotoc_md1063", [
        [ "Why now", "plan_terrain_biomes.html#autotoc_md1065", null ],
        [ "Verified inventory (2026-11-08)", "plan_terrain_biomes.html#autotoc_md1066", null ],
        [ "The smallest version", "plan_terrain_biomes.html#autotoc_md1067", [
          [ "Which levels are ground", "plan_terrain_biomes.html#autotoc_md1068", null ],
          [ "How it looks", "plan_terrain_biomes.html#autotoc_md1069", null ],
          [ "Performance (mobile, 120 Hz = 8.33 ms frame)", "plan_terrain_biomes.html#autotoc_md1070", null ],
          [ "What it reuses", "plan_terrain_biomes.html#autotoc_md1071", null ],
          [ "Shape (MVC)", "plan_terrain_biomes.html#autotoc_md1072", null ],
          [ "Phases", "plan_terrain_biomes.html#autotoc_md1073", null ]
        ] ],
        [ "Decisions (signed off 2026-11-08)", "plan_terrain_biomes.html#autotoc_md1074", null ],
        [ "In-editor checks for phase 1", "plan_terrain_biomes.html#autotoc_md1075", null ],
        [ "In-editor checks for phase 2", "plan_terrain_biomes.html#autotoc_md1076", null ],
        [ "Follow-ups from the phase 1 optimizer review", "plan_terrain_biomes.html#autotoc_md1077", null ],
        [ "Later: the full biome system (unscheduled)", "plan_terrain_biomes.html#autotoc_md1079", null ]
      ] ]
    ] ],
    [ "Water Scenario & Bubble Merge", "plan_water_scenario.html", [
      [ "Water scenario, rising bubbles and the bubble merge", "plan_water_scenario.html#autotoc_md1107", [
        [ "Owner direction (2026-11-10)", "plan_water_scenario.html#autotoc_md1109", null ],
        [ "What exists (verified 2026-11-10)", "plan_water_scenario.html#autotoc_md1110", null ],
        [ "Design", "plan_water_scenario.html#autotoc_md1111", [
          [ "Water in the schedule", "plan_water_scenario.html#autotoc_md1112", null ],
          [ "The water backdrop", "plan_water_scenario.html#autotoc_md1113", [
            [ "Blasts dig craters (2026-11-18)", "plan_water_scenario.html#autotoc_md1114", null ]
          ] ],
          [ "Bubbles that build up on water", "plan_water_scenario.html#autotoc_md1115", null ],
          [ "The merge", "plan_water_scenario.html#autotoc_md1116", null ]
        ] ],
        [ "Owner decisions (2026-11-10)", "plan_water_scenario.html#autotoc_md1117", null ],
        [ "Phases", "plan_water_scenario.html#autotoc_md1118", null ]
      ] ]
    ] ],
    [ "Ripe Bubble Cluster", "plan_ripe_bubble_cluster.html", [
      [ "The ripe bubble cluster: a full cluster is a bomb with a fuse", "plan_ripe_bubble_cluster.html#autotoc_md1020", [
        [ "Owner direction (2026-11-18)", "plan_ripe_bubble_cluster.html#autotoc_md1022", null ],
        [ "What exists (verified 2026-11-18)", "plan_ripe_bubble_cluster.html#autotoc_md1023", null ],
        [ "The mechanic", "plan_ripe_bubble_cluster.html#autotoc_md1024", [
          [ "Ripening and the fuse", "plan_ripe_bubble_cluster.html#autotoc_md1025", null ],
          [ "Merging on the beat", "plan_ripe_bubble_cluster.html#autotoc_md1026", null ],
          [ "Room for full clusters", "plan_ripe_bubble_cluster.html#autotoc_md1027", null ],
          [ "Popped in time: the ripple", "plan_ripe_bubble_cluster.html#autotoc_md1028", null ],
          [ "Fuse runs out: the foam", "plan_ripe_bubble_cluster.html#autotoc_md1029", null ]
        ] ],
        [ "Architecture", "plan_ripe_bubble_cluster.html#autotoc_md1030", [
          [ "The coat: why it is state on the balloon", "plan_ripe_bubble_cluster.html#autotoc_md1031", null ]
        ] ],
        [ "Presentation", "plan_ripe_bubble_cluster.html#autotoc_md1032", null ],
        [ "Settings", "plan_ripe_bubble_cluster.html#autotoc_md1033", null ],
        [ "Owner decisions (2026-11-18)", "plan_ripe_bubble_cluster.html#autotoc_md1034", null ],
        [ "Phases", "plan_ripe_bubble_cluster.html#autotoc_md1035", null ],
        [ "Tests", "plan_ripe_bubble_cluster.html#autotoc_md1036", null ],
        [ "What to watch", "plan_ripe_bubble_cluster.html#autotoc_md1037", null ]
      ] ]
    ] ],
    [ "Meadow Mushrooms", "plan_meadow_mushrooms.html", [
      [ "Meadow mushrooms: bumpers that earn a lance", "plan_meadow_mushrooms.html#autotoc_md887", [
        [ "The owner's direction (verbatim)", "plan_meadow_mushrooms.html#autotoc_md888", null ],
        [ "The rules", "plan_meadow_mushrooms.html#autotoc_md889", null ],
        [ "Decisions A to G", "plan_meadow_mushrooms.html#autotoc_md890", [
          [ "Decision H, taken for the owner: the kick looks one mushroom ahead", "plan_meadow_mushrooms.html#autotoc_md891", null ],
          [ "Decision I, chosen by the owner: walls with a kick", "plan_meadow_mushrooms.html#autotoc_md892", null ],
          [ "Decision J, chosen by the owner: the lance cuts caps", "plan_meadow_mushrooms.html#autotoc_md893", null ],
          [ "Decision K, chosen by the owner: every cap a lance cuts banks a charge", "plan_meadow_mushrooms.html#autotoc_md894", null ],
          [ "Open for the owner: what was decided for him in the bank", "plan_meadow_mushrooms.html#autotoc_md895", null ],
          [ "Open for the owner: what was decided for him in the lance's cut", "plan_meadow_mushrooms.html#autotoc_md896", null ],
          [ "Open for the owner: what was decided for him in the blasts", "plan_meadow_mushrooms.html#autotoc_md897", null ],
          [ "Open for the owner: what was chosen for him in walls with a kick", "plan_meadow_mushrooms.html#autotoc_md898", null ],
          [ "Open for the owner: the cannon's room", "plan_meadow_mushrooms.html#autotoc_md899", null ],
          [ "Open for the owner: a mushroom bounce and the cruise pierce", "plan_meadow_mushrooms.html#autotoc_md900", null ],
          [ "Open for the owner: a lance spent at a wall can be armed again", "plan_meadow_mushrooms.html#autotoc_md901", null ],
          [ "Closed by decision J: the Snipe corridor counted its chain from the host", "plan_meadow_mushrooms.html#autotoc_md902", null ],
          [ "Open for the owner: how far apart the walls stand", "plan_meadow_mushrooms.html#autotoc_md903", null ]
        ] ],
        [ "Design", "plan_meadow_mushrooms.html#autotoc_md904", [
          [ "Contact is worked out, not left to physics", "plan_meadow_mushrooms.html#autotoc_md905", null ],
          [ "Types", "plan_meadow_mushrooms.html#autotoc_md906", null ],
          [ "The forgiving kick", "plan_meadow_mushrooms.html#autotoc_md907", null ],
          [ "Placement", "plan_meadow_mushrooms.html#autotoc_md908", null ],
          [ "The mirror and the aim line", "plan_meadow_mushrooms.html#autotoc_md909", null ],
          [ "Art and the cap's reaction", "plan_meadow_mushrooms.html#autotoc_md910", null ]
        ] ],
        [ "Diagrams", "plan_meadow_mushrooms.html#autotoc_md911", null ],
        [ "Risks", "plan_meadow_mushrooms.html#autotoc_md912", null ],
        [ "Phases", "plan_meadow_mushrooms.html#autotoc_md913", [
          [ "Phase 1 as built", "plan_meadow_mushrooms.html#autotoc_md914", null ],
          [ "Notes for the later phases", "plan_meadow_mushrooms.html#autotoc_md915", null ],
          [ "Phase 2 as built", "plan_meadow_mushrooms.html#autotoc_md916", null ],
          [ "Phase 3 as built", "plan_meadow_mushrooms.html#autotoc_md917", null ],
          [ "Phase 4 as built", "plan_meadow_mushrooms.html#autotoc_md918", null ],
          [ "Phase 4, after its review", "plan_meadow_mushrooms.html#autotoc_md919", null ],
          [ "Phase 5 as built", "plan_meadow_mushrooms.html#autotoc_md920", null ],
          [ "Phase 5, after its review", "plan_meadow_mushrooms.html#autotoc_md921", null ],
          [ "Phase 6 as built", "plan_meadow_mushrooms.html#autotoc_md922", null ],
          [ "Phase 6, after its review", "plan_meadow_mushrooms.html#autotoc_md923", null ],
          [ "Phase 6, the top view", "plan_meadow_mushrooms.html#autotoc_md924", null ],
          [ "Spacing as built", "plan_meadow_mushrooms.html#autotoc_md925", null ],
          [ "Walls with a kick as built", "plan_meadow_mushrooms.html#autotoc_md926", null ],
          [ "Walls with a kick, after its review", "plan_meadow_mushrooms.html#autotoc_md927", null ],
          [ "The lance cuts caps: the rule as built", "plan_meadow_mushrooms.html#autotoc_md928", null ],
          [ "The lance cuts caps: the rule, after its review", "plan_meadow_mushrooms.html#autotoc_md929", null ],
          [ "The lance cuts caps: the view", "plan_meadow_mushrooms.html#autotoc_md930", null ],
          [ "The lance cuts caps: the stem and its roots", "plan_meadow_mushrooms.html#autotoc_md931", null ],
          [ "Blasts take caps off: the rule as built", "plan_meadow_mushrooms.html#autotoc_md932", null ],
          [ "The hit's own sound", "plan_meadow_mushrooms.html#autotoc_md933", null ],
          [ "Blasts take caps off: the view", "plan_meadow_mushrooms.html#autotoc_md934", null ],
          [ "The warts glow at night", "plan_meadow_mushrooms.html#autotoc_md935", null ],
          [ "The bank, as built", "plan_meadow_mushrooms.html#autotoc_md936", null ],
          [ "A puff of spores", "plan_meadow_mushrooms.html#autotoc_md937", null ],
          [ "Bigger spores", "plan_meadow_mushrooms.html#autotoc_md938", null ],
          [ "An idle cap", "plan_meadow_mushrooms.html#autotoc_md939", null ],
          [ "The view, after its cost and correctness reviews", "plan_meadow_mushrooms.html#autotoc_md940", null ]
        ] ],
        [ "Not in scope", "plan_meadow_mushrooms.html#autotoc_md941", null ]
      ] ]
    ] ],
    [ "Gameplay Telemetry", "plan_gameplay_telemetry.html", [
      [ "Gameplay Metrics & Telemetry", "plan_gameplay_telemetry.html#autotoc_md654", [
        [ "Status", "plan_gameplay_telemetry.html#autotoc_md656", [
          [ "Where the JSON goes", "plan_gameplay_telemetry.html#autotoc_md657", null ]
        ] ],
        [ "Goals", "plan_gameplay_telemetry.html#autotoc_md659", null ],
        [ "Requirements", "plan_gameplay_telemetry.html#autotoc_md661", [
          [ "Scopes and boundaries", "plan_gameplay_telemetry.html#autotoc_md662", null ],
          [ "Vocabulary", "plan_gameplay_telemetry.html#autotoc_md663", null ],
          [ "State machine", "plan_gameplay_telemetry.html#autotoc_md664", null ],
          [ "Fields and derivation", "plan_gameplay_telemetry.html#autotoc_md665", null ],
          [ "Read model (in-game consumption)", "plan_gameplay_telemetry.html#autotoc_md666", null ],
          [ "Lifecycle and registration", "plan_gameplay_telemetry.html#autotoc_md667", null ],
          [ "Export", "plan_gameplay_telemetry.html#autotoc_md668", null ],
          [ "Performance", "plan_gameplay_telemetry.html#autotoc_md669", null ]
        ] ],
        [ "Separability — this becomes an external library", "plan_gameplay_telemetry.html#autotoc_md672", [
          [ "What the library owns", "plan_gameplay_telemetry.html#autotoc_md673", null ],
          [ "What the game supplies", "plan_gameplay_telemetry.html#autotoc_md674", null ],
          [ "What extraction actually costs", "plan_gameplay_telemetry.html#autotoc_md675", null ],
          [ "Why the JSON stays hand-rolled", "plan_gameplay_telemetry.html#autotoc_md676", null ]
        ] ],
        [ "Risk register", "plan_gameplay_telemetry.html#autotoc_md678", null ],
        [ "Not built", "plan_gameplay_telemetry.html#autotoc_md681", [
          [ "Export decorators", "plan_gameplay_telemetry.html#autotoc_md682", [
            [ "Cadence: one queue, many triggers", "plan_gameplay_telemetry.html#autotoc_md683", null ],
            [ "Offline is a queue problem, not a timestamp problem", "plan_gameplay_telemetry.html#autotoc_md684", null ]
          ] ],
          [ "HTTP analytics sink", "plan_gameplay_telemetry.html#autotoc_md685", null ]
        ] ],
        [ "Deferred, deliberately", "plan_gameplay_telemetry.html#autotoc_md687", null ]
      ] ]
    ] ],
    [ "Performance Recovery", "plan_performance_recovery.html", [
      [ "Performance Recovery Plan — BalloonParty (Phase 2, revised 2026-07-23)", "plan_performance_recovery.html#autotoc_md954", [
        [ "Execution model & delegation matrix", "plan_performance_recovery.html#autotoc_md956", null ],
        [ "Phase 1 — Completed ✅ (spot-checked 2026-07-23: all commits exist and match)", "plan_performance_recovery.html#autotoc_md958", null ],
        [ "Step 0: Diagnose before optimizing (mandatory, do first)", "plan_performance_recovery.html#autotoc_md960", [
          [ "Preconditions — record backend and build type", "plan_performance_recovery.html#autotoc_md961", null ],
          [ "Pacing / ARR check", "plan_performance_recovery.html#autotoc_md962", null ],
          [ "CPU vs GPU classification", "plan_performance_recovery.html#autotoc_md963", null ],
          [ "Overdraw look (editor)", "plan_performance_recovery.html#autotoc_md964", null ],
          [ "AGI — Mali fragment vs bandwidth", "plan_performance_recovery.html#autotoc_md965", null ],
          [ "Thermal baseline", "plan_performance_recovery.html#autotoc_md966", null ],
          [ "Findings — first pass, 2026-07-23 (cool device, release build, live gameplay)", "plan_performance_recovery.html#autotoc_md967", null ],
          [ "Findings — second pass, 2026-07-23 evening (90s perfetto capture during live play)", "plan_performance_recovery.html#autotoc_md968", null ],
          [ "Findings — third pass, 2026-07-23 night (20-min longitudinal monitor, 15s cadence)", "plan_performance_recovery.html#autotoc_md969", null ],
          [ "Findings — fourth pass, 2026-07-23 night (simpleperf callstacks, dev build)", "plan_performance_recovery.html#autotoc_md970", null ],
          [ "Decision tree", "plan_performance_recovery.html#autotoc_md971", null ]
        ] ],
        [ "November 2026 pass (after HDR, the effects lens, formations and springs)", "plan_performance_recovery.html#autotoc_md973", [
          [ "How it is measured now", "plan_performance_recovery.html#autotoc_md974", null ],
          [ "What the profile showed (Editor, bot play, per frame)", "plan_performance_recovery.html#autotoc_md975", null ],
          [ "Done in this pass", "plan_performance_recovery.html#autotoc_md976", null ],
          [ "What each part costs on a device", "plan_performance_recovery.html#autotoc_md977", null ],
          [ "Changes after the measurements", "plan_performance_recovery.html#autotoc_md978", null ],
          [ "Candidates, by expected size", "plan_performance_recovery.html#autotoc_md979", null ],
          [ "The scene capture inside the main camera's frame (A2, tried and removed)", "plan_performance_recovery.html#autotoc_md980", null ]
        ] ],
        [ "Tier 0: Free / Near-Free Wins", "plan_performance_recovery.html#autotoc_md981", [
          [ "F2 — Remove the shrink Array.Resize in TransformRibbon · sonnet · ✅ DONE (a4581825)", "plan_performance_recovery.html#autotoc_md982", null ],
          [ "F3 — SetCharArray in RollingTextAnimator · haiku · ✅ DONE (a4581825)", "plan_performance_recovery.html#autotoc_md983", null ],
          [ "F4 — Shader variant warmup · sonnet (capture = José)", "plan_performance_recovery.html#autotoc_md984", null ],
          [ "C1 + C3 — Projectile cleanups · sonnet, one session (same file)", "plan_performance_recovery.html#autotoc_md985", null ]
        ] ],
        [ "Tier 1: UI arrival storm — RESOLVED 2026-07-23: U1 reverted, U2 kept", "plan_performance_recovery.html#autotoc_md987", [
          [ "U1 — De-Animator the progress-bar hit pulse · opus", "plan_performance_recovery.html#autotoc_md988", null ],
          [ "U2 — Eliminate ProgressNotice reparenting · sonnet (+ mandatory fable review of pool consumers)", "plan_performance_recovery.html#autotoc_md989", null ]
        ] ],
        [ "Tier 2: GPU / Shader (re-prioritized for Mali-G715)", "plan_performance_recovery.html#autotoc_md991", [
          [ "G6 — fp16 in ScreenSpaceLightSmear.shader · opus, same session as G3", "plan_performance_recovery.html#autotoc_md992", null ],
          [ "G3 — 4-tap bilinear blur (Pass 1) · with G6", "plan_performance_recovery.html#autotoc_md993", null ],
          [ "G4 — BackgroundField bake fine-octave skip · SHIPPED THEN REVERTED 2026-07-23", "plan_performance_recovery.html#autotoc_md994", null ],
          [ "G1 — Blit budget controller · opus, after Step 0 confirms spikes matter", "plan_performance_recovery.html#autotoc_md995", null ],
          [ "G5 — Gradient-skip · DEFERRED — riskier than it looks (opus if ever done)", "plan_performance_recovery.html#autotoc_md996", null ]
        ] ],
        [ "Tier 3: Architectural (gated on Step 0 evidence)", "plan_performance_recovery.html#autotoc_md998", [
          [ "A4 — Quality tiers + ADPF · opus — required for ship, promoted earlier", "plan_performance_recovery.html#autotoc_md999", null ],
          [ "A1 — Render Graph prototype · opus — go/no-go, only on Step-0 GPU evidence", "plan_performance_recovery.html#autotoc_md1000", null ],
          [ "A2 — SceneCapture → Renderer Feature · tried and removed (November pass)", "plan_performance_recovery.html#autotoc_md1001", null ]
        ] ],
        [ "Quality vetoes — 2026-07-23 device pass (José)", "plan_performance_recovery.html#autotoc_md1003", null ],
        [ "Dropped in the 2026-07-23 revision", "plan_performance_recovery.html#autotoc_md1004", null ],
        [ "Investigated and Skipped (carried over)", "plan_performance_recovery.html#autotoc_md1005", null ],
        [ "Dependency map & execution waves", "plan_performance_recovery.html#autotoc_md1007", null ],
        [ "Verification Protocol", "plan_performance_recovery.html#autotoc_md1009", null ]
      ] ]
    ] ],
    [ "Audio / SFX", "plan_audio.html", [
      [ "Audio / SFX", "plan_audio.html#autotoc_md352", [
        [ "Principles", "plan_audio.html#autotoc_md354", null ],
        [ "Architecture", "plan_audio.html#autotoc_md356", [
          [ "Folder structure", "plan_audio.html#autotoc_md357", null ],
          [ "Class diagram", "plan_audio.html#autotoc_md358", null ],
          [ "Sequence diagram — event to sound", "plan_audio.html#autotoc_md359", null ],
          [ "Dependency graph — VContainer wiring", "plan_audio.html#autotoc_md360", null ],
          [ "Voice lifecycle", "plan_audio.html#autotoc_md361", null ],
          [ "Responsibility map", "plan_audio.html#autotoc_md362", null ]
        ] ],
        [ "Channels (the pause / context answer)", "plan_audio.html#autotoc_md364", null ],
        [ "Spatialization", "plan_audio.html#autotoc_md366", null ],
        [ "SFX moment inventory", "plan_audio.html#autotoc_md368", null ],
        [ "Melodic pops (streak-driven scale)", "plan_audio.html#autotoc_md370", null ],
        [ "Phase 1 — Core loop, no message changes — SHIPPED (Steps 1-6)", "plan_audio.html#autotoc_md372", [
          [ "First-pass sounds to author", "plan_audio.html#autotoc_md373", null ],
          [ "Voice management", "plan_audio.html#autotoc_md374", null ],
          [ "Return scheduling", "plan_audio.html#autotoc_md375", null ],
          [ "Teardown", "plan_audio.html#autotoc_md376", null ],
          [ "Clip import settings (device)", "plan_audio.html#autotoc_md377", null ],
          [ "GC / hot-path", "plan_audio.html#autotoc_md378", null ]
        ] ],
        [ "Phase 2 — Fill-out + optional signals", "plan_audio.html#autotoc_md380", null ],
        [ "Phase 3 — Deferred", "plan_audio.html#autotoc_md382", null ],
        [ "Test strategy", "plan_audio.html#autotoc_md384", null ],
        [ "Open questions", "plan_audio.html#autotoc_md386", null ]
      ] ]
    ] ],
    [ "Shot Solver Accuracy", "plan_shot_solver_accuracy.html", [
      [ "Shot Solver Accuracy", "plan_shot_solver_accuracy.html#autotoc_md1038", [
        [ "Diagnostic", "plan_shot_solver_accuracy.html#autotoc_md1040", null ],
        [ "Goals & non-goals", "plan_shot_solver_accuracy.html#autotoc_md1041", null ],
        [ "Architecture decisions (settled)", "plan_shot_solver_accuracy.html#autotoc_md1042", null ],
        [ "Phases", "plan_shot_solver_accuracy.html#autotoc_md1043", [
          [ "Phase 0 — Prerequisite refactors (no behavior change; the existing 22-test suite stays green)", "plan_shot_solver_accuracy.html#autotoc_md1044", null ],
          [ "Phase A — Interactive static geometry (G1) — depends on 0b", "plan_shot_solver_accuracy.html#autotoc_md1045", null ],
          [ "Phase B — Weight-system fidelity (G2) — depends on 0b; parallel to A", "plan_shot_solver_accuracy.html#autotoc_md1046", null ],
          [ "Phase D-core — Rainbow scoring + in-sim buff state (G4-scoring, G8) — depends on 0a", "plan_shot_solver_accuracy.html#autotoc_md1047", null ],
          [ "✅ Phase C — Item carriers (G3) — depends on B + D-core", "plan_shot_solver_accuracy.html#autotoc_md1048", null ],
          [ "Phase E — Flight residuals (G5, G6, G7 + E4) — depends on 0a; E2 folds C6", "plan_shot_solver_accuracy.html#autotoc_md1049", null ],
          [ "Phase F — Nondeterminism policy + instrumentation (G9) — last", "plan_shot_solver_accuracy.html#autotoc_md1050", null ],
          [ "Phase G — Headless level diagnostics (follow-up tier; scoped 2026-07-25)", "plan_shot_solver_accuracy.html#autotoc_md1051", null ]
        ] ],
        [ "Test plan (per test-everything; full detail in the review transcript)", "plan_shot_solver_accuracy.html#autotoc_md1052", null ],
        [ "Verification workflow", "plan_shot_solver_accuracy.html#autotoc_md1053", null ],
        [ "Open decisions", "plan_shot_solver_accuracy.html#autotoc_md1054", null ],
        [ "Remaining work — detailed status (2026-07-26)", "plan_shot_solver_accuracy.html#autotoc_md1055", [
          [ "E — flight residuals (next; ONE architect memo for all four, they interact)", "plan_shot_solver_accuracy.html#autotoc_md1056", null ],
          [ "F — instrumentation + acceptance (after E)", "plan_shot_solver_accuracy.html#autotoc_md1057", null ],
          [ "Live repoint track (any time; separable commits)", "plan_shot_solver_accuracy.html#autotoc_md1058", null ],
          [ "José's gates (accumulated)", "plan_shot_solver_accuracy.html#autotoc_md1059", null ],
          [ "Deferred code follow-ups (small, none blocking)", "plan_shot_solver_accuracy.html#autotoc_md1060", null ],
          [ "G — headless level diagnostics (follow-up tier; unchanged spec in §4 Phase G)", "plan_shot_solver_accuracy.html#autotoc_md1061", null ],
          [ "Design questions parked for José", "plan_shot_solver_accuracy.html#autotoc_md1062", null ]
        ] ]
      ] ]
    ] ],
    [ "Web Demo Hosting", "plan_web_demo_hosting.html", [
      [ "Web Demo Hosting", "plan_web_demo_hosting.html#autotoc_md1119", [
        [ "Why keep it", "plan_web_demo_hosting.html#autotoc_md1121", null ],
        [ "What survived", "plan_web_demo_hosting.html#autotoc_md1122", null ],
        [ "The recipe, if resumed", "plan_web_demo_hosting.html#autotoc_md1123", null ],
        [ "The blocker", "plan_web_demo_hosting.html#autotoc_md1124", null ],
        [ "Residue from the attempt", "plan_web_demo_hosting.html#autotoc_md1125", null ],
        [ "If web stays dead", "plan_web_demo_hosting.html#autotoc_md1126", null ],
        [ "Decision log", "plan_web_demo_hosting.html#autotoc_md1127", null ]
      ] ]
    ] ],
    [ "Level-Up Timing", "plan_level_up_timing.html", [
      [ "Level-Up Timing", "plan_level_up_timing.html#autotoc_md841", [
        [ "The bug this fixes", "plan_level_up_timing.html#autotoc_md843", null ],
        [ "The model", "plan_level_up_timing.html#autotoc_md844", null ],
        [ "2.1 The signals, by name", "plan_level_up_timing.html#autotoc_md845", null ],
        [ "What this deletes", "plan_level_up_timing.html#autotoc_md846", null ],
        [ "Detect on projected progress; keep tipping identity as presentation", "plan_level_up_timing.html#autotoc_md847", null ],
        [ "The orchestrator IS the existing phase machine", "plan_level_up_timing.html#autotoc_md848", null ],
        [ "The edits", "plan_level_up_timing.html#autotoc_md849", [
          [ "6.1 TimeScaleService — exclusivity", "plan_level_up_timing.html#autotoc_md850", null ],
          [ "6.2 The two windows", "plan_level_up_timing.html#autotoc_md851", null ],
          [ "6.3 LevelController — the exact edits", "plan_level_up_timing.html#autotoc_md852", null ],
          [ "6.4 New message: LevelUpAbandonedMessage", "plan_level_up_timing.html#autotoc_md853", null ],
          [ "6.5 The holds — predicate is Phase != Playing, NEVER == Completing", "plan_level_up_timing.html#autotoc_md854", null ],
          [ "6.6 ColorProgressBar must keep drawing during Completing", "plan_level_up_timing.html#autotoc_md855", null ],
          [ "6.7 The pan-in stops pausing; the camera follows the shot", "plan_level_up_timing.html#autotoc_md856", null ]
        ] ],
        [ "Tests", "plan_level_up_timing.html#autotoc_md857", null ],
        [ "Sequencing", "plan_level_up_timing.html#autotoc_md858", null ],
        [ "Risks — playtest, not compile", "plan_level_up_timing.html#autotoc_md859", null ],
        [ "Known residual (scoped, cosmetic)", "plan_level_up_timing.html#autotoc_md860", null ],
        [ "Keep the watchdog regardless", "plan_level_up_timing.html#autotoc_md861", null ]
      ] ]
    ] ],
    [ "Item Range Preview", "plan_item_range_preview.html", [
      [ "Item Range Preview", "plan_item_range_preview.html#autotoc_md808", [
        [ "Orientation", "plan_item_range_preview.html#autotoc_md810", null ],
        [ "The seam", "plan_item_range_preview.html#autotoc_md812", null ],
        [ "Driving the pens", "plan_item_range_preview.html#autotoc_md814", null ],
        [ "Where the trigger lives", "plan_item_range_preview.html#autotoc_md816", null ],
        [ "Phases", "plan_item_range_preview.html#autotoc_md818", null ],
        [ "Open questions", "plan_item_range_preview.html#autotoc_md820", null ]
      ] ]
    ] ],
    [ "Fast-Paced Endless Mode", "plan_fast_paced.html", [
      [ "Fast-Paced Endless Mode", "plan_fast_paced.html#autotoc_md525", [
        [ "Why", "plan_fast_paced.html#autotoc_md527", null ],
        [ "The game after this plan", "plan_fast_paced.html#autotoc_md528", null ],
        [ "Phases", "plan_fast_paced.html#autotoc_md529", null ],
        [ "Phase 1: projectile identity (no behaviour change)", "plan_fast_paced.html#autotoc_md531", null ],
        [ "Phase 2: rapid fire", "plan_fast_paced.html#autotoc_md533", null ],
        [ "Phase 3: spawn clock", "plan_fast_paced.html#autotoc_md535", null ],
        [ "Phase 4: generated levels", "plan_fast_paced.html#autotoc_md537", null ],
        [ "Phase 5: checkpoint and upgrades", "plan_fast_paced.html#autotoc_md539", null ],
        [ "Risks", "plan_fast_paced.html#autotoc_md541", null ],
        [ "Open questions", "plan_fast_paced.html#autotoc_md542", null ]
      ] ]
    ] ],
    [ "Handwritten Heads-Ups", "plan_headsup.html", [
      [ "Handwritten Heads-Ups", "plan_headsup.html#autotoc_md794", [
        [ "Why", "plan_headsup.html#autotoc_md796", null ],
        [ "What the player sees", "plan_headsup.html#autotoc_md797", null ],
        [ "Architecture", "plan_headsup.html#autotoc_md798", null ],
        [ "Rendering", "plan_headsup.html#autotoc_md799", [
          [ "4.1 Write-on text", "plan_headsup.html#autotoc_md800", null ],
          [ "4.2 Pencil lines", "plan_headsup.html#autotoc_md801", null ]
        ] ],
        [ "New signals", "plan_headsup.html#autotoc_md802", null ],
        [ "What gets a heads-up", "plan_headsup.html#autotoc_md803", null ],
        [ "Phases", "plan_headsup.html#autotoc_md804", null ],
        [ "Tests", "plan_headsup.html#autotoc_md805", null ],
        [ "Risks", "plan_headsup.html#autotoc_md806", null ],
        [ "Open questions", "plan_headsup.html#autotoc_md807", null ]
      ] ]
    ] ],
    [ "Coins and the Card Shop", "plan_coins.html", [
      [ "Coins and the Card Shop", "plan_coins.html#autotoc_md428", [
        [ "Why", "plan_coins.html#autotoc_md430", null ],
        [ "The loop", "plan_coins.html#autotoc_md431", null ],
        [ "Rules", "plan_coins.html#autotoc_md432", null ],
        [ "Architecture", "plan_coins.html#autotoc_md433", null ],
        [ "Phases", "plan_coins.html#autotoc_md434", null ],
        [ "Edge cases", "plan_coins.html#autotoc_md435", null ],
        [ "Assets", "plan_coins.html#autotoc_md436", null ],
        [ "Tuning targets", "plan_coins.html#autotoc_md437", null ],
        [ "Open questions", "plan_coins.html#autotoc_md438", null ],
        [ "Luck levels (proposal, after phase 2)", "plan_coins.html#autotoc_md439", null ]
      ] ]
    ] ],
    [ "The Card Reveal", "plan_card_reveal.html", [
      [ "The Card Reveal", "plan_card_reveal.html#autotoc_md418", [
        [ "Why", "plan_card_reveal.html#autotoc_md420", null ],
        [ "What the player sees", "plan_card_reveal.html#autotoc_md421", null ],
        [ "Rules", "plan_card_reveal.html#autotoc_md422", null ],
        [ "Architecture", "plan_card_reveal.html#autotoc_md423", null ],
        [ "How the pops are made", "plan_card_reveal.html#autotoc_md424", null ],
        [ "Assets", "plan_card_reveal.html#autotoc_md425", null ],
        [ "Phases", "plan_card_reveal.html#autotoc_md426", null ],
        [ "Open questions", "plan_card_reveal.html#autotoc_md427", null ]
      ] ]
    ] ],
    [ "Reward Balloons", "plan_reward_balloons.html", [
      [ "Reward Balloons", "plan_reward_balloons.html#autotoc_md1010", [
        [ "Goals", "plan_reward_balloons.html#autotoc_md1012", null ],
        [ "How it fits", "plan_reward_balloons.html#autotoc_md1013", null ],
        [ "Tuning (IRewardBalloonSettings)", "plan_reward_balloons.html#autotoc_md1014", null ],
        [ "The looks", "plan_reward_balloons.html#autotoc_md1015", null ],
        [ "The highlight is the body's own", "plan_reward_balloons.html#autotoc_md1016", null ],
        [ "Phases", "plan_reward_balloons.html#autotoc_md1017", null ],
        [ "Measured", "plan_reward_balloons.html#autotoc_md1018", null ],
        [ "Open", "plan_reward_balloons.html#autotoc_md1019", null ]
      ] ]
    ] ],
    [ "Disco Balloon", "plan_disco_balloon.html", [
      [ "Disco Balloon", "plan_disco_balloon.html#autotoc_md488", [
        [ "Goals", "plan_disco_balloon.html#autotoc_md490", null ],
        [ "How it fits", "plan_disco_balloon.html#autotoc_md491", null ],
        [ "When it comes", "plan_disco_balloon.html#autotoc_md492", null ],
        [ "Breaking it", "plan_disco_balloon.html#autotoc_md493", null ],
        [ "The wave", "plan_disco_balloon.html#autotoc_md494", null ],
        [ "Self-feeding check (the rainbow multiplier trap)", "plan_disco_balloon.html#autotoc_md495", null ],
        [ "The look", "plan_disco_balloon.html#autotoc_md496", null ],
        [ "Open questions", "plan_disco_balloon.html#autotoc_md497", null ],
        [ "Phases", "plan_disco_balloon.html#autotoc_md498", null ],
        [ "Measured", "plan_disco_balloon.html#autotoc_md499", null ]
      ] ]
    ] ],
    [ "Nuke Balloon", "plan_nuke_balloon.html", [
      [ "Nuke Balloon", "plan_nuke_balloon.html#autotoc_md942", [
        [ "Goals", "plan_nuke_balloon.html#autotoc_md944", null ],
        [ "Decisions", "plan_nuke_balloon.html#autotoc_md945", null ],
        [ "How it fits", "plan_nuke_balloon.html#autotoc_md946", null ],
        [ "When it comes", "plan_nuke_balloon.html#autotoc_md947", null ],
        [ "Arming it", "plan_nuke_balloon.html#autotoc_md948", null ],
        [ "The fuse", "plan_nuke_balloon.html#autotoc_md949", null ],
        [ "The blast", "plan_nuke_balloon.html#autotoc_md950", null ],
        [ "The look", "plan_nuke_balloon.html#autotoc_md951", null ],
        [ "Open questions", "plan_nuke_balloon.html#autotoc_md952", null ],
        [ "Phases", "plan_nuke_balloon.html#autotoc_md953", null ]
      ] ]
    ] ],
    [ "Effects Layer Clearing", "plan_effects_layer_clearing.html", [
      [ "Effects Layer Clearing", "plan_effects_layer_clearing.html#autotoc_md500", [
        [ "Orientation", "plan_effects_layer_clearing.html#autotoc_md502", null ],
        [ "The layer split", "plan_effects_layer_clearing.html#autotoc_md504", [
          [ "HUD effects map (phase 2)", "plan_effects_layer_clearing.html#autotoc_md505", null ],
          [ "Main effects map (phase 3, in part)", "plan_effects_layer_clearing.html#autotoc_md506", null ]
        ] ],
        [ "The clearing mask", "plan_effects_layer_clearing.html#autotoc_md508", [
          [ "The glass", "plan_effects_layer_clearing.html#autotoc_md509", null ]
        ] ],
        [ "Compositing", "plan_effects_layer_clearing.html#autotoc_md511", [
          [ "Idle", "plan_effects_layer_clearing.html#autotoc_md512", null ]
        ] ],
        [ "Mobile cost", "plan_effects_layer_clearing.html#autotoc_md514", null ],
        [ "Phases", "plan_effects_layer_clearing.html#autotoc_md516", [
          [ "Phase 1: the clearing mask", "plan_effects_layer_clearing.html#autotoc_md517", null ],
          [ "Phase 2: the HUD effects map", "plan_effects_layer_clearing.html#autotoc_md518", null ],
          [ "As built (phases 1 and 2)", "plan_effects_layer_clearing.html#autotoc_md519", null ],
          [ "Phase 3: the main effects map (in part)", "plan_effects_layer_clearing.html#autotoc_md520", null ]
        ] ],
        [ "Out of scope", "plan_effects_layer_clearing.html#autotoc_md522", null ],
        [ "Open questions for the owner", "plan_effects_layer_clearing.html#autotoc_md524", null ]
      ] ]
    ] ],
    [ "Localization", "plan_localization.html", [
      [ "Localization", "plan_localization.html#autotoc_md883", [
        [ "What the game writes", "plan_localization.html#autotoc_md884", null ],
        [ "First: text organised so any language maps onto it", "plan_localization.html#autotoc_md885", null ],
        [ "Approach: a string-table service of the game's own", "plan_localization.html#autotoc_md886", null ]
      ] ]
    ] ],
    [ "Language packs", "plan_language_packs.html", [
      [ "Language packs", "plan_language_packs.html#autotoc_md821", [
        [ "Today", "plan_language_packs.html#autotoc_md822", null ],
        [ "What stays in the app, and what becomes a pack", "plan_language_packs.html#autotoc_md823", null ],
        [ "Loading", "plan_language_packs.html#autotoc_md824", null ],
        [ "The download overlay", "plan_language_packs.html#autotoc_md825", null ],
        [ "Phases", "plan_language_packs.html#autotoc_md826", null ],
        [ "Tests", "plan_language_packs.html#autotoc_md827", null ],
        [ "Needs a look in the Editor or on a device", "plan_language_packs.html#autotoc_md828", null ]
      ] ]
    ] ],
    [ "Leaderboards", "plan_leaderboards.html", [
      [ "Leaderboards", "plan_leaderboards.html#autotoc_md829", [
        [ "What is ranked", "plan_leaderboards.html#autotoc_md830", null ],
        [ "The run clock", "plan_leaderboards.html#autotoc_md831", [
          [ "Saved with the run", "plan_leaderboards.html#autotoc_md832", null ]
        ] ],
        [ "Where the scores live: Google Play Games Services", "plan_leaderboards.html#autotoc_md833", [
          [ "The seam", "plan_leaderboards.html#autotoc_md834", null ],
          [ "When a run submits", "plan_leaderboards.html#autotoc_md835", null ]
        ] ],
        [ "Signing in", "plan_leaderboards.html#autotoc_md836", null ],
        [ "The scoreboard balloon and screen", "plan_leaderboards.html#autotoc_md837", null ],
        [ "Country boards", "plan_leaderboards.html#autotoc_md838", null ],
        [ "What the owner does", "plan_leaderboards.html#autotoc_md839", null ],
        [ "Steps", "plan_leaderboards.html#autotoc_md840", null ]
      ] ]
    ] ],
    [ "Formation catalog", "plan_formation_catalog.html", [
      [ "Formation catalog", "plan_formation_catalog.html#autotoc_md543", [
        [ "Today", "plan_formation_catalog.html#autotoc_md544", null ],
        [ "The catalog", "plan_formation_catalog.html#autotoc_md545", null ],
        [ "Matching and picking", "plan_formation_catalog.html#autotoc_md546", null ],
        [ "Filling a template", "plan_formation_catalog.html#autotoc_md547", null ],
        [ "No lone unbreakables", "plan_formation_catalog.html#autotoc_md548", null ],
        [ "Difficulty", "plan_formation_catalog.html#autotoc_md549", null ],
        [ "The meadow's snakes", "plan_formation_catalog.html#autotoc_md550", null ],
        [ "A starter catalog", "plan_formation_catalog.html#autotoc_md551", null ],
        [ "Code", "plan_formation_catalog.html#autotoc_md552", null ],
        [ "Phases", "plan_formation_catalog.html#autotoc_md553", null ],
        [ "The owner's decisions", "plan_formation_catalog.html#autotoc_md554", null ],
        [ "Sliders, spinning tubes, long tunnels, propellers and boomerangs", "plan_formation_catalog.html#autotoc_md555", null ]
      ] ]
    ] ],
    [ "2D Light Package", "plan_light_package.html", [
      [ "2D Light Package", "plan_light_package.html#autotoc_md862", [
        [ "What the product is", "plan_light_package.html#autotoc_md864", null ],
        [ "What stands between the code and a package", "plan_light_package.html#autotoc_md866", [
          [ "What the game needs of it", "plan_light_package.html#autotoc_md867", null ],
          [ "Missing for other games", "plan_light_package.html#autotoc_md868", null ]
        ] ],
        [ "Phases", "plan_light_package.html#autotoc_md870", [
          [ "Phase 0: prove it works with a moving camera", "plan_light_package.html#autotoc_md871", null ],
          [ "Phase 1: cut the ties, inside the game", "plan_light_package.html#autotoc_md872", null ],
          [ "Phase 2: move it out", "plan_light_package.html#autotoc_md873", null ],
          [ "Phase 3: make it work for other games", "plan_light_package.html#autotoc_md874", null ],
          [ "Phase 4: samples, manual, numbers", "plan_light_package.html#autotoc_md875", null ],
          [ "Phase 5: the store", "plan_light_package.html#autotoc_md876", null ]
        ] ],
        [ "Later: a real sky", "plan_light_package.html#autotoc_md878", null ],
        [ "Store requirements that shape the work", "plan_light_package.html#autotoc_md880", null ],
        [ "Open decisions", "plan_light_package.html#autotoc_md882", null ]
      ] ]
    ] ]
];