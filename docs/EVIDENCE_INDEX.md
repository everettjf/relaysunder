# Evidence and documentation index

## Source-of-truth planning documents

- `TODO.md`: current remaining work list and release-handoff status.
- `docs/RELEASE.md`: release gates, latest acceptance status, and current package identity.
- `docs/ROADMAP.md`: checkpoint context and next high-level direction.
- `README.md`: player-facing checkpoint status and quick play summary.

## Build and run references

- `docs/LOCAL_BUILD.md`: local build, run, export and verification commands.
- `docs/LOCALIZATION.md`: the bilingual interface, the translation table, the lookup rules, the bundled font and its license, and the measured gaps.
- `docs/SIGNING.md`: Developer ID signing and notarization runbook, plus `tools/sign_and_notarize_macos.py`.
- `run-macos.command`: local launcher flow and log path behavior.
- `docs/MACOS_PRIORITY.md`: macOS-first completion sequencing.
- `docs/WINDOWS_BUILD.md`: deferred Windows notes.

## Current diagnostics (authoritative execution notes)

- [December 25 control and pacing pass](playtests/gameplay-control-pass-2026-12-25.md) records the ready-building action, pre-assault warning, limited ground probe, native captures and Cinder Boulevard script results with their limits.
- [Standard quick-match pacing](playtests/2026-12-09-player-review/pacing.md) compares the same recorded openings and active midfield play under the revised 15-minute goal.
- [December 9 skirmish retest](playtests/2026-12-09-player-review/retest.md) covers the first-build and defeat-review flows, full-recording verification, relay outcomes and the Ironjaw land/sea comparison.
- [December 9 player-experience review](playtests/2026-12-09-player-review/README.md) follows guided training into a recorded skirmish defeat and compares historical and modern match pacing on three featured maps.
- [0.18–0.20 waterfront previews](playtests/waterfront/README.md) include matching in-game views, the box-selection combat recording and replay, four native 4K timing runs and editor playtests on both bridge types.
- [0.17.0 preview and native campaign editor](RELEASE.md#macos-preview-0170--2026-12-07) records the authored escort and the archive, save/load and replay verification.
- [0.17.0 extended Apple silicon sweep](RELEASE.md#extended-apple-silicon-regression-sweep) records the 168 tutorial cases, 87 complete playtests, deterministic skirmish comparison and open audit failures.
- [0.17.0 audit fixes](RELEASE.md#0170-audit-fixes) records the bridge approaches, campaign shutdown fix and rebuilt archive verification.
- [0.16.0 preview and Balanced ground strikes](RELEASE.md#macos-preview-0160--2026-12-07) records the land and bridge regressions for all three factions.
- [0.15.0 preview and ground traffic measurements](RELEASE.md#macos-preview-0150--2026-12-07) records passage, exact arrival, path wait and step P99 on fixed offline scenarios.
- [0.14.0 preview package and RA2/YR compatibility](RELEASE.md#macos-preview-0140--2026-12-07) records the package identity, source-to-import coordinate checks and verified cross-river replay.
- [0.13.0 preview package](RELEASE.md#macos-preview-0130--2026-11-11): identity, archive check and which gates ran on which commit.
- [Experience pass](playtests/experience-pass-2026-11-11.md): rule revision 35 (crush, army limits, harvester right of way, balance era, gunboat, computer personalities, handicaps), patrol, key bindings, colour grade, campaign missions 4–6, the faction matrix before and after the harvester fix; 6680 self-tests; no human play.

- [Windows combat and audio follow-up](playtests/combat-audio-polish-windows-2026-10-29.md): full impact tails, bounded salvo brightness, distance-driven treads, area-arrival snapshots/replay, command-cost comparison and 88 synthesized sound variants; 6354 self-tests and native checks with stated limits.

- [Windows movement and combat polish](playtests/movement-combat-polish-windows-2026-10-25.md): bounded friendly yielding, arrival stability, separately saved recovery, weapon phase captures and camera/resize pixel checks.

- [Windows input feel stages 1–2](playtests/input-feel-windows-2026-10-23.md): six reproducible scenarios, native selection/command timing, partial-result feedback, gesture cancellation and remaining movement/DPI gates.

- [Focused and forced attacks](playtests/focused-orders-2026-10-17.md): revision 30 focused attack orders, Ctrl/Cmd fire on own units and the ground, placement re-planning only crossing routes, queued orders after attack-move; 6135 self-tests, replay benchmark and headless input audit.
- [Vehicle motion and structure footprints](playtests/movement-feel-2026-10-17.md): revision 31 vehicle rate of turn and throttle ramp, straightened player vehicle routes, full-speed diagonals and structures blocking their drawn footprint; self-test, replay benchmark and headless audits as recorded there.
- [RA2-style control feel](playtests/ra2-control-feel-2026-09-30.md): motion interpolation, context cursors, revision 24 movement/sidebar construction/veterancy/production hold, synthesized voices and announcer, Blender infantry animation and explosions; 6003 self-tests and native measurements.
- [Battle usability improvements](playtests/battle-usability-2026-09-28.md): six control improvements, revision 23 guard and formation rules, 5961 self-tests and bilingual native input/screenshots.

- [Local counterattack](playtests/local-counterattack-2026-09-27.md): revision 22 bounded retaliation, player priority, save/replay validation and six-map replay benchmark.

- [Tank selection and factory rally](playtests/tank-selection-rally-2026-09-27.md): 5915 self-tests, revision 21 vehicle spacing, prism rally firing and bilingual native selection checks.

- [Map editor first version](playtests/map-editor-2026-09-26.md): 5845 self-tests, custom-map save/replay isolation, native file/edit/test workflow and bilingual screenshots.

- `docs/PLAYTEST.md`: current native/manual testing status and recent validation notes.
- `docs/BUILD_CHECKPOINT.json`: current package identity.
- `.build-cache/*` and `dist/*` (local only): generated evidence produced during source verification.

## Current M1–M4 evidence

- [Current 2–6 seat macOS test package](PLAYTEST_CANDIDATE.md): ZIP SHA-256, pre-commit source snapshot, packaged 2739 self-tests and independent archive verification.
- [Custom battle controllers](CUSTOM_BATTLE_CONTROLLERS.md): per-seat Human/Jev/Laya/Rules selection, default setup, numbered spawns, key handling and verification limits.
- [Participant release checklist](PARTICIPANT_RELEASE_CHECKLIST.md): remaining real-provider, manual, performance and distribution gates.

- [Defense and counterplay optimization](playtests/defense-optimization-2026-09-13.md): early visible-threat warnings, contextual debriefs and capped-army recovery with controlled match comparisons.
- [2–6 participant implementation plan](MULTI_PARTICIPANT_PLAN.md): local 1v1–1v5, free-for-all, alliances and AI spectating; networking is a separate planned milestone.

- [2026-09-13 release readiness and playtest](playtests/release-readiness-2026-09-13.md): real-input onboarding findings, Chinese tutorial/pause fixes, 18 complete scripted focus matches and current package verification.

- [Unified scope and gates](DEVELOPMENT_PLAN_V1.md).
- [Bombing mission recovery](playtests/m1/bombing-mission-recovery.md): 1310 rules and saved in-flight mission recovery.
- [Recovered difficulty matrix](playtests/m2/focus-difficulty-recovered.md): 18/18 focus cases finish on source `0e5055b`.
- [Open native focus gate](playtests/m4/edge-focus-review.md) and [unfocused strike workload](playtests/m4/strike-workload-review.md).

The reports below are historical; their pass counts do not certify the current candidate.

## Latest release-work evidence

- `docs/playtests/handmade-maps-2026-11-11.md`: the ten hand-authored battlefields (atlas 46–55) — per-map route, ore, bridge and tech-site symmetry from `--handmade-map-audit`, one fourteen-minute computer free-for-all per map, and the checks run on the branch. Automated only; no human playtest.
- `docs/playtests/model-detail-2026-11-13.md`: procedural wear on every faction unit and building material (`tools/surface_detail.py`) and the rebuilt infantry model — what was re-rendered (75 library jobs, 9 infantry normal atlases, 38 buildings) and what was left alone (vehicle and building geometry, neutral city props). Offline render and asset checks only; no human review in a match.
- `docs/playtests/preview-maps-2026-11-05.json`: complete computer matches on the ten featured battlefields of the 0.10.0 preview (free-for-all at full seats plus 1v2, 2v2, 1v3 and 3v3), with per-seat production, losses and duration; summary table in [the local experience plan](LOCAL_EXPERIENCE_PLAN.md#2026-11-05-预览版进展).
- `docs/playtests/preview-maps-2026-11-07.json`: the same fourteen computer matches under 0.11.0's shaped footprints and lanes, rerun after the revision 33 overtime repair lock (one match, Amber Dunes, now ends in an overtime draw); summary in [the local experience plan](LOCAL_EXPERIENCE_PLAN.md#2026-11-07-0110-基地布局与画质).
- `docs/playtests/native-mixed-300-2026-11-07-standard.json` and `docs/playtests/native-mixed-300-2026-11-07-high.json`: the focused five-minute native mixed sample at Standard and High graphics quality ([render performance](RENDER_PERFORMANCE.md#shaped-footprints-and-graphics-quality-0110-preview)).
- `docs/playtests/release-sweep-0.11.0-2026-11-07.txt`: gate lines of the 0.11.0 release sweep.
- `docs/playtests/native-mixed-300-2026-11-07-0.12-standard.json`: the focused five-minute native mixed sample with 0.12.0's 384 px, 32-heading compressed unit atlases and revision 34 ([render performance](RENDER_PERFORMANCE.md#384-px-32-heading-units-and-footprint-true-structures-0120-preview)).
- `docs/playtests/vehicle-spacing-2026-11-07.md` and `docs/playtests/overlap-audit-2026-11-07.json`: four 87-match suite runs comparing vehicle spacings (1.7, 2.1 always, 1.9 always, 2.1 once stopped) and the overlap audit for the adopted revision 34; adopted run `docs/playtests/suite/20261107-221728/`.
- `docs/playtests/release-sweep-0.12.0-2026-11-07.txt`: gate lines of the 0.12.0 release sweep.
- `docs/playtests/unit-range-2026-11-05.log`: the unit range across grass, snow, desert and volcanic ground (136 cases: every armed unit fired, damaged or repaired, and classified its impact correctly); the captures themselves stay in `.build-cache/unit-range/`.
- `docs/playtests/macos-archive-verification.log`: the freshly exported package verified from inside its own archive — `TESTS_OK 1007`, UI/music/quit audits, all twenty training cases, the naval training lifecycle and `ARCHIVE_OK`, plus the four documented signing gates the preflight still reports.
- `docs/playtests/release-asset-gates.log`: sprite and asset-inventory gates after the drone bay corner alpha was cleared, with the macOS preflight output.
- `docs/playtests/native-match-rules-slow-frames.log`, `docs/playtests/native-match-hybrid-qwen25-7b.log`: 4K native full matches with per-frame attribution — the only rules-only frame over budget is the first one (41.39 ms, no collection), and the hybrid tail is explained by local inference in flight.
- `docs/playtests/routing-flat-at-cap.log`, `docs/playtests/routing-hierarchical-fixed.log`, `docs/playtests/routing-burst-smoothed-at-cap.log`, `docs/playtests/routing-repeat.log`: pathfinding at the 64-unit cap, the corrected hierarchical measurement and the burst smoothing.
- `docs/playtests/unit-index-structure-cells.log`: six-owner headless simulation cost before and after the unit id index and the per-tick structure-cell snapshot, with identical world hashes and byte-identical focus-map skirmish output.
- `docs/playtests/simulation-hot-paths.log`: per-tick allocation removal, cached sight and structure culling (hashes and captures unchanged) and the revision 32 scaled path budget's wait distribution against revision 31.
- `docs/playtests/native-long-run-2026-10-19-before.json`, `docs/playtests/native-long-run-2026-10-19-after.json`: the twenty-minute six-way native 4K stress run repeated on the build before the optimisation work and on the current one (unfocused; P95 58.5 to 30.5 ms).
- `docs/playtests/native-long-run-2026-10-19-ground-2.json`, `docs/playtests/native-long-run-2026-10-19-mixed.json`: a second ground run (P95 27.4 ms) and the first mixed sea/land/air run (P95 39.4 ms, 25% of frames over 33.3 ms), both unfocused.
- `docs/playtests/native-long-run-2026-10-19-mixed-2.json`: the mixed sea/land/air run repeated after the shared-neighbourhood crowding pass (P95 39.4 to 34.5 ms, frames over 33.3 ms 25.2% to 7.9%, unfocused).
- `docs/playtests/native-long-run-2026-10-19-mixed-3.json`: the mixed run after the director site-scan changes (P95 34.5 ms, worst frame 389 to 171 ms; draw submission now the larger share).
- `docs/playtests/native-long-run-2026-10-19-mixed-4.json`: the mixed run with primitive contact shadows and the window focused for 88% of frames (mean 25.5 ms, focused P95 36.7 ms; the gate is not met under focus).
- `docs/playtests/native-long-run-2026-10-19-ground-3.json`: the ground fixture with the window focused for 70% of frames (mean 15.6 ms, focused P95 20.4 ms, 0.1% over 33.3 ms: the ground gate is met).
- `docs/playtests/native-long-run-2026-10-19-mixed-5.json`: the mixed run after the plateau geometry cache and the indexed shipyard probe (mean 21.1 ms, P95 28.4 ms, 1.2% over 33.3 ms, unfocused): the mixed fixture meets the gate in this sample.
- `docs/playtests/native-long-run-2026-10-19-mixed-6.json`: repeat of the previous mixed run (mean 20.8 ms, P95 28.0 ms, 1.0% over 33.3 ms, unfocused).
- `docs/playtests/native-mixed-300-2026-11-03.json`: five-minute mixed native 4K run after soft body spacing, per-unit allocation removal and faster group orders, 100% focused (mean 22.0 ms, P95 29.1 ms, 0.71% over 33.3 ms); a director stagger measured in the same session was rejected for seat fairness.
- `docs/playtests/overlap-audit-2026-11-03.json`: `--overlap-audit` with soft body spacing (overlap depth by unit class in 4- and 6-player computer matches and a 288-unit brawl, harvest income per minute); the same-build legacy control is in `docs/development/MOVEMENT_AND_COMBAT_POLISH.md`.
- `docs/playtests/determinism-after-terrain-rule.log`, `docs/playtests/determinism-after-hierarchical-fixes.log`, `docs/playtests/determinism-burst-smoothed.log`, `docs/playtests/skirmish-baseline-burst-smoothed.log`: the determinism gate and the recorded scripted-match baseline.
- `docs/playtests/replay-file.log`
- `docs/playtests/windows-package-refresh.log`
- `docs/playtests/docs-consistency.log`
- `docs/playtests/docs-review.log`
- `docs/playtests/flag-index.log`
- `docs/playtests/release-sweep.log`
- `docs/playtests/eleventh-map.log` and `skirmish-baseline-eleven-maps.log`: the first authored-elevation battlefield, its checks and the measured baseline extension (22 matches, no existing result changed). and `release-sweep-caught-stale-archive.log`: the whole gate set in one sweep at this commit, and the stale-archive failure it caught first.: the developer flag index generated, kept current, and its staleness check self-tested.: reconciliation of stale current-state claims (the OpenRA reference's "we have no replay", the plan's check counts, answered open questions, annotated TODO items).: the documentation-versus-source check and its self-test. and `docs/playtests/windows-rebuild-script.log`: the Windows package re-exported from this session's source, and the documented `export-windows.command` run end to end., `docs/playtests/replay-playback-ui.log`, `docs/playtests/replay-benchmark.log`: replay file verification, the in-game record/playback/browser/autosave audit, and the benchmark recordings.
- `docs/playtests/final-sector-sweep.log`, `docs/playtests/gap-sweep.log`: terrain, camera, menu, tutorial-flow, expanded-map and routing sweeps.

- `docs/playtests/dense-endurance.md`: packaged dense-army baseline, five-minute source-native runtime/memory evidence, complete frame-interval attribution with the focused-window rerun, and the native confirmation of the three simulation fixes.

- `docs/playtests/large-map-routing.md`: large-theater pathfinding validation, cold path and sustained movement cost, whole-army re-order bursts and the armed-unit control matrix.

- `docs/playtests/model-concurrency.md`: native live-model matches on Frontier Expanse with inference-in-flight pacing, real-time concurrency ratio, reply-application cost, memory, a no-model/1.5B/7B controlled comparison with in-process CPU accounting, and a reproduced 900-second hybrid stall.

- `docs/playtests/tank-armor.md`: procedural tank armor, turret walls, close-view detail and native firing review.

- `docs/playtests/debrief-summary.md`: current post-match comparison, native layouts and final extracted-package checks.

- `docs/playtests/intel-runtime.md` and `intel-archive.log`: forced x86_64 Rosetta archive/native verification with bundled .NET and isolated runtime search environment.

- `docs/playtests/interactive-frontier.md`: actual mouse/keyboard economy, capture, expansion, defeat and replay; bounded usability evidence.
- `docs/playtests/system-quit.md`: native Cmd+Q protection, repeat/cancel state and regression evidence.

- `docs/playtests/map-briefing.md` and `map-briefing-archive.log`: current package, six-map preview and complete independent archive verification.

- `docs/playtests/tempest-repaired-hybrid.md`: complete repaired native coastal model match, replay and measured frame pacing.

- `docs/playtests/drain-rotation-archive.log`: preceding extracted package, audio immediate exit and native cached/direct all-heading geometry verification.
- `docs/playtests/audio-mixer-drain.md`: audio shutdown failure, correction and evidence.
- `docs/playtests/half-size-tiles.md`: 0.4 then 0.2 default zoom and six-map native checks; its original audio warning was subsequently repaired.
- `docs/playtests/tempest-hybrid-render-failure.md`: historical full-match error and repaired geometry; see subsequent repaired-match report.

- `docs/playtests/tempest-native-stall.md`: native rules-only stall, cause, paid repair recovery and completed rerun.
- `docs/playtests/tempest-water-performance.md`: water profiling, native visual comparison and sustained 4K runtime measurements.
- `docs/playtests/menu-release-review.md`: original menu artwork and aspect-ratio checks.
- `docs/playtests/music-review.md`: original adaptive score, controls and audio shutdown.
- `docs/playtests/recovery-music-water-archive.log`: preceding package extracted rule/music/UI/tutorial validation.

## Historical playtest logs (reference only)

- `docs/playtests/` contains historical fixture/acceptance markdown, logs, and screenshots.
- `docs/playtests/` files are preserved for traceability but are no longer the first place to determine current release readiness.
- For current gates and blockers, read `docs/RELEASE.md` and `TODO.md` first.

## AI and game-system references

- `docs/LOCALIZATION.md`
- `docs/SUPERWEAPONS.md`
- `docs/HYBRID_AI.md`
- `docs/LIVE_AI_FINDINGS.md`
- `docs/BALANCE_REFERENCES.md`
- `docs/GAME_DESIGN.md`
- `docs/LOCAL_BUILD.md`

## Gameplay feature references

- `docs/FUTURE_WARFARE.md`
- `docs/MODERN_WARFARE.md`
- `docs/PACKED_AIR_EXPERIMENT.md`

If a file in `docs/playtests/` seems contradictory, treat it as historical context and follow the source-of-truth items above.
