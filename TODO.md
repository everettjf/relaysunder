# Remaining work — Signal Front / RA7

## Active release work

The user has resumed the full macOS release-readiness objective. All release gates below are active; optional provider support was completed separately and did not establish whole-game acceptance. macOS remains first priority; Windows is deferred. The game remains English-only, Godot .NET / C#, local versus AI.

## Accepted development checkpoint

- Version 0.1.0; current local package identity is retained in [docs/BUILD_CHECKPOINT.json](docs/BUILD_CHECKPOINT.json).
- Six selectable skirmish maps with terrain/core/ore briefing previews, including 80 × 60 and 96 × 72 theaters with 61–75-tile core separation; old compact saves remain supported (schema 3 supports expanded geometry).
- Bastion/Veil faction variants; land, naval and aerial roles, drones, conventional missiles, photon defenses and support powers.
- Paid economy, expansion, production, combat, victory/defeat, tutorials, pause, settings and safe save/load.
- Offline rules plus optional Ollama or OpenAI-compatible API decisions; configurable per-unit Basic/Tactical behavior and retreat thresholds; direct orders retain priority.
- Current extracted macOS package passed 846 rule checks, music controls/clean shutdown, UI/lifecycle, all twelve map/faction guided tutorials and naval training. Utility-vehicle native 4K audit covers both teams, eight headings and cargo states with zero renderer errors.
- Last package: `dist/Signal Front.app` and `dist/Signal Front-macOS-local.zip` (local only; ignored by Git). Package validation is evidence for this development build, not public-release certification.

## Current user direction

Increase map choice and strategic space. Add larger maps while preserving old saves, and halve the default visible tile size without shrinking the UI. Notarization execution is explicitly deferred; keep its status transparent and continue game work.

## P0 — before calling it release-ready

- [x] Repair edge-on turret/frigate geometry and complete the repaired Tempest hybrid rerun: both cached/direct all-heading native sweeps pass; packaged qwen2.5:7b match ends at 368.70 seconds with 118 applied decisions, clean rendering/shutdown and real replay. See `docs/playtests/tempest-repaired-hybrid.md`.

Current package includes emergency paid repair-rover procurement, safe post-retreat support, original menu art/music and water rendering optimization. The source native Tempest Coast rerun completed at 416.99 seconds with debrief replay; the optimized 4K repeated workload reached median/P95 16.66/16.81 ms with normal game updates and audio. See [stall/recovery evidence](docs/playtests/tempest-native-stall.md), [water performance](docs/playtests/tempest-water-performance.md) and [independent archive validation](docs/playtests/recovery-music-water-archive.log). Broader full-match, model and hardware acceptance remains open.

