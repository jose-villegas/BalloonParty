var plans =
[
    [ "Plans", "plans.html#autotoc_md1098", null ],
    [ "Unbreakable Formations", "plan_unbreakable_formations.html", [
      [ "Unbreakable Formations", "plan_unbreakable_formations.html#autotoc_md1050", [
        [ "Goals", "plan_unbreakable_formations.html#autotoc_md1052", null ],
        [ "How unbreakables move today", "plan_unbreakable_formations.html#autotoc_md1054", null ],
        [ "What makes an unbreakable red", "plan_unbreakable_formations.html#autotoc_md1056", null ],
        [ "The glitter effect", "plan_unbreakable_formations.html#autotoc_md1058", null ],
        [ "Design", "plan_unbreakable_formations.html#autotoc_md1060", [
          [ "Rules", "plan_unbreakable_formations.html#autotoc_md1061", null ],
          [ "Shapes on the hex grid", "plan_unbreakable_formations.html#autotoc_md1062", null ],
          [ "Architecture", "plan_unbreakable_formations.html#autotoc_md1063", null ],
          [ "Settings (IUnbreakableFormationSettings)", "plan_unbreakable_formations.html#autotoc_md1064", null ]
        ] ],
        [ "Open questions", "plan_unbreakable_formations.html#autotoc_md1066", null ],
        [ "Decisions", "plan_unbreakable_formations.html#autotoc_md1067", null ],
        [ "As built", "plan_unbreakable_formations.html#autotoc_md1069", [
          [ "Second pass: several formations and reinforcements (2026-11-13)", "plan_unbreakable_formations.html#autotoc_md1070", null ]
        ] ],
        [ "Phases", "plan_unbreakable_formations.html#autotoc_md1071", [
          [ "Phase 1: Formation logic", "plan_unbreakable_formations.html#autotoc_md1072", null ],
          [ "Phase 2: Visuals", "plan_unbreakable_formations.html#autotoc_md1073", null ],
          [ "Phase 3: Docs and playtest", "plan_unbreakable_formations.html#autotoc_md1074", null ]
        ] ],
        [ "Risks", "plan_unbreakable_formations.html#autotoc_md1076", null ]
      ] ]
    ] ],
    [ "Bubble Cluster Hit Feedback", "plan_bubble_cluster_hit_feedback.html", [
      [ "Bubble Cluster Hit Feedback", "plan_bubble_cluster_hit_feedback.html#autotoc_md379", [
        [ "Goals", "plan_bubble_cluster_hit_feedback.html#autotoc_md381", null ],
        [ "Root cause of the existing laser rotation bug", "plan_bubble_cluster_hit_feedback.html#autotoc_md383", null ],
        [ "New interface — IBalloonHitHandler", "plan_bubble_cluster_hit_feedback.html#autotoc_md385", null ],
        [ "Discovery and caching", "plan_bubble_cluster_hit_feedback.html#autotoc_md387", [
          [ "Root components — cache at Bind() time", "plan_bubble_cluster_hit_feedback.html#autotoc_md388", null ],
          [ "Item visual components — register via ItemDisplayService", "plan_bubble_cluster_hit_feedback.html#autotoc_md389", null ],
          [ "What goes away", "plan_bubble_cluster_hit_feedback.html#autotoc_md390", null ]
        ] ],
        [ "BalloonView changes", "plan_bubble_cluster_hit_feedback.html#autotoc_md392", [
          [ "New methods", "plan_bubble_cluster_hit_feedback.html#autotoc_md393", null ],
          [ "Removed", "plan_bubble_cluster_hit_feedback.html#autotoc_md394", null ],
          [ "Internal", "plan_bubble_cluster_hit_feedback.html#autotoc_md395", null ]
        ] ],
        [ "BalloonController changes", "plan_bubble_cluster_hit_feedback.html#autotoc_md397", null ],
        [ "SoapBubbleClusterVariant — implements IBalloonHitHandler", "plan_bubble_cluster_hit_feedback.html#autotoc_md399", [
          [ "C# mirror of shader bubble layouts", "plan_bubble_cluster_hit_feedback.html#autotoc_md400", null ],
          [ "GetVfxWorldPosition", "plan_bubble_cluster_hit_feedback.html#autotoc_md401", null ],
          [ "OnHit — spin impulse", "plan_bubble_cluster_hit_feedback.html#autotoc_md402", null ],
          [ "OnPrePop", "plan_bubble_cluster_hit_feedback.html#autotoc_md403", null ]
        ] ],
        [ "LaserItemRotation — migrates to IBalloonHitHandler", "plan_bubble_cluster_hit_feedback.html#autotoc_md405", null ],
        [ "File summary", "plan_bubble_cluster_hit_feedback.html#autotoc_md407", null ],
        [ "Open questions", "plan_bubble_cluster_hit_feedback.html#autotoc_md409", null ]
      ] ]
    ] ],
    [ "Grid Actor Expansion — Phase 8+", "plan_grid_actor_expansion.html", [
      [ "Grid Actor Expansion — Phase 8+", "plan_grid_actor_expansion.html#autotoc_md679", [
        [ "Orientation", "plan_grid_actor_expansion.html#autotoc_md681", null ],
        [ "Actor Vocabulary — Design Reference", "plan_grid_actor_expansion.html#autotoc_md683", [
          [ "Balloon archetypes", "plan_grid_actor_expansion.html#autotoc_md684", null ],
          [ "Grid actor archetypes", "plan_grid_actor_expansion.html#autotoc_md685", null ],
          [ "Hit controller pattern for non-balloon actors", "plan_grid_actor_expansion.html#autotoc_md686", null ]
        ] ],
        [ "Phases", "plan_grid_actor_expansion.html#autotoc_md688", [
          [ "✅ Phase 8.0 — Spawner Coordination", "plan_grid_actor_expansion.html#autotoc_md690", [
            [ "What was built", "plan_grid_actor_expansion.html#autotoc_md691", null ]
          ] ],
          [ "✅ Phase 8.1a — Absorb Routing", "plan_grid_actor_expansion.html#autotoc_md693", [
            [ "What was built", "plan_grid_actor_expansion.html#autotoc_md694", null ]
          ] ],
          [ "✅ Phase 8.1b — DamageContext API Migration", "plan_grid_actor_expansion.html#autotoc_md696", [
            [ "What was built", "plan_grid_actor_expansion.html#autotoc_md697", null ]
          ] ],
          [ "Phase 8.1c — UnbreakableBalloonModel + BalloonModelBase Cleanup", "plan_grid_actor_expansion.html#autotoc_md699", [
            [ "UnbreakableBalloonModel", "plan_grid_actor_expansion.html#autotoc_md700", null ],
            [ "ScoreValue on BalloonModelBase", "plan_grid_actor_expansion.html#autotoc_md701", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md702", null ]
          ] ],
          [ "Phase 8.2a — Structural Actors (Puff + Bush)", "plan_grid_actor_expansion.html#autotoc_md704", [
            [ "Folder structure", "plan_grid_actor_expansion.html#autotoc_md705", null ],
            [ "Files", "plan_grid_actor_expansion.html#autotoc_md706", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md707", null ]
          ] ],
          [ "Phase 8.2b — Indestructible Hitable Actors (Deflector + Absorber)", "plan_grid_actor_expansion.html#autotoc_md709", [
            [ "Files", "plan_grid_actor_expansion.html#autotoc_md710", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md711", null ]
          ] ],
          [ "Phase 8.2c — Gatekeeper + GridActorHitController", "plan_grid_actor_expansion.html#autotoc_md713", [
            [ "Files", "plan_grid_actor_expansion.html#autotoc_md714", null ],
            [ "GatekeeperActorModel", "plan_grid_actor_expansion.html#autotoc_md715", null ],
            [ "GridActorHitController", "plan_grid_actor_expansion.html#autotoc_md716", null ],
            [ "NudgeOverrides cleanup on BalloonModelBase", "plan_grid_actor_expansion.html#autotoc_md717", null ],
            [ "NudgeService decoupling (done alongside 8.2c)", "plan_grid_actor_expansion.html#autotoc_md718", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md719", null ]
          ] ],
          [ "Phase 8.3 — Procedural Placement Engine", "plan_grid_actor_expansion.html#autotoc_md721", [
            [ "Design", "plan_grid_actor_expansion.html#autotoc_md722", null ],
            [ "Migration path", "plan_grid_actor_expansion.html#autotoc_md723", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md724", null ]
          ] ],
          [ "Phase 8.4 — Difficulty + Level Coupling", "plan_grid_actor_expansion.html#autotoc_md726", [
            [ "Design", "plan_grid_actor_expansion.html#autotoc_md727", null ],
            [ "Failing tests", "plan_grid_actor_expansion.html#autotoc_md728", null ]
          ] ]
        ] ],
        [ "Open Questions", "plan_grid_actor_expansion.html#autotoc_md730", null ],
        [ "Current State", "plan_grid_actor_expansion.html#autotoc_md732", null ]
      ] ]
    ] ],
    [ "Content Production Plan — Pre-8.3 Assets", "plan_content_production.html", [
      [ "Content Production Plan — Pre-8.3 Assets", "plan_content_production.html#autotoc_md449", [
        [ "Context", "plan_content_production.html#autotoc_md451", null ],
        [ "Asset status overview", "plan_content_production.html#autotoc_md453", null ],
        [ "Shared infrastructure needed", "plan_content_production.html#autotoc_md455", [
          [ "IHasScoreColor — score attribution ✅ Complete", "plan_content_production.html#autotoc_md456", null ],
          [ "GridActorConfiguration ScriptableObject", "plan_content_production.html#autotoc_md458", null ],
          [ "GridActorView prefab root pattern", "plan_content_production.html#autotoc_md459", null ]
        ] ],
        [ "Per-actor detail", "plan_content_production.html#autotoc_md461", [
          [ "Soap Cluster ✅ Done", "plan_content_production.html#autotoc_md463", null ],
          [ "Puff ✅ Done", "plan_content_production.html#autotoc_md465", null ],
          [ "Bush ✅ Done", "plan_content_production.html#autotoc_md467", null ],
          [ "Deflector", "plan_content_production.html#autotoc_md469", null ],
          [ "Absorber", "plan_content_production.html#autotoc_md471", null ],
          [ "Gatekeeper", "plan_content_production.html#autotoc_md473", null ]
        ] ],
        [ "Suggested production order", "plan_content_production.html#autotoc_md475", null ],
        [ "Asset folder conventions", "plan_content_production.html#autotoc_md477", null ],
        [ "Open questions for art direction", "plan_content_production.html#autotoc_md479", null ]
      ] ]
    ] ],
    [ "Future Ideas & Improvements", "plan_future_ideas.html", [
      [ "Future Ideas & Improvements", "plan_future_ideas.html#autotoc_md547", [
        [ "1 — VFX Improvements", "plan_future_ideas.html#autotoc_md549", [
          [ "1.1 Unbreakable Pop VFX — Falling Debris", "plan_future_ideas.html#autotoc_md550", null ],
          [ "1.2 Soap Cluster Pop VFX", "plan_future_ideas.html#autotoc_md551", null ],
          [ "1.3 Deflector Bounce VFX", "plan_future_ideas.html#autotoc_md552", null ],
          [ "1.4 Absorber Consume VFX", "plan_future_ideas.html#autotoc_md553", null ],
          [ "1.5 Gatekeeper Hit + Break VFX", "plan_future_ideas.html#autotoc_md554", null ]
        ] ],
        [ "2 — Spawn Weights, Pity System & Streak Balancing", "plan_future_ideas.html#autotoc_md556", [
          [ "2.1 Per-Level Balloon & Item Weights", "plan_future_ideas.html#autotoc_md557", null ],
          [ "2.2 Pity System for Weight Randoms", "plan_future_ideas.html#autotoc_md558", null ],
          [ "2.3 Color Streak Balancing", "plan_future_ideas.html#autotoc_md559", null ],
          [ "2.4 Full Grid Clear-Out Calculation", "plan_future_ideas.html#autotoc_md560", null ]
        ] ],
        [ "3 — Custom Level Editor", "plan_future_ideas.html#autotoc_md562", [
          [ "3.1 Level Sequence Model", "plan_future_ideas.html#autotoc_md563", null ],
          [ "3.2 LevelDefinition ScriptableObject", "plan_future_ideas.html#autotoc_md564", null ],
          [ "3.3 Custom Level Editor Window (Unity Editor)", "plan_future_ideas.html#autotoc_md565", null ],
          [ "3.4 Level Sequence Integration", "plan_future_ideas.html#autotoc_md566", null ]
        ] ],
        [ "4 — Tutorial System & Pacing", "plan_future_ideas.html#autotoc_md568", [
          [ "4.1 Tutorial Trigger System", "plan_future_ideas.html#autotoc_md569", null ],
          [ "4.2 Tutorial Sequence Definition", "plan_future_ideas.html#autotoc_md570", null ],
          [ "4.3 Pacing — Suggested Actor Introduction Order", "plan_future_ideas.html#autotoc_md571", null ],
          [ "4.4 Tutorial UI", "plan_future_ideas.html#autotoc_md572", null ],
          [ "4.5 Persistence", "plan_future_ideas.html#autotoc_md573", null ]
        ] ],
        [ "5 — Relocated Future Ideas", "plan_future_ideas.html#autotoc_md575", [
          [ "5.1 Soap Cluster Merge (from PLAN-ContentProduction + PLAN-GridActorExpansion)", "plan_future_ideas.html#autotoc_md576", null ],
          [ "5.2 Unbreakable Roam (from PLAN-ContentProduction) — ✅ SHIPPED 2026-07-12", "plan_future_ideas.html#autotoc_md577", null ],
          [ "5.3 New Balloon Archetypes (from PLAN-GridActorExpansion)", "plan_future_ideas.html#autotoc_md578", null ],
          [ "5.4 New Grid Actor Archetypes (from PLAN-GridActorExpansion)", "plan_future_ideas.html#autotoc_md579", null ],
          [ "5.5 IPassThrough Behaviour Extensions (from PLAN-GridActorExpansion)", "plan_future_ideas.html#autotoc_md580", null ],
          [ "5.6 Spider Web Obstacle (from PLAN-SpiderWeb)", "plan_future_ideas.html#autotoc_md581", null ]
        ] ],
        [ "6 — Puff Cloud Polish & Performance", "plan_future_ideas.html#autotoc_md583", [
          [ "6.1 Visual Polish", "plan_future_ideas.html#autotoc_md584", null ],
          [ "6.2 Performance & Device Scaling", "plan_future_ideas.html#autotoc_md585", null ],
          [ "6.3 Edge Cases", "plan_future_ideas.html#autotoc_md586", null ]
        ] ],
        [ "7 — Vertical Cloud Drift", "plan_future_ideas.html#autotoc_md588", null ],
        [ "8 — Timed Release: Balloon Pass-Through Delay", "plan_future_ideas.html#autotoc_md590", [
          [ "8.1 Current Behaviour", "plan_future_ideas.html#autotoc_md591", null ],
          [ "8.2 Proposed Flow", "plan_future_ideas.html#autotoc_md592", null ],
          [ "8.3 Model Sketch", "plan_future_ideas.html#autotoc_md593", null ],
          [ "8.4 Balancer Changes", "plan_future_ideas.html#autotoc_md594", null ],
          [ "8.5 Visual Feedback", "plan_future_ideas.html#autotoc_md595", null ],
          [ "8.6 Relationship to Existing Pass-Through Ideas", "plan_future_ideas.html#autotoc_md596", null ],
          [ "8.7 Open Questions", "plan_future_ideas.html#autotoc_md597", null ]
        ] ],
        [ "Open Questions", "plan_future_ideas.html#autotoc_md599", null ],
        [ "9 — Quality Settings System", "plan_future_ideas.html#autotoc_md601", [
          [ "9.1 Architecture", "plan_future_ideas.html#autotoc_md602", null ],
          [ "9.2 Parameter Inventory", "plan_future_ideas.html#autotoc_md603", [
            [ "Shader Keywords (GPU cost)", "plan_future_ideas.html#autotoc_md604", null ],
            [ "Disturbance Field (GPU + memory)", "plan_future_ideas.html#autotoc_md605", null ],
            [ "Unbreakable Balloon GrabPass (GPU — single highest-cost operation)", "plan_future_ideas.html#autotoc_md606", null ],
            [ "Particle VFX (GPU fill rate + CPU simulation)", "plan_future_ideas.html#autotoc_md607", null ],
            [ "Projectile Trail (GPU fill rate)", "plan_future_ideas.html#autotoc_md608", null ],
            [ "Procedural Shader Octave Count", "plan_future_ideas.html#autotoc_md609", null ],
            [ "Animation Quality", "plan_future_ideas.html#autotoc_md610", null ],
            [ "Pool Sizes", "plan_future_ideas.html#autotoc_md611", null ]
          ] ],
          [ "9.3 Suggested Tier Thresholds", "plan_future_ideas.html#autotoc_md612", null ],
          [ "9.4 Implementation Priorities", "plan_future_ideas.html#autotoc_md613", null ],
          [ "9.5 Open Questions", "plan_future_ideas.html#autotoc_md614", null ]
        ] ],
        [ "10 — Baked Noise Texture for Puff Clouds", "plan_future_ideas.html#autotoc_md616", null ],
        [ "11 — Runtime Bush Baking at Preload", "plan_future_ideas.html#autotoc_md618", null ],
        [ "12 — Losing Conditions", "plan_future_ideas.html#autotoc_md620", [
          [ "12.1 Grid encroachment — the natural fit (Puzzle Bobble lineage)", "plan_future_ideas.html#autotoc_md621", null ],
          [ "12.2 Resource economy — make the existing Shield item matter", "plan_future_ideas.html#autotoc_md622", null ],
          [ "12.3 Clock / turn pressure — score-attack flavor", "plan_future_ideas.html#autotoc_md623", null ],
          [ "12.4 Lockout / soft-lock (safety net, not a headline mechanic)", "plan_future_ideas.html#autotoc_md624", null ],
          [ "12.5 How these compose", "plan_future_ideas.html#autotoc_md625", null ]
        ] ],
        [ "13 — Roguelike Run Modifiers (Unlockables)", "plan_future_ideas.html#autotoc_md627", [
          [ "13.1 Concept", "plan_future_ideas.html#autotoc_md628", null ],
          [ "13.2 When unlocks are offered", "plan_future_ideas.html#autotoc_md629", null ],
          [ "13.3 Model sketch", "plan_future_ideas.html#autotoc_md630", null ],
          [ "13.4 Passive modifier ideas", "plan_future_ideas.html#autotoc_md631", null ],
          [ "13.5 Active \"spawn now\" + grid-effect ideas", "plan_future_ideas.html#autotoc_md632", null ],
          [ "13.6 Integration points (existing systems)", "plan_future_ideas.html#autotoc_md633", null ],
          [ "13.7 Card presentation (the open visual question)", "plan_future_ideas.html#autotoc_md634", null ],
          [ "13.8 Open questions", "plan_future_ideas.html#autotoc_md635", null ]
        ] ],
        [ "14 — Level Pacing Follow-ups (post-ship)", "plan_future_ideas.html#autotoc_md637", [
          [ "14.1 Jump-to-level cheat — ✅ SHIPPED", "plan_future_ideas.html#autotoc_md638", null ],
          [ "14.2 Extract a shared LevelPacingValidator — ✅ SHIPPED", "plan_future_ideas.html#autotoc_md639", null ],
          [ "14.3 Escalate LevelDifficultyResolver.FallbackParameters to a hard failure", "plan_future_ideas.html#autotoc_md640", null ]
        ] ],
        [ "15 — Level-Up Point Carry-Over (2026-07-18)", "plan_future_ideas.html#autotoc_md641", null ],
        [ "16 — Grand Antiprism: the 100 denomination (2026-07-19)", "plan_future_ideas.html#autotoc_md642", null ],
        [ "Bush Visual Polish", "plan_future_ideas.html#autotoc_md644", null ]
      ] ]
    ] ],
    [ "HDR Rendering", "plan_hdr.html", [
      [ "HDR rendering — where the range goes, and how to switch it on", "plan_hdr.html#autotoc_md733", [
        [ "What HDR buys this game", "plan_hdr.html#autotoc_md735", null ],
        [ "The pipeline today (verified 2026-11-10)", "plan_hdr.html#autotoc_md737", [
          [ "Offscreen cameras and render targets", "plan_hdr.html#autotoc_md738", null ]
        ] ],
        [ "Where the range goes — the asset sweep", "plan_hdr.html#autotoc_md740", [
          [ "Tier 1 — large payoff, little or no new authoring", "plan_hdr.html#autotoc_md741", null ],
          [ "Tier 2 — good payoff, needs authoring or a small shader change", "plan_hdr.html#autotoc_md742", null ],
          [ "Tier 3 — leave alone, or watch for damage", "plan_hdr.html#autotoc_md743", null ]
        ] ],
        [ "Cost and trade-offs", "plan_hdr.html#autotoc_md745", [
          [ "Format", "plan_hdr.html#autotoc_md746", null ],
          [ "Fixed cost of HDR", "plan_hdr.html#autotoc_md747", null ],
          [ "Bloom", "plan_hdr.html#autotoc_md748", null ],
          [ "On-tile post-processing", "plan_hdr.html#autotoc_md749", null ],
          [ "Platforms", "plan_hdr.html#autotoc_md750", null ],
          [ "Gamma colour space", "plan_hdr.html#autotoc_md751", null ],
          [ "What happens to the scenario grade", "plan_hdr.html#autotoc_md752", null ]
        ] ],
        [ "Phases", "plan_hdr.html#autotoc_md754", [
          [ "Phase 0 — prep that changes nothing on screen", "plan_hdr.html#autotoc_md755", null ],
          [ "Phase 1 — switch the pipeline (Editor, with the user)", "plan_hdr.html#autotoc_md756", [
            [ "Findings from the Editor (2026-11-11)", "plan_hdr.html#autotoc_md757", null ]
          ] ],
          [ "Phase 2 — the effects that should glow", "plan_hdr.html#autotoc_md758", null ],
          [ "Phase 3 — bloom on device", "plan_hdr.html#autotoc_md759", null ],
          [ "Phase 4 — optional follow-ups", "plan_hdr.html#autotoc_md760", null ]
        ] ],
        [ "Decisions (2026-11-10)", "plan_hdr.html#autotoc_md762", [
          [ "What ACES meant for this plan (superseded by Neutral)", "plan_hdr.html#autotoc_md763", null ]
        ] ]
      ] ]
    ] ],
    [ "Colour Balance", "plan_color_balance.html", [
      [ "Colour balance — crisp gameplay colours over every scene", "plan_color_balance.html#autotoc_md432", [
        [ "The eight colours", "plan_color_balance.html#autotoc_md434", null ],
        [ "What the research says", "plan_color_balance.html#autotoc_md436", null ],
        [ "Targets", "plan_color_balance.html#autotoc_md438", null ],
        [ "Phases", "plan_color_balance.html#autotoc_md440", [
          [ "Phase 1 — a hue-preserving tonemapper, and no lift · done", "plan_color_balance.html#autotoc_md441", null ],
          [ "Phase 2 — night darkens the backdrop, not the balloons · balloon body done", "plan_color_balance.html#autotoc_md442", null ],
          [ "Phase 3 — palette · red done", "plan_color_balance.html#autotoc_md443", null ],
          [ "Phase 4 — glow only on emitters", "plan_color_balance.html#autotoc_md444", null ]
        ] ],
        [ "Measurements", "plan_color_balance.html#autotoc_md446", null ],
        [ "References", "plan_color_balance.html#autotoc_md448", null ]
      ] ]
    ] ],
    [ "HDR Color Pipeline", "plan_hdr_color_pipeline.html", [
      [ "HDR Color Pipeline — migration plan", "plan_hdr_color_pipeline.html#autotoc_md764", [
        [ "Decision & scope", "plan_hdr_color_pipeline.html#autotoc_md766", null ],
        [ "Verified inventory (2026-07-11)", "plan_hdr_color_pipeline.html#autotoc_md767", null ],
        [ "Task plan", "plan_hdr_color_pipeline.html#autotoc_md768", [
          [ "Dependency graph", "plan_hdr_color_pipeline.html#autotoc_md769", null ],
          [ "Wave A — Linear color space (the foundation, and the cost gate)", "plan_hdr_color_pipeline.html#autotoc_md770", [
            [ "A0 — Baseline captures · P0 · S", "plan_hdr_color_pipeline.html#autotoc_md771", null ],
            [ "A1 — Flip to Linear · P0 · S (mechanical) — do NOT merge without A2", "plan_hdr_color_pipeline.html#autotoc_md772", null ],
            [ "A2 — Look re-tune · P0 · L — art-driven, art-led", "plan_hdr_color_pipeline.html#autotoc_md773", null ],
            [ "A-gate — parity/quality sign-off + perf sanity", "plan_hdr_color_pipeline.html#autotoc_md774", null ]
          ] ],
          [ "Wave B — HDR rendering + post + bloom", "plan_hdr_color_pipeline.html#autotoc_md775", [
            [ "B1 — HDR target + post scaffold · P0 · S", "plan_hdr_color_pipeline.html#autotoc_md776", null ],
            [ "B2 — Tonemapping · P0 · S", "plan_hdr_color_pipeline.html#autotoc_md777", null ],
            [ "B3 — Emissive authoring path · P1 · M", "plan_hdr_color_pipeline.html#autotoc_md778", null ],
            [ "B4 — Bloom · P1 · S–M", "plan_hdr_color_pipeline.html#autotoc_md779", null ],
            [ "B5 — Tooling: Render Maps HDR view · P2 · S (parallel after B1)", "plan_hdr_color_pipeline.html#autotoc_md780", null ],
            [ "B6 — GI/capture chain under HDR · P1 · M", "plan_hdr_color_pipeline.html#autotoc_md781", null ],
            [ "B-gate — device sign-off", "plan_hdr_color_pipeline.html#autotoc_md782", null ]
          ] ],
          [ "Wave C — HDR display output · deferred, own trigger", "plan_hdr_color_pipeline.html#autotoc_md783", null ]
        ] ],
        [ "Open questions (answer at execution time)", "plan_hdr_color_pipeline.html#autotoc_md784", null ]
      ] ]
    ] ],
    [ "Terrain & Biomes", "plan_terrain_biomes.html", [
      [ "Terrain & Biomes: sky and ground scenarios", "plan_terrain_biomes.html#autotoc_md1033", [
        [ "Why now", "plan_terrain_biomes.html#autotoc_md1035", null ],
        [ "Verified inventory (2026-11-08)", "plan_terrain_biomes.html#autotoc_md1036", null ],
        [ "The smallest version", "plan_terrain_biomes.html#autotoc_md1037", [
          [ "Which levels are ground", "plan_terrain_biomes.html#autotoc_md1038", null ],
          [ "How it looks", "plan_terrain_biomes.html#autotoc_md1039", null ],
          [ "Performance (mobile, 120 Hz = 8.33 ms frame)", "plan_terrain_biomes.html#autotoc_md1040", null ],
          [ "What it reuses", "plan_terrain_biomes.html#autotoc_md1041", null ],
          [ "Shape (MVC)", "plan_terrain_biomes.html#autotoc_md1042", null ],
          [ "Phases", "plan_terrain_biomes.html#autotoc_md1043", null ]
        ] ],
        [ "Decisions (signed off 2026-11-08)", "plan_terrain_biomes.html#autotoc_md1044", null ],
        [ "In-editor checks for phase 1", "plan_terrain_biomes.html#autotoc_md1045", null ],
        [ "In-editor checks for phase 2", "plan_terrain_biomes.html#autotoc_md1046", null ],
        [ "Follow-ups from the phase 1 optimizer review", "plan_terrain_biomes.html#autotoc_md1047", null ],
        [ "Later: the full biome system (unscheduled)", "plan_terrain_biomes.html#autotoc_md1049", null ]
      ] ]
    ] ],
    [ "Water Scenario & Bubble Merge", "plan_water_scenario.html", [
      [ "Water scenario, rising bubbles and the bubble merge", "plan_water_scenario.html#autotoc_md1077", [
        [ "Owner direction (2026-11-10)", "plan_water_scenario.html#autotoc_md1079", null ],
        [ "What exists (verified 2026-11-10)", "plan_water_scenario.html#autotoc_md1080", null ],
        [ "Design", "plan_water_scenario.html#autotoc_md1081", [
          [ "Water in the schedule", "plan_water_scenario.html#autotoc_md1082", null ],
          [ "The water backdrop", "plan_water_scenario.html#autotoc_md1083", [
            [ "Blasts dig craters (2026-11-18)", "plan_water_scenario.html#autotoc_md1084", null ]
          ] ],
          [ "Bubbles that build up on water", "plan_water_scenario.html#autotoc_md1085", null ],
          [ "The merge", "plan_water_scenario.html#autotoc_md1086", null ]
        ] ],
        [ "Owner decisions (2026-11-10)", "plan_water_scenario.html#autotoc_md1087", null ],
        [ "Phases", "plan_water_scenario.html#autotoc_md1088", null ]
      ] ]
    ] ],
    [ "Ripe Bubble Cluster", "plan_ripe_bubble_cluster.html", [
      [ "The ripe bubble cluster: a full cluster is a bomb with a fuse", "plan_ripe_bubble_cluster.html#autotoc_md990", [
        [ "Owner direction (2026-11-18)", "plan_ripe_bubble_cluster.html#autotoc_md992", null ],
        [ "What exists (verified 2026-11-18)", "plan_ripe_bubble_cluster.html#autotoc_md993", null ],
        [ "The mechanic", "plan_ripe_bubble_cluster.html#autotoc_md994", [
          [ "Ripening and the fuse", "plan_ripe_bubble_cluster.html#autotoc_md995", null ],
          [ "Merging on the beat", "plan_ripe_bubble_cluster.html#autotoc_md996", null ],
          [ "Room for full clusters", "plan_ripe_bubble_cluster.html#autotoc_md997", null ],
          [ "Popped in time: the ripple", "plan_ripe_bubble_cluster.html#autotoc_md998", null ],
          [ "Fuse runs out: the foam", "plan_ripe_bubble_cluster.html#autotoc_md999", null ]
        ] ],
        [ "Architecture", "plan_ripe_bubble_cluster.html#autotoc_md1000", [
          [ "The coat: why it is state on the balloon", "plan_ripe_bubble_cluster.html#autotoc_md1001", null ]
        ] ],
        [ "Presentation", "plan_ripe_bubble_cluster.html#autotoc_md1002", null ],
        [ "Settings", "plan_ripe_bubble_cluster.html#autotoc_md1003", null ],
        [ "Owner decisions (2026-11-18)", "plan_ripe_bubble_cluster.html#autotoc_md1004", null ],
        [ "Phases", "plan_ripe_bubble_cluster.html#autotoc_md1005", null ],
        [ "Tests", "plan_ripe_bubble_cluster.html#autotoc_md1006", null ],
        [ "What to watch", "plan_ripe_bubble_cluster.html#autotoc_md1007", null ]
      ] ]
    ] ],
    [ "Meadow Mushrooms", "plan_meadow_mushrooms.html", [
      [ "Meadow mushrooms: bumpers that earn a lance", "plan_meadow_mushrooms.html#autotoc_md857", [
        [ "The owner's direction (verbatim)", "plan_meadow_mushrooms.html#autotoc_md858", null ],
        [ "The rules", "plan_meadow_mushrooms.html#autotoc_md859", null ],
        [ "Decisions A to G", "plan_meadow_mushrooms.html#autotoc_md860", [
          [ "Decision H, taken for the owner: the kick looks one mushroom ahead", "plan_meadow_mushrooms.html#autotoc_md861", null ],
          [ "Decision I, chosen by the owner: walls with a kick", "plan_meadow_mushrooms.html#autotoc_md862", null ],
          [ "Decision J, chosen by the owner: the lance cuts caps", "plan_meadow_mushrooms.html#autotoc_md863", null ],
          [ "Decision K, chosen by the owner: every cap a lance cuts banks a charge", "plan_meadow_mushrooms.html#autotoc_md864", null ],
          [ "Open for the owner: what was decided for him in the bank", "plan_meadow_mushrooms.html#autotoc_md865", null ],
          [ "Open for the owner: what was decided for him in the lance's cut", "plan_meadow_mushrooms.html#autotoc_md866", null ],
          [ "Open for the owner: what was decided for him in the blasts", "plan_meadow_mushrooms.html#autotoc_md867", null ],
          [ "Open for the owner: what was chosen for him in walls with a kick", "plan_meadow_mushrooms.html#autotoc_md868", null ],
          [ "Open for the owner: the cannon's room", "plan_meadow_mushrooms.html#autotoc_md869", null ],
          [ "Open for the owner: a mushroom bounce and the cruise pierce", "plan_meadow_mushrooms.html#autotoc_md870", null ],
          [ "Open for the owner: a lance spent at a wall can be armed again", "plan_meadow_mushrooms.html#autotoc_md871", null ],
          [ "Closed by decision J: the Snipe corridor counted its chain from the host", "plan_meadow_mushrooms.html#autotoc_md872", null ],
          [ "Open for the owner: how far apart the walls stand", "plan_meadow_mushrooms.html#autotoc_md873", null ]
        ] ],
        [ "Design", "plan_meadow_mushrooms.html#autotoc_md874", [
          [ "Contact is worked out, not left to physics", "plan_meadow_mushrooms.html#autotoc_md875", null ],
          [ "Types", "plan_meadow_mushrooms.html#autotoc_md876", null ],
          [ "The forgiving kick", "plan_meadow_mushrooms.html#autotoc_md877", null ],
          [ "Placement", "plan_meadow_mushrooms.html#autotoc_md878", null ],
          [ "The mirror and the aim line", "plan_meadow_mushrooms.html#autotoc_md879", null ],
          [ "Art and the cap's reaction", "plan_meadow_mushrooms.html#autotoc_md880", null ]
        ] ],
        [ "Diagrams", "plan_meadow_mushrooms.html#autotoc_md881", null ],
        [ "Risks", "plan_meadow_mushrooms.html#autotoc_md882", null ],
        [ "Phases", "plan_meadow_mushrooms.html#autotoc_md883", [
          [ "Phase 1 as built", "plan_meadow_mushrooms.html#autotoc_md884", null ],
          [ "Notes for the later phases", "plan_meadow_mushrooms.html#autotoc_md885", null ],
          [ "Phase 2 as built", "plan_meadow_mushrooms.html#autotoc_md886", null ],
          [ "Phase 3 as built", "plan_meadow_mushrooms.html#autotoc_md887", null ],
          [ "Phase 4 as built", "plan_meadow_mushrooms.html#autotoc_md888", null ],
          [ "Phase 4, after its review", "plan_meadow_mushrooms.html#autotoc_md889", null ],
          [ "Phase 5 as built", "plan_meadow_mushrooms.html#autotoc_md890", null ],
          [ "Phase 5, after its review", "plan_meadow_mushrooms.html#autotoc_md891", null ],
          [ "Phase 6 as built", "plan_meadow_mushrooms.html#autotoc_md892", null ],
          [ "Phase 6, after its review", "plan_meadow_mushrooms.html#autotoc_md893", null ],
          [ "Phase 6, the top view", "plan_meadow_mushrooms.html#autotoc_md894", null ],
          [ "Spacing as built", "plan_meadow_mushrooms.html#autotoc_md895", null ],
          [ "Walls with a kick as built", "plan_meadow_mushrooms.html#autotoc_md896", null ],
          [ "Walls with a kick, after its review", "plan_meadow_mushrooms.html#autotoc_md897", null ],
          [ "The lance cuts caps: the rule as built", "plan_meadow_mushrooms.html#autotoc_md898", null ],
          [ "The lance cuts caps: the rule, after its review", "plan_meadow_mushrooms.html#autotoc_md899", null ],
          [ "The lance cuts caps: the view", "plan_meadow_mushrooms.html#autotoc_md900", null ],
          [ "The lance cuts caps: the stem and its roots", "plan_meadow_mushrooms.html#autotoc_md901", null ],
          [ "Blasts take caps off: the rule as built", "plan_meadow_mushrooms.html#autotoc_md902", null ],
          [ "The hit's own sound", "plan_meadow_mushrooms.html#autotoc_md903", null ],
          [ "Blasts take caps off: the view", "plan_meadow_mushrooms.html#autotoc_md904", null ],
          [ "The warts glow at night", "plan_meadow_mushrooms.html#autotoc_md905", null ],
          [ "The bank, as built", "plan_meadow_mushrooms.html#autotoc_md906", null ],
          [ "A puff of spores", "plan_meadow_mushrooms.html#autotoc_md907", null ],
          [ "Bigger spores", "plan_meadow_mushrooms.html#autotoc_md908", null ],
          [ "An idle cap", "plan_meadow_mushrooms.html#autotoc_md909", null ],
          [ "The view, after its cost and correctness reviews", "plan_meadow_mushrooms.html#autotoc_md910", null ]
        ] ],
        [ "Not in scope", "plan_meadow_mushrooms.html#autotoc_md911", null ]
      ] ]
    ] ],
    [ "Gameplay Telemetry", "plan_gameplay_telemetry.html", [
      [ "Gameplay Metrics & Telemetry", "plan_gameplay_telemetry.html#autotoc_md645", [
        [ "Status", "plan_gameplay_telemetry.html#autotoc_md647", [
          [ "Where the JSON goes", "plan_gameplay_telemetry.html#autotoc_md648", null ]
        ] ],
        [ "Goals", "plan_gameplay_telemetry.html#autotoc_md650", null ],
        [ "Requirements", "plan_gameplay_telemetry.html#autotoc_md652", [
          [ "Scopes and boundaries", "plan_gameplay_telemetry.html#autotoc_md653", null ],
          [ "Vocabulary", "plan_gameplay_telemetry.html#autotoc_md654", null ],
          [ "State machine", "plan_gameplay_telemetry.html#autotoc_md655", null ],
          [ "Fields and derivation", "plan_gameplay_telemetry.html#autotoc_md656", null ],
          [ "Read model (in-game consumption)", "plan_gameplay_telemetry.html#autotoc_md657", null ],
          [ "Lifecycle and registration", "plan_gameplay_telemetry.html#autotoc_md658", null ],
          [ "Export", "plan_gameplay_telemetry.html#autotoc_md659", null ],
          [ "Performance", "plan_gameplay_telemetry.html#autotoc_md660", null ]
        ] ],
        [ "Separability — this becomes an external library", "plan_gameplay_telemetry.html#autotoc_md663", [
          [ "What the library owns", "plan_gameplay_telemetry.html#autotoc_md664", null ],
          [ "What the game supplies", "plan_gameplay_telemetry.html#autotoc_md665", null ],
          [ "What extraction actually costs", "plan_gameplay_telemetry.html#autotoc_md666", null ],
          [ "Why the JSON stays hand-rolled", "plan_gameplay_telemetry.html#autotoc_md667", null ]
        ] ],
        [ "Risk register", "plan_gameplay_telemetry.html#autotoc_md669", null ],
        [ "Not built", "plan_gameplay_telemetry.html#autotoc_md672", [
          [ "Export decorators", "plan_gameplay_telemetry.html#autotoc_md673", [
            [ "Cadence: one queue, many triggers", "plan_gameplay_telemetry.html#autotoc_md674", null ],
            [ "Offline is a queue problem, not a timestamp problem", "plan_gameplay_telemetry.html#autotoc_md675", null ]
          ] ],
          [ "HTTP analytics sink", "plan_gameplay_telemetry.html#autotoc_md676", null ]
        ] ],
        [ "Deferred, deliberately", "plan_gameplay_telemetry.html#autotoc_md678", null ]
      ] ]
    ] ],
    [ "Performance Recovery", "plan_performance_recovery.html", [
      [ "Performance Recovery Plan — BalloonParty (Phase 2, revised 2026-07-23)", "plan_performance_recovery.html#autotoc_md924", [
        [ "Execution model & delegation matrix", "plan_performance_recovery.html#autotoc_md926", null ],
        [ "Phase 1 — Completed ✅ (spot-checked 2026-07-23: all commits exist and match)", "plan_performance_recovery.html#autotoc_md928", null ],
        [ "Step 0: Diagnose before optimizing (mandatory, do first)", "plan_performance_recovery.html#autotoc_md930", [
          [ "Preconditions — record backend and build type", "plan_performance_recovery.html#autotoc_md931", null ],
          [ "Pacing / ARR check", "plan_performance_recovery.html#autotoc_md932", null ],
          [ "CPU vs GPU classification", "plan_performance_recovery.html#autotoc_md933", null ],
          [ "Overdraw look (editor)", "plan_performance_recovery.html#autotoc_md934", null ],
          [ "AGI — Mali fragment vs bandwidth", "plan_performance_recovery.html#autotoc_md935", null ],
          [ "Thermal baseline", "plan_performance_recovery.html#autotoc_md936", null ],
          [ "Findings — first pass, 2026-07-23 (cool device, release build, live gameplay)", "plan_performance_recovery.html#autotoc_md937", null ],
          [ "Findings — second pass, 2026-07-23 evening (90s perfetto capture during live play)", "plan_performance_recovery.html#autotoc_md938", null ],
          [ "Findings — third pass, 2026-07-23 night (20-min longitudinal monitor, 15s cadence)", "plan_performance_recovery.html#autotoc_md939", null ],
          [ "Findings — fourth pass, 2026-07-23 night (simpleperf callstacks, dev build)", "plan_performance_recovery.html#autotoc_md940", null ],
          [ "Decision tree", "plan_performance_recovery.html#autotoc_md941", null ]
        ] ],
        [ "November 2026 pass (after HDR, the effects lens, formations and springs)", "plan_performance_recovery.html#autotoc_md943", [
          [ "How it is measured now", "plan_performance_recovery.html#autotoc_md944", null ],
          [ "What the profile showed (Editor, bot play, per frame)", "plan_performance_recovery.html#autotoc_md945", null ],
          [ "Done in this pass", "plan_performance_recovery.html#autotoc_md946", null ],
          [ "What each part costs on a device", "plan_performance_recovery.html#autotoc_md947", null ],
          [ "Changes after the measurements", "plan_performance_recovery.html#autotoc_md948", null ],
          [ "Candidates, by expected size", "plan_performance_recovery.html#autotoc_md949", null ],
          [ "The scene capture inside the main camera's frame (A2, tried and removed)", "plan_performance_recovery.html#autotoc_md950", null ]
        ] ],
        [ "Tier 0: Free / Near-Free Wins", "plan_performance_recovery.html#autotoc_md951", [
          [ "F2 — Remove the shrink Array.Resize in TransformRibbon · sonnet · ✅ DONE (a4581825)", "plan_performance_recovery.html#autotoc_md952", null ],
          [ "F3 — SetCharArray in RollingTextAnimator · haiku · ✅ DONE (a4581825)", "plan_performance_recovery.html#autotoc_md953", null ],
          [ "F4 — Shader variant warmup · sonnet (capture = José)", "plan_performance_recovery.html#autotoc_md954", null ],
          [ "C1 + C3 — Projectile cleanups · sonnet, one session (same file)", "plan_performance_recovery.html#autotoc_md955", null ]
        ] ],
        [ "Tier 1: UI arrival storm — RESOLVED 2026-07-23: U1 reverted, U2 kept", "plan_performance_recovery.html#autotoc_md957", [
          [ "U1 — De-Animator the progress-bar hit pulse · opus", "plan_performance_recovery.html#autotoc_md958", null ],
          [ "U2 — Eliminate ProgressNotice reparenting · sonnet (+ mandatory fable review of pool consumers)", "plan_performance_recovery.html#autotoc_md959", null ]
        ] ],
        [ "Tier 2: GPU / Shader (re-prioritized for Mali-G715)", "plan_performance_recovery.html#autotoc_md961", [
          [ "G6 — fp16 in ScreenSpaceLightSmear.shader · opus, same session as G3", "plan_performance_recovery.html#autotoc_md962", null ],
          [ "G3 — 4-tap bilinear blur (Pass 1) · with G6", "plan_performance_recovery.html#autotoc_md963", null ],
          [ "G4 — BackgroundField bake fine-octave skip · SHIPPED THEN REVERTED 2026-07-23", "plan_performance_recovery.html#autotoc_md964", null ],
          [ "G1 — Blit budget controller · opus, after Step 0 confirms spikes matter", "plan_performance_recovery.html#autotoc_md965", null ],
          [ "G5 — Gradient-skip · DEFERRED — riskier than it looks (opus if ever done)", "plan_performance_recovery.html#autotoc_md966", null ]
        ] ],
        [ "Tier 3: Architectural (gated on Step 0 evidence)", "plan_performance_recovery.html#autotoc_md968", [
          [ "A4 — Quality tiers + ADPF · opus — required for ship, promoted earlier", "plan_performance_recovery.html#autotoc_md969", null ],
          [ "A1 — Render Graph prototype · opus — go/no-go, only on Step-0 GPU evidence", "plan_performance_recovery.html#autotoc_md970", null ],
          [ "A2 — SceneCapture → Renderer Feature · tried and removed (November pass)", "plan_performance_recovery.html#autotoc_md971", null ]
        ] ],
        [ "Quality vetoes — 2026-07-23 device pass (José)", "plan_performance_recovery.html#autotoc_md973", null ],
        [ "Dropped in the 2026-07-23 revision", "plan_performance_recovery.html#autotoc_md974", null ],
        [ "Investigated and Skipped (carried over)", "plan_performance_recovery.html#autotoc_md975", null ],
        [ "Dependency map & execution waves", "plan_performance_recovery.html#autotoc_md977", null ],
        [ "Verification Protocol", "plan_performance_recovery.html#autotoc_md979", null ]
      ] ]
    ] ],
    [ "Audio / SFX", "plan_audio.html", [
      [ "Audio / SFX", "plan_audio.html#autotoc_md344", [
        [ "Principles", "plan_audio.html#autotoc_md346", null ],
        [ "Architecture", "plan_audio.html#autotoc_md348", [
          [ "Folder structure", "plan_audio.html#autotoc_md349", null ],
          [ "Class diagram", "plan_audio.html#autotoc_md350", null ],
          [ "Sequence diagram — event to sound", "plan_audio.html#autotoc_md351", null ],
          [ "Dependency graph — VContainer wiring", "plan_audio.html#autotoc_md352", null ],
          [ "Voice lifecycle", "plan_audio.html#autotoc_md353", null ],
          [ "Responsibility map", "plan_audio.html#autotoc_md354", null ]
        ] ],
        [ "Channels (the pause / context answer)", "plan_audio.html#autotoc_md356", null ],
        [ "Spatialization", "plan_audio.html#autotoc_md358", null ],
        [ "SFX moment inventory", "plan_audio.html#autotoc_md360", null ],
        [ "Melodic pops (streak-driven scale)", "plan_audio.html#autotoc_md362", null ],
        [ "Phase 1 — Core loop, no message changes — SHIPPED (Steps 1-6)", "plan_audio.html#autotoc_md364", [
          [ "First-pass sounds to author", "plan_audio.html#autotoc_md365", null ],
          [ "Voice management", "plan_audio.html#autotoc_md366", null ],
          [ "Return scheduling", "plan_audio.html#autotoc_md367", null ],
          [ "Teardown", "plan_audio.html#autotoc_md368", null ],
          [ "Clip import settings (device)", "plan_audio.html#autotoc_md369", null ],
          [ "GC / hot-path", "plan_audio.html#autotoc_md370", null ]
        ] ],
        [ "Phase 2 — Fill-out + optional signals", "plan_audio.html#autotoc_md372", null ],
        [ "Phase 3 — Deferred", "plan_audio.html#autotoc_md374", null ],
        [ "Test strategy", "plan_audio.html#autotoc_md376", null ],
        [ "Open questions", "plan_audio.html#autotoc_md378", null ]
      ] ]
    ] ],
    [ "Shot Solver Accuracy", "plan_shot_solver_accuracy.html", [
      [ "Shot Solver Accuracy", "plan_shot_solver_accuracy.html#autotoc_md1008", [
        [ "Diagnostic", "plan_shot_solver_accuracy.html#autotoc_md1010", null ],
        [ "Goals & non-goals", "plan_shot_solver_accuracy.html#autotoc_md1011", null ],
        [ "Architecture decisions (settled)", "plan_shot_solver_accuracy.html#autotoc_md1012", null ],
        [ "Phases", "plan_shot_solver_accuracy.html#autotoc_md1013", [
          [ "Phase 0 — Prerequisite refactors (no behavior change; the existing 22-test suite stays green)", "plan_shot_solver_accuracy.html#autotoc_md1014", null ],
          [ "Phase A — Interactive static geometry (G1) — depends on 0b", "plan_shot_solver_accuracy.html#autotoc_md1015", null ],
          [ "Phase B — Weight-system fidelity (G2) — depends on 0b; parallel to A", "plan_shot_solver_accuracy.html#autotoc_md1016", null ],
          [ "Phase D-core — Rainbow scoring + in-sim buff state (G4-scoring, G8) — depends on 0a", "plan_shot_solver_accuracy.html#autotoc_md1017", null ],
          [ "✅ Phase C — Item carriers (G3) — depends on B + D-core", "plan_shot_solver_accuracy.html#autotoc_md1018", null ],
          [ "Phase E — Flight residuals (G5, G6, G7 + E4) — depends on 0a; E2 folds C6", "plan_shot_solver_accuracy.html#autotoc_md1019", null ],
          [ "Phase F — Nondeterminism policy + instrumentation (G9) — last", "plan_shot_solver_accuracy.html#autotoc_md1020", null ],
          [ "Phase G — Headless level diagnostics (follow-up tier; scoped 2026-07-25)", "plan_shot_solver_accuracy.html#autotoc_md1021", null ]
        ] ],
        [ "Test plan (per test-everything; full detail in the review transcript)", "plan_shot_solver_accuracy.html#autotoc_md1022", null ],
        [ "Verification workflow", "plan_shot_solver_accuracy.html#autotoc_md1023", null ],
        [ "Open decisions", "plan_shot_solver_accuracy.html#autotoc_md1024", null ],
        [ "Remaining work — detailed status (2026-07-26)", "plan_shot_solver_accuracy.html#autotoc_md1025", [
          [ "E — flight residuals (next; ONE architect memo for all four, they interact)", "plan_shot_solver_accuracy.html#autotoc_md1026", null ],
          [ "F — instrumentation + acceptance (after E)", "plan_shot_solver_accuracy.html#autotoc_md1027", null ],
          [ "Live repoint track (any time; separable commits)", "plan_shot_solver_accuracy.html#autotoc_md1028", null ],
          [ "José's gates (accumulated)", "plan_shot_solver_accuracy.html#autotoc_md1029", null ],
          [ "Deferred code follow-ups (small, none blocking)", "plan_shot_solver_accuracy.html#autotoc_md1030", null ],
          [ "G — headless level diagnostics (follow-up tier; unchanged spec in §4 Phase G)", "plan_shot_solver_accuracy.html#autotoc_md1031", null ],
          [ "Design questions parked for José", "plan_shot_solver_accuracy.html#autotoc_md1032", null ]
        ] ]
      ] ]
    ] ],
    [ "Web Demo Hosting", "plan_web_demo_hosting.html", [
      [ "Web Demo Hosting", "plan_web_demo_hosting.html#autotoc_md1089", [
        [ "Why keep it", "plan_web_demo_hosting.html#autotoc_md1091", null ],
        [ "What survived", "plan_web_demo_hosting.html#autotoc_md1092", null ],
        [ "The recipe, if resumed", "plan_web_demo_hosting.html#autotoc_md1093", null ],
        [ "The blocker", "plan_web_demo_hosting.html#autotoc_md1094", null ],
        [ "Residue from the attempt", "plan_web_demo_hosting.html#autotoc_md1095", null ],
        [ "If web stays dead", "plan_web_demo_hosting.html#autotoc_md1096", null ],
        [ "Decision log", "plan_web_demo_hosting.html#autotoc_md1097", null ]
      ] ]
    ] ],
    [ "Level-Up Timing", "plan_level_up_timing.html", [
      [ "Level-Up Timing", "plan_level_up_timing.html#autotoc_md832", [
        [ "The bug this fixes", "plan_level_up_timing.html#autotoc_md834", null ],
        [ "The model", "plan_level_up_timing.html#autotoc_md835", null ],
        [ "2.1 The signals, by name", "plan_level_up_timing.html#autotoc_md836", null ],
        [ "What this deletes", "plan_level_up_timing.html#autotoc_md837", null ],
        [ "Detect on projected progress; keep tipping identity as presentation", "plan_level_up_timing.html#autotoc_md838", null ],
        [ "The orchestrator IS the existing phase machine", "plan_level_up_timing.html#autotoc_md839", null ],
        [ "The edits", "plan_level_up_timing.html#autotoc_md840", [
          [ "6.1 TimeScaleService — exclusivity", "plan_level_up_timing.html#autotoc_md841", null ],
          [ "6.2 The two windows", "plan_level_up_timing.html#autotoc_md842", null ],
          [ "6.3 LevelController — the exact edits", "plan_level_up_timing.html#autotoc_md843", null ],
          [ "6.4 New message: LevelUpAbandonedMessage", "plan_level_up_timing.html#autotoc_md844", null ],
          [ "6.5 The holds — predicate is Phase != Playing, NEVER == Completing", "plan_level_up_timing.html#autotoc_md845", null ],
          [ "6.6 ColorProgressBar must keep drawing during Completing", "plan_level_up_timing.html#autotoc_md846", null ],
          [ "6.7 The pan-in stops pausing; the camera follows the shot", "plan_level_up_timing.html#autotoc_md847", null ]
        ] ],
        [ "Tests", "plan_level_up_timing.html#autotoc_md848", null ],
        [ "Sequencing", "plan_level_up_timing.html#autotoc_md849", null ],
        [ "Risks — playtest, not compile", "plan_level_up_timing.html#autotoc_md850", null ],
        [ "Known residual (scoped, cosmetic)", "plan_level_up_timing.html#autotoc_md851", null ],
        [ "Keep the watchdog regardless", "plan_level_up_timing.html#autotoc_md852", null ]
      ] ]
    ] ],
    [ "Item Range Preview", "plan_item_range_preview.html", [
      [ "Item Range Preview", "plan_item_range_preview.html#autotoc_md799", [
        [ "Orientation", "plan_item_range_preview.html#autotoc_md801", null ],
        [ "The seam", "plan_item_range_preview.html#autotoc_md803", null ],
        [ "Driving the pens", "plan_item_range_preview.html#autotoc_md805", null ],
        [ "Where the trigger lives", "plan_item_range_preview.html#autotoc_md807", null ],
        [ "Phases", "plan_item_range_preview.html#autotoc_md809", null ],
        [ "Open questions", "plan_item_range_preview.html#autotoc_md811", null ]
      ] ]
    ] ],
    [ "Fast-Paced Endless Mode", "plan_fast_paced.html", [
      [ "Fast-Paced Endless Mode", "plan_fast_paced.html#autotoc_md517", [
        [ "Why", "plan_fast_paced.html#autotoc_md519", null ],
        [ "The game after this plan", "plan_fast_paced.html#autotoc_md520", null ],
        [ "Phases", "plan_fast_paced.html#autotoc_md521", null ],
        [ "Phase 1: projectile identity (no behaviour change)", "plan_fast_paced.html#autotoc_md523", null ],
        [ "Phase 2: rapid fire", "plan_fast_paced.html#autotoc_md525", null ],
        [ "Phase 3: spawn clock", "plan_fast_paced.html#autotoc_md527", null ],
        [ "Phase 4: generated levels", "plan_fast_paced.html#autotoc_md529", null ],
        [ "Phase 5: checkpoint and upgrades", "plan_fast_paced.html#autotoc_md531", null ],
        [ "Risks", "plan_fast_paced.html#autotoc_md533", null ],
        [ "Open questions", "plan_fast_paced.html#autotoc_md534", null ]
      ] ]
    ] ],
    [ "Handwritten Heads-Ups", "plan_headsup.html", [
      [ "Handwritten Heads-Ups", "plan_headsup.html#autotoc_md785", [
        [ "Why", "plan_headsup.html#autotoc_md787", null ],
        [ "What the player sees", "plan_headsup.html#autotoc_md788", null ],
        [ "Architecture", "plan_headsup.html#autotoc_md789", null ],
        [ "Rendering", "plan_headsup.html#autotoc_md790", [
          [ "4.1 Write-on text", "plan_headsup.html#autotoc_md791", null ],
          [ "4.2 Pencil lines", "plan_headsup.html#autotoc_md792", null ]
        ] ],
        [ "New signals", "plan_headsup.html#autotoc_md793", null ],
        [ "What gets a heads-up", "plan_headsup.html#autotoc_md794", null ],
        [ "Phases", "plan_headsup.html#autotoc_md795", null ],
        [ "Tests", "plan_headsup.html#autotoc_md796", null ],
        [ "Risks", "plan_headsup.html#autotoc_md797", null ],
        [ "Open questions", "plan_headsup.html#autotoc_md798", null ]
      ] ]
    ] ],
    [ "Coins and the Card Shop", "plan_coins.html", [
      [ "Coins and the Card Shop", "plan_coins.html#autotoc_md420", [
        [ "Why", "plan_coins.html#autotoc_md422", null ],
        [ "The loop", "plan_coins.html#autotoc_md423", null ],
        [ "Rules", "plan_coins.html#autotoc_md424", null ],
        [ "Architecture", "plan_coins.html#autotoc_md425", null ],
        [ "Phases", "plan_coins.html#autotoc_md426", null ],
        [ "Edge cases", "plan_coins.html#autotoc_md427", null ],
        [ "Assets", "plan_coins.html#autotoc_md428", null ],
        [ "Tuning targets", "plan_coins.html#autotoc_md429", null ],
        [ "Open questions", "plan_coins.html#autotoc_md430", null ],
        [ "Luck levels (proposal, after phase 2)", "plan_coins.html#autotoc_md431", null ]
      ] ]
    ] ],
    [ "The Card Reveal", "plan_card_reveal.html", [
      [ "The Card Reveal", "plan_card_reveal.html#autotoc_md410", [
        [ "Why", "plan_card_reveal.html#autotoc_md412", null ],
        [ "What the player sees", "plan_card_reveal.html#autotoc_md413", null ],
        [ "Rules", "plan_card_reveal.html#autotoc_md414", null ],
        [ "Architecture", "plan_card_reveal.html#autotoc_md415", null ],
        [ "How the pops are made", "plan_card_reveal.html#autotoc_md416", null ],
        [ "Assets", "plan_card_reveal.html#autotoc_md417", null ],
        [ "Phases", "plan_card_reveal.html#autotoc_md418", null ],
        [ "Open questions", "plan_card_reveal.html#autotoc_md419", null ]
      ] ]
    ] ],
    [ "Reward Balloons", "plan_reward_balloons.html", [
      [ "Reward Balloons", "plan_reward_balloons.html#autotoc_md980", [
        [ "Goals", "plan_reward_balloons.html#autotoc_md982", null ],
        [ "How it fits", "plan_reward_balloons.html#autotoc_md983", null ],
        [ "Tuning (IRewardBalloonSettings)", "plan_reward_balloons.html#autotoc_md984", null ],
        [ "The looks", "plan_reward_balloons.html#autotoc_md985", null ],
        [ "The highlight is the body's own", "plan_reward_balloons.html#autotoc_md986", null ],
        [ "Phases", "plan_reward_balloons.html#autotoc_md987", null ],
        [ "Measured", "plan_reward_balloons.html#autotoc_md988", null ],
        [ "Open", "plan_reward_balloons.html#autotoc_md989", null ]
      ] ]
    ] ],
    [ "Disco Balloon", "plan_disco_balloon.html", [
      [ "Disco Balloon", "plan_disco_balloon.html#autotoc_md480", [
        [ "Goals", "plan_disco_balloon.html#autotoc_md482", null ],
        [ "How it fits", "plan_disco_balloon.html#autotoc_md483", null ],
        [ "When it comes", "plan_disco_balloon.html#autotoc_md484", null ],
        [ "Breaking it", "plan_disco_balloon.html#autotoc_md485", null ],
        [ "The wave", "plan_disco_balloon.html#autotoc_md486", null ],
        [ "Self-feeding check (the rainbow multiplier trap)", "plan_disco_balloon.html#autotoc_md487", null ],
        [ "The look", "plan_disco_balloon.html#autotoc_md488", null ],
        [ "Open questions", "plan_disco_balloon.html#autotoc_md489", null ],
        [ "Phases", "plan_disco_balloon.html#autotoc_md490", null ],
        [ "Measured", "plan_disco_balloon.html#autotoc_md491", null ]
      ] ]
    ] ],
    [ "Nuke Balloon", "plan_nuke_balloon.html", [
      [ "Nuke Balloon", "plan_nuke_balloon.html#autotoc_md912", [
        [ "Goals", "plan_nuke_balloon.html#autotoc_md914", null ],
        [ "Decisions", "plan_nuke_balloon.html#autotoc_md915", null ],
        [ "How it fits", "plan_nuke_balloon.html#autotoc_md916", null ],
        [ "When it comes", "plan_nuke_balloon.html#autotoc_md917", null ],
        [ "Arming it", "plan_nuke_balloon.html#autotoc_md918", null ],
        [ "The fuse", "plan_nuke_balloon.html#autotoc_md919", null ],
        [ "The blast", "plan_nuke_balloon.html#autotoc_md920", null ],
        [ "The look", "plan_nuke_balloon.html#autotoc_md921", null ],
        [ "Open questions", "plan_nuke_balloon.html#autotoc_md922", null ],
        [ "Phases", "plan_nuke_balloon.html#autotoc_md923", null ]
      ] ]
    ] ],
    [ "Effects Layer Clearing", "plan_effects_layer_clearing.html", [
      [ "Effects Layer Clearing", "plan_effects_layer_clearing.html#autotoc_md492", [
        [ "Orientation", "plan_effects_layer_clearing.html#autotoc_md494", null ],
        [ "The layer split", "plan_effects_layer_clearing.html#autotoc_md496", [
          [ "HUD effects map (phase 2)", "plan_effects_layer_clearing.html#autotoc_md497", null ],
          [ "Main effects map (phase 3, in part)", "plan_effects_layer_clearing.html#autotoc_md498", null ]
        ] ],
        [ "The clearing mask", "plan_effects_layer_clearing.html#autotoc_md500", [
          [ "The glass", "plan_effects_layer_clearing.html#autotoc_md501", null ]
        ] ],
        [ "Compositing", "plan_effects_layer_clearing.html#autotoc_md503", [
          [ "Idle", "plan_effects_layer_clearing.html#autotoc_md504", null ]
        ] ],
        [ "Mobile cost", "plan_effects_layer_clearing.html#autotoc_md506", null ],
        [ "Phases", "plan_effects_layer_clearing.html#autotoc_md508", [
          [ "Phase 1: the clearing mask", "plan_effects_layer_clearing.html#autotoc_md509", null ],
          [ "Phase 2: the HUD effects map", "plan_effects_layer_clearing.html#autotoc_md510", null ],
          [ "As built (phases 1 and 2)", "plan_effects_layer_clearing.html#autotoc_md511", null ],
          [ "Phase 3: the main effects map (in part)", "plan_effects_layer_clearing.html#autotoc_md512", null ]
        ] ],
        [ "Out of scope", "plan_effects_layer_clearing.html#autotoc_md514", null ],
        [ "Open questions for the owner", "plan_effects_layer_clearing.html#autotoc_md516", null ]
      ] ]
    ] ],
    [ "Localization", "plan_localization.html", [
      [ "Localization", "plan_localization.html#autotoc_md853", [
        [ "What the game writes", "plan_localization.html#autotoc_md854", null ],
        [ "First: text organised so any language maps onto it", "plan_localization.html#autotoc_md855", null ],
        [ "Approach: a string-table service of the game's own", "plan_localization.html#autotoc_md856", null ]
      ] ]
    ] ],
    [ "Language packs", "plan_language_packs.html", [
      [ "Language packs", "plan_language_packs.html#autotoc_md812", [
        [ "Today", "plan_language_packs.html#autotoc_md813", null ],
        [ "What stays in the app, and what becomes a pack", "plan_language_packs.html#autotoc_md814", null ],
        [ "Loading", "plan_language_packs.html#autotoc_md815", null ],
        [ "The download overlay", "plan_language_packs.html#autotoc_md816", null ],
        [ "Phases", "plan_language_packs.html#autotoc_md817", null ],
        [ "Tests", "plan_language_packs.html#autotoc_md818", null ],
        [ "Needs a look in the Editor or on a device", "plan_language_packs.html#autotoc_md819", null ]
      ] ]
    ] ],
    [ "Leaderboards", "plan_leaderboards.html", [
      [ "Leaderboards", "plan_leaderboards.html#autotoc_md820", [
        [ "What is ranked", "plan_leaderboards.html#autotoc_md821", null ],
        [ "The run clock", "plan_leaderboards.html#autotoc_md822", [
          [ "Saved with the run", "plan_leaderboards.html#autotoc_md823", null ]
        ] ],
        [ "Where the scores live: Google Play Games Services", "plan_leaderboards.html#autotoc_md824", [
          [ "The seam", "plan_leaderboards.html#autotoc_md825", null ],
          [ "When a run submits", "plan_leaderboards.html#autotoc_md826", null ]
        ] ],
        [ "Signing in", "plan_leaderboards.html#autotoc_md827", null ],
        [ "The scoreboard balloon and screen", "plan_leaderboards.html#autotoc_md828", null ],
        [ "Country boards", "plan_leaderboards.html#autotoc_md829", null ],
        [ "What the owner does", "plan_leaderboards.html#autotoc_md830", null ],
        [ "Steps", "plan_leaderboards.html#autotoc_md831", null ]
      ] ]
    ] ],
    [ "Formation catalog", "plan_formation_catalog.html", [
      [ "Formation catalog", "plan_formation_catalog.html#autotoc_md535", [
        [ "Today", "plan_formation_catalog.html#autotoc_md536", null ],
        [ "The catalog", "plan_formation_catalog.html#autotoc_md537", null ],
        [ "Matching and picking", "plan_formation_catalog.html#autotoc_md538", null ],
        [ "Filling a template", "plan_formation_catalog.html#autotoc_md539", null ],
        [ "No lone unbreakables", "plan_formation_catalog.html#autotoc_md540", null ],
        [ "Difficulty", "plan_formation_catalog.html#autotoc_md541", null ],
        [ "The meadow's snakes", "plan_formation_catalog.html#autotoc_md542", null ],
        [ "A starter catalog", "plan_formation_catalog.html#autotoc_md543", null ],
        [ "Code", "plan_formation_catalog.html#autotoc_md544", null ],
        [ "Phases", "plan_formation_catalog.html#autotoc_md545", null ],
        [ "The owner's decisions", "plan_formation_catalog.html#autotoc_md546", null ]
      ] ]
    ] ]
];