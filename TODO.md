# Remaining work — Signal Front / RA7

Updated 2026-09-13 after the release-readiness pass on the `94993ab` working tree. Scope: local macOS first version, Godot .NET / C#, local versus AI. M1–M4 are not yet fully accepted. This current checklist replaces the historical running notes; earlier evidence remains in Git history and [the evidence index](docs/EVIDENCE_INDEX.md).

Detailed tasks, evidence and completion criteria: [docs/TODO.md](docs/TODO.md). Milestone design: [development plan](docs/DEVELOPMENT_PLAN_V1.md). Exact exported build: [candidate](docs/PLAYTEST_CANDIDATE.md).

## Current local-version work

- [ ] **INPUT-01:** Retest the camera fix on the actual desktop: edge scroll must stop on return to the interior; right/middle drag must stop on release, including over the sidebar and after window switching. User confirmed edge scrolling starts but reported unintended mouse-following. Source `a91a031` fixes missed-release drag state and passes the headless UI audit; actual repair acceptance is pending.
- [x] **BUILD-01:** Exported the camera/tutorial/pause fixes, independently verified the app/ZIP, and passed the full native/determinism sweep **22/22**. Exact identity and remaining real-input/hardware gates are in [candidate](docs/PLAYTEST_CANDIDATE.md) and [readiness review](docs/playtests/release-readiness-2026-09-13.md).
- [x] **DOC-01:** Regenerated the 194-flag developer index; required-index and documentation checks pass in this run. See [readiness review](docs/playtests/release-readiness-2026-09-13.md).
- [ ] **PERF-01:** Measure the current dense mixed sea/land/air workload at native resolution with real focus; then sustained memory/frame pacing and optional small-model concurrency. Keep large-model contention and unfocused samples distinct.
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
- [ ] Multi-participant implementation is planned in [2–6 participant plan](docs/MULTI_PARTICIPANT_PLAN.md): first relationships and three-AI simulation, then 1v1–1v5/FFA lobby and maps. This is not implemented; real-human networking is a separate phase. Campaign, map editor and mods remain separate scopes.

## Already verified — do not reopen without new evidence

- [x] Visible-threat early warning and contextual bilingual debrief advice are implemented; late-game capped-army assembly recovers instead of waiting forever. Same-policy focus matches improved from 16/18 to 18/18 completed, with Standard/Veteran results unchanged. [Optimization evidence](docs/playtests/defense-optimization-2026-09-13.md).

- [x] Strike-aircraft standing missions, bombing destination/save-load recovery and boundary-pass repair; 1310 rule checks and 18/18 focus-map/faction/difficulty scripted matches. See [current matrix](docs/playtests/m2/current-focus-matches.md).
- [x] Current readiness archive includes the camera, tutorial and pause fixes and passes independent native verification; the complete sweep passes 22/22. See the exact working-tree identity in `docs/PLAYTEST_CANDIDATE.md`. Human acceptance remains open.
- [x] Camera missed-release repair committed and pushed as `a91a031`; build and headless UI regression pass. Desktop retest stays open above.

## Known defects

- [ ] **GATE-01:** `ui layout audit` failed once inside the release sweep with `Available interceptor recruit button disabled`, and once under artificial CPU load with `Frigate recruit button failed`. Both are recruit-button assertions in `UiLayoutAudit` and `NavalControlsAudit`. Not reproducible on demand: 3/3 in isolation, 8/8 under four concurrent self-test processes, and the next full sweep passed 26/26. Checked and ruled out: `Spawn` leaves a building immediately `Ready`, credits are set above the cost in both audits, and the audit pins its own faction, so the build-catalog faction filter is not involved. The only requirement left that can refuse these enqueues is the unit cap (`ReservedMobileCount >= Simulation.UnitCap`). Both assertions now print the requirement string, queue depth, credits, producer readiness and the mobile count at the moment of failure, so the next occurrence names its own cause instead of needing this investigation repeated. A gate that fails intermittently is worse than one that fails always: it teaches people to ignore the light.