- [ ] Play complete matches through real user input across maps, factions and difficulty levels. One actual-input Frontier/Bastion/Standard rules-only game reached defeat at 03:43, with economy, production, capture, forward construction and actual replay; tool delays and exposed home defenses prevent a general balance conclusion. See `docs/playtests/interactive-frontier.md`. Assess opening time, expansion pressure, comeback potential, clarity and fun, including selection/readability at the latest 0.2 default zoom; automated scripts are not human balance validation.
- [ ] Resolve land-map/faction balance using observed causes. Existing Standard scripted baseline loses 6/6; a construction policy avoiding visible fire wins both coastal cases. Relaxed wins 4/6; Veteran is not uniformly faster than Standard. Do not nerf AI solely from a weak scripted player. See [pacing review](docs/playtests/post-mining-pacing.md).
- [ ] Finish a coherent art pass: reconcile detailed generated buildings with procedural vehicles, troops, ships, terrain and effects; improve destruction/animation and remaining rough silhouettes. Utility-vehicle and tank armor improvements are local art steps, not final visual acceptance; see `docs/playtests/tank-armor.md`.
- [ ] Complete audio/music and mix polish; verify readable warnings and accessible controls/volume choices in actual battles.
- [ ] **Hybrid late-game strategy acceptance.** The earlier native Tidal/Veil/Standard qwen2.5:7b case stalled at 900 seconds. Idle model-hold ownership now expires back to local rules, with saved squad recovery and player/engagement preservation tested. The post-fix native Tidal/Veil qwen2.5:7b rerun completes at 363.83 seconds with real debrief replay. Repeat across the new larger maps to measure whether other strategic causes remain; two scripted Frontier/Bastion qwen2.5:7b matches now complete without stalling at 473.21 and 431.68 seconds with real debrief replay (see `docs/playtests/model-concurrency.md`), but this bounded repair is not whole-match acceptance. One of five further Frontier/Bastion qwen2.5:7b runs reached the 900-second cap with both command cores untouched, while the identical rules-only and qwen2.5:1.5b matches finished; the scripted player's artillery stalled about nine tiles short of the enemy core, outside its own range. See `docs/playtests/model-concurrency.md`. Optional Ollama and OpenAI-compatible API configuration, pending/failure fallback and real local protocol calls are now implemented and checked; see [provider evidence](docs/playtests/model-providers.md). Experimental packed/shared-facts/support-cohort paths remain disabled until justified.
- [ ] Measure sustained native frame pacing and memory with dense mixed armies, audio and optional model inference. A five-minute native 4K offline dense fixture now completes 18,000 samples with stable segment P95 (18.82–19.06 ms) and no sampled monotonic memory growth; presentation interval/hitch accounting now covers successive post-draw callbacks and separates fixture restore/report frames from gameplay, and large-theater routing is measured by the new `--routing-benchmark`; live-model concurrency is now measured too (the simulation held real time, ratio 0.997–1.000, while a request was in flight, but the P95 frame interval was ~34.5 ms and 1,405 of 1,406 slow frames occurred while a local request was generating); a controlled three-way comparison now localises that tail to the 7B model itself, since the identical match with no model or with qwen2.5:1.5b held P95 16.99–17.04 ms with 3–6 slow frames while the game process used 0.478–0.534 cores in all three configurations. GPU/scheduler-level attribution, longer natural matches and other maps/models/hardware remain open. See `docs/playtests/dense-endurance.md`, `docs/playtests/large-map-routing.md` and `docs/playtests/model-concurrency.md`. The resumed packaged native match completed and replayed but exposed 48 rendering errors. The repair passes a native 360-heading sweep and a complete repaired-package Tidal/Veil match with zero engine errors and successful replay; broader dense-army/model-concurrency and long-session tests remain. Screenshots and headless checks do not close this gate.
- [ ] Reduce whole-army re-order and armed-target-acquisition simulation cost. Collecting building cells once per path request instead of per A* expansion cut a 48-unit long-range re-order from 23–104 ms to 8–16 ms median and removed the developed-map penalty; a whole-army order on Frontier Expanse and Tempest Coast still exceeds one 16.67 ms frame. Rewriting the per-tick target scan as one ordered pass cut the staged-assault control from 1.916 ms to 0.134 ms, so armed units now cost the same as unarmed ones, and cut the native dense `_Process` P95 from 6.70–6.80 ms to 4.74–4.85 ms in every measured run; 846 self-tests pass and twelve deterministic scripted matches are byte-identical before and after. Both fixes rest on synthetic headless controls or short native samples without a profiler, and in-match confirmation is still open. See `docs/playtests/large-map-routing.md`.
- [ ] Validate standalone launch on a clean macOS environment and actual Intel hardware. Forced x86_64 Rosetta execution now passes the complete extracted archive/native suite, with bundled runtime libraries confirmed loaded and system-only PATH. This proves the translated architecture path, not physical Intel graphics/performance or an independent OS image. See `docs/playtests/intel-runtime.md`.
- [ ] Review source asset provenance/dependency notices for intended distribution; prepare signing and Steam requirements for intended delivery; notarization execution is deferred at the user’s request. Current package is locally ad-hoc signed, not notarized. No Steam/public upload has been performed.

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

- [x] Repair music shutdown: mixer-reference drain replaces the unreliable fixed delay. Rebuilt extracted package passes functional music, three immediate quit runs and native rendering without retained audio objects. See `docs/playtests/audio-mixer-drain.md` and `docs/playtests/drain-rotation-archive.log`.
