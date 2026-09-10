# Remaining work — Signal Front / RA7

## Paused development checkpoint

At the user's request, this session wraps up the playable macOS development version, records remaining work and commits/pushes the source. Full release acceptance is deferred, not achieved. macOS remains first priority; Windows is deferred. All in-game text stays English. Godot .NET and C# remain the chosen stack. Local versus AI remains the scope; multiplayer is not planned for this milestone.

## Accepted development checkpoint

- Version 0.1.0; current local package identity is retained in [docs/BUILD_CHECKPOINT.json](docs/BUILD_CHECKPOINT.json).
- Three expanded 48 × 36 skirmish maps with 33-tile core separation; old compact saves remain supported (schema 3 supports expanded geometry).
- Bastion/Veil faction variants; land, naval and aerial roles, drones, conventional missiles, photon defenses and support powers.
- Paid economy, expansion, production, combat, victory/defeat, tutorials, pause, settings and safe save/load.
- Offline rules plus optional local Ollama decisions; configurable per-unit Basic/Tactical behavior and retreat thresholds; direct orders retain priority.
- Current extracted macOS package passed 777 rule checks, UI/lifecycle, all six map/faction guided tutorials and naval training. Utility-vehicle native 4K audit covers both teams, eight headings and cargo states with zero renderer errors.
- Last package: `dist/Signal Front.app` and `dist/Signal Front-macOS-local.zip` (local only; ignored by Git). Package validation is evidence for this development build, not public-release certification.

## P0 — before calling it release-ready

- [ ] Play complete matches through real user input across maps, factions and difficulty levels. Assess opening time, expansion pressure, comeback potential, clarity and fun; automated scripts are not human balance validation.
- [ ] Resolve land-map/faction balance using observed causes. Existing Standard scripted baseline loses 6/6; a construction policy avoiding visible fire wins both coastal cases. Relaxed wins 4/6; Veteran is not uniformly faster than Standard. Do not nerf AI solely from a weak scripted player. See [pacing review](docs/playtests/post-mining-pacing.md).
- [ ] Finish a coherent art pass: reconcile detailed generated buildings with procedural vehicles, troops, ships, terrain and effects; improve destruction/animation and remaining rough silhouettes. Utility-vehicle improvements are a local art step, not final visual acceptance.
- [ ] Complete audio/music and mix polish; verify readable warnings and accessible controls/volume choices in actual battles.
- [ ] **Current blocker: native hybrid late-game stall.** Tidal/Veil/Standard with qwen2.5:7b reached 900 seconds with both cores intact despite 279 applied model orders. The follow-up trace shows healthy computer units retaining model `hold` orders which the ground squad planner excludes. Investigate bounded standby recovery while preserving fresh model tactics, engaged units and explicit player orders; no gameplay fix has been applied. The trace was stopped for this handoff and is not a completed-match result. See [tactical handoff](docs/playtests/hybrid-tactical-handoff.md); see [stall evidence](docs/playtests/current-hybrid-stall.md). Validate optional model AI quality and latency under complete matches. Previous qwen2.5:7b measurements had multi-second replies and stale requests. Improve scheduling/prompting with measured tactical benefit; keep local rules responsive and player ownership intact. Experimental packed/shared-facts/support-cohort paths remain disabled until justified.
- [ ] Measure sustained native frame pacing and memory with dense mixed armies, audio and optional model inference. The resumed packaged native match completed and replayed but exposed 48 rendering errors. The repair passes a native 360-heading sweep and a complete repaired-package Tidal/Veil match with zero engine errors and successful replay; broader dense-army/model-concurrency and long-session tests remain. Screenshots and headless checks do not close this gate.
- [ ] Validate standalone launch on a clean macOS environment and actual Intel hardware. Bundled arm64/x86_64 runtimes do not prove both architectures execute correctly.
- [ ] Review source asset provenance/dependency notices for intended distribution; resolve signing/notarization and Steam requirements before public delivery. Current package is locally ad-hoc signed, not notarized. No Steam/public upload has been performed.

## P1 — gameplay and maintainability

- [ ] Extend testing of arbitrary surface crowds, stationary obstructions, formations, building footprints and overlapping visuals. Opposing moving-traffic and intermediate-waypoint fixes are not a complete formation/pathfinding redesign.
- [ ] Exercise late expansion, destroyed service facilities, all-resource exhaustion and recovery in naturally occurring matches. Current mining selection/delivery/recovery fixtures verify bounded scenarios only.
- [ ] Improve distinct faction technology choices and silhouettes beyond shared-roster stat variants; tune future-war sea/land/air counterplay, mass drones and non-nuclear missile salvos.
- [ ] Review scouting, defense placement, objective pressure and economy hints under real play. The diagnostic threat-aware builder is opt-in and does not alter normal player/opponent gameplay.
- [ ] Expand save-slot UX and future schema migration only with old-save compatibility evidence; keep actual user saves/settings untouched.
- [x] Consolidate historical documentation and diagnostics. Many older reports are historical snapshots; use this TODO + the current acceptance paragraph in [RELEASE.md](docs/RELEASE.md), plus the new [evidence index](docs/EVIDENCE_INDEX.md) as the single source-of-truth entry point for docs and diagnostics.

## Later scope

- [ ] Windows build, native validation and packaging, after macOS quality work.
- [ ] Steam integration, achievements/cloud choices, store assets and release process after the local build is accepted.
- [ ] Additional maps, advanced aircraft, weapons and faction content based on measured gameplay needs.
- [ ] Multiplayer would require a separate decision and architecture plan; it is not part of current acceptance.

## Resume and evidence

Use `run-macos.command` to build/run locally; choose **Rules only (no model)** for offline play. Build with `dotnet build --nologo`, then run Godot with `--headless --path . -- --self-test`. Export with `bash export-macos.command` and independently verify with `python3 tools/verify_macos_archive.py`.

The source-controlled repository contains game assets and text/JSON test evidence. Historical diagnostic PNGs and rejected art screenshots (about 541 MB), their import files, `.build-cache`, `.godot` and `dist` remain locally available and are excluded from Git. Image links in historical playtest reports therefore refer to local evidence, not files guaranteed to exist after cloning. Engine/.NET export caches can be regenerated; see [local build instructions](docs/LOCAL_BUILD.md).
