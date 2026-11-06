# Remaining work — Orbiraze / RA7

**0.10.0 macOS preview (2026-11-05):** ten featured battlefields, material-aware impacts and sounds, shell fireballs and scorch marks, sand and ash ground, a unit range audit that fires every armed unit on four ground types, and complete computer matches on every featured map. What was built and measured: [local experience plan](docs/LOCAL_EXPERIENCE_PLAN.md#2026-11-05-预览版进展); package and sweep: [release gate](docs/RELEASE.md#macos-preview-0100--2026-11-05). Next is human testing with [the manual checklist](docs/PREVIEW_MANUAL_TEST.md); recorded audio, more warships, faction identity and AI personalities remain open.

**2026-11-04 Steam first-release direction:** single-player first, no online multiplayer at launch. Feel, ten curated maps (grassland, city, snow, volcanic, desert, naval and more), AI personalities and lobby handicaps, then Windows, Steamworks and a Next Fest demo. Scope, map list and phase order: [Steam roadmap](docs/STEAM_ROADMAP.md). It is a plan; the open items below remain the acceptance record. 2026-11-05: macOS first, Windows and Steam after the local experience; per-unit, weapon and scenario plan in [local experience plan](docs/LOCAL_EXPERIENCE_PLAN.md).

**0.9.0 release candidate (2026-10-01):** version, release notes, player readme, asset inventory and map previews are current; the package, its full release sweep and what remains before publishing are recorded in [the release gate](docs/RELEASE.md#release-candidate-090--2026-10-01). The open items below that need a person or another machine (INPUT-01, PERF-01 judgement, PLAY-01, MOVE-01, PRESENT-01, SESSION-01, MAC-01) and Developer ID signing/notarization are what stands between this candidate and a public release.

2026-09-25 reference-driven implementation: [battlefield quality plan](docs/BATTLEFIELD_QUALITY_PLAN.md) defines city/terrain/vehicle samples, combat feedback, audio, weather, 33-map rollout and acceptance gates. Initial trees/city atlases, textured highlands, roads, urban paving and quay presentation are connected; [implementation evidence](docs/playtests/battlefield-quality/README.md) records native coverage and remaining scope. Full-plan acceptance is still open.

2026-09-24 custom battle controller work: the 2–6 seat lobby now offers Human, Jev, Laya and three rule difficulties, with numbered clickable spawn positions. Implementation and verification scope: [custom battle controllers](docs/CUSTOM_BATTLE_CONTROLLERS.md). Live provider matches remain to be verified.

Next experience pass: [visual, gameplay and control plan](docs/ORBIRAZE_EXPERIENCE_PLAN.md). Start with real-input command/camera observations and one compact HUD sample, then two distinct planetary battlefields before full-map art rollout.

Map selection and terrain pass: [same-source scenic/tactical/elevation preview and biome plan](docs/PLANETARY_TERRAIN_AND_PREVIEW_PLAN.md). First verify Glacier Strait snow and Mesa Shelf height against the actual battlefield; then build grassland and wetland samples before changing all eleven maps.

Brand update 2026-09-23: the Orbiraze / 诸星裂境 source title, bilingual UI, icon, menu art, world brief and local export paths are in place. The previous 2026-09-13 checkpoint and exported-package claims below describe the historical Signal Front build.

- [x] Obtain the official Godot 4.7.2 .NET export template archive and export `dist/Orbiraze.app`; packaged self-test, native menu checks and independent archive verification pass.
- [x] Native-sized app icons: the exported `icon.icns` carries every size from 16 px to 1024 px of the planetary drone identity (checked in the 0.9.0 package).
- [ ] Produce title-correct Steam capsules from the new planetary visual identity (Steam work is deferred); old title-bearing drafts in `marketing/store/` are history only.
- [ ] Test the renamed normal launch's one-time, missing-only `user://` import from `RA7 · Signal Front` with an existing save, settings and replay, then a fresh install.
- [ ] Before Steam submission, complete target-market trademark review for Orbiraze / 诸星裂境 and final store-asset compliance.

Updated 2026-09-13 after the release-readiness pass on the `94993ab` working tree. Scope: local macOS first version, Godot .NET / C#, local versus AI. M1–M4 are not yet fully accepted. This current checklist replaces the historical running notes; earlier evidence remains in Git history and [the evidence index](docs/EVIDENCE_INDEX.md).

Detailed tasks, evidence and completion criteria: [docs/TODO.md](docs/TODO.md). Milestone design: [development plan](docs/DEVELOPMENT_PLAN_V1.md). Exact exported build: [candidate](docs/PLAYTEST_CANDIDATE.md).

## Current local-version work

- [ ] **INPUT-01:** Retest the camera fix on the actual desktop: edge scroll must stop on return to the interior; right/middle drag must stop on release, including over the sidebar and after window switching. User confirmed edge scrolling starts but reported unintended mouse-following. Source `a91a031` fixes missed-release drag state and passes the headless UI audit; actual repair acceptance is pending.
- [x] **BUILD-01:** The 2026-09-13 camera/tutorial/pause candidate passed the full native/determinism sweep **22/22**; see its [readiness review](docs/playtests/release-readiness-2026-09-13.md). The newer 2–6 seat package is described in the [current candidate](docs/PLAYTEST_CANDIDATE.md).
- [x] **DOC-01:** Regenerated the 194-flag developer index; required-index and documentation checks pass in this run. See [readiness review](docs/playtests/release-readiness-2026-09-13.md).
- [ ] **PERF-01:** Measure the current dense mixed sea/land/air workload at native resolution with real focus; then sustained memory/frame pacing and optional small-model concurrency. Keep large-model contention and unfocused samples distinct. 2026-10-19: the twenty-minute six-way ground run, repeated unfocused before and after the simulation hot-path work, went from P95 58.5 ms (87.9% of frames over 33.3 ms) to P95 30.5 ms (3.6%); see [the performance notes](docs/RENDER_PERFORMANCE.md#the-twenty-minute-six-way-native-run-repeated). A second ground run repeated it (P95 27.4 ms); the mixed sea/land/air fixture (map 27, 96 air / 48 sea / 240 ground) measured P95 39.4 ms with 25.2% of frames over 33.3 ms, crowding 4.85 ms and simulation 9.7 ms per step; after the shared-neighbourhood crowding pass the same run measured P95 34.5 ms with 7.9% over the line (crowding 2.84 ms, simulation 7.67 ms), still about a millisecond short of the gate. A later mixed run with primitive contact shadows kept focus for 88% of its frames: mean 25.5 ms but focused P95 36.7 ms (8.1% over 33.3 ms), so the mixed fixture fails the gate under focus. The ground fixture, 70% focused on the same build, measured mean 15.6 ms and focused P95 20.4 ms with 0.1% of frames over 33.3 ms, so the ground gate is met. After the plateau geometry cache and the indexed shipyard probe (the six synchronised computer turns no longer spike to 300 ms), the mixed fixture measured mean 21.1 ms and P95 28.4 ms with 1.2% over 33.3 ms, unfocused; a focused mixed repeat is the remaining sample before PERF-01 is called passed for both fixtures. Why the automated runs lose focus: another application on this desktop (System Events reports `ScreenAstrologer` as the frontmost process) takes focus back within a second of Godot being brought to the front, so the sample has to be taken with that application quit or the game run by hand.
- [ ] **AI-01:** Validate current hybrid late-game recovery across representative large/coastal maps, model failures and destroyed economy/service facilities. Fixed historical stalls are not new open defects; broader acceptance remains unproven.
- [ ] **PLAY-01:** This run completed 18/18 scripted focus-map/faction/difficulty matches without timeout; the fixed mixed-arms policy won 2/18, which is not human balance evidence. Complete real-input matches with both factions and the three focus maps; assess economy, expansion, difficulty, drone/air/naval counters and all four powers. Tune only from observed causes.
- [ ] **MOVE-01:** Inspect crowded routes, opposing traffic, construction clearance, production exits, miners, shoreline and transport in natural play; retain reproductions for failures.
- [ ] **PRESENT-01:** Finish battle readability and subjective art/audio acceptance: warm cover-aligned palette, unit/building consistency, selection/effects, alerts and mix; check dynamic text and keyboard/trackpad/fullscreen interactions.
- [ ] **SESSION-01:** Test the final package's tutorial → match → save → quit → reopen/load → finish → replay/rematch flow through actual user input.
- [ ] **MAC-01:** Validate on another clean macOS environment; physical Intel support remains unverified and must be tested before claiming it. Rosetta/archive tests do not substitute for real hardware.

## Deferred work — not local M1–M4 completion gates

- [ ] Condor strategic bomber/Airfield, further aircraft/weapons/maps, deeper faction differentiation and advanced formation/save-slot UX.
- [ ] Optional terrain detail additions (plateau strata/rubble and post-battle scorch/craters) after core visual acceptance; gamepad support needs a separate scope decision.
- [ ] Resume source/asset notices review when distribution work resumes; it is paused at the owner's request, not cleared.
- [ ] Developer ID signing/notarization, Steam integration/store/release work, Windows native packaging and testing.
- [x] Local 2–6 participant simulation, alliance relationships, 1v1–1v5/FFA lobby and seat assignments are implemented. See [custom battle controllers](docs/CUSTOM_BATTLE_CONTROLLERS.md). Real-human networking is a separate phase; mods remain a separate scope.
- [x] Campaign: three missions, objectives/triggers/briefings and map-editor mission export ship in 0.9.0. See [campaign and missions](docs/CAMPAIGN.md). The first in-game [map editor](docs/MAP_EDITOR.md) supports local custom-map authoring and playtests.

## Already verified — do not reopen without new evidence

- [x] Visible-threat early warning and contextual bilingual debrief advice are implemented; late-game capped-army assembly recovers instead of waiting forever. Same-policy focus matches improved from 16/18 to 18/18 completed, with Standard/Veteran results unchanged. [Optimization evidence](docs/playtests/defense-optimization-2026-09-13.md).

- [x] Strike-aircraft standing missions, bombing destination/save-load recovery and boundary-pass repair; 1310 rule checks and 18/18 focus-map/faction/difficulty scripted matches. See [current matrix](docs/playtests/m2/current-focus-matches.md).
- [x] The earlier camera/tutorial/pause archive passed independent native verification and a 22/22 sweep. The current 2–6 seat package has its own [identity and checks](docs/PLAYTEST_CANDIDATE.md). Human acceptance remains open.
- [x] Camera missed-release repair committed and pushed as `a91a031`; build and headless UI regression pass. Desktop retest stays open above.

## Known defects

- [ ] **GATE-01:** `ui layout audit` failed once inside the release sweep with `Available interceptor recruit button disabled`, and once under artificial CPU load with `Frigate recruit button failed`. Both are recruit-button assertions in `UiLayoutAudit` and `NavalControlsAudit`. Not reproducible on demand: 3/3 in isolation, 8/8 under four concurrent self-test processes, and the next full sweep passed 26/26. Checked and ruled out: `Spawn` leaves a building immediately `Ready`, credits are set above the cost in both audits, and the audit pins its own faction, so the build-catalog faction filter is not involved. The only requirement left that can refuse these enqueues is the unit cap (`ReservedMobileCount >= Simulation.UnitCap`). Both assertions now print the requirement string, queue depth, credits, producer readiness and the mobile count at the moment of failure, so the next occurrence names its own cause instead of needing this investigation repeated. A gate that fails intermittently is worse than one that fails always: it teaches people to ignore the light.
