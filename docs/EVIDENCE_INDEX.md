# Evidence and documentation index

## Source-of-truth planning documents

- `TODO.md`: current remaining work list and release-handoff status.
- `docs/RELEASE.md`: release gates, latest acceptance status, and current package identity.
- `docs/ROADMAP.md`: checkpoint context and next high-level direction.
- `README.md`: player-facing checkpoint status and quick play summary.

## Build and run references

- `docs/LOCAL_BUILD.md`: local build, run, export and verification commands.
- `run-macos.command`: local launcher flow and log path behavior.
- `docs/MACOS_PRIORITY.md`: macOS-first completion sequencing.
- `docs/WINDOWS_BUILD.md`: deferred Windows notes.

## Current diagnostics (authoritative execution notes)

- `docs/PLAYTEST.md`: current native/manual testing status and recent validation notes.
- `docs/BUILD_CHECKPOINT.json`: current package identity.
- `.build-cache/*` and `dist/*` (local only): generated evidence produced during source verification.

## Latest release-work evidence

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
