# Uninterrupted native match and replay

Package: 2026-09-09T20:19:02.389329+00:00, Godot 4.7.2 .NET, current development Mac (Apple M3 Pro), Metal, 3840 × 2160.

The exported application ran Ashen Crossing / Bastion / Standard with the deterministic baseline player command policy. It used the ordinary Main._Process accumulator and 30 Hz simulation, full HUD and renderer, quiet live audio, and no model inference, speed multiplier or periodic world resets. Saving/loading was disabled by the audit flag. The successful run bootstrapped windowed, then the audit entered fullscreen before starting the match.

The player's core was destroyed after 365.80 game seconds / 366.06 wall seconds. The actual debrief appeared, inference lifecycle settled, and emitting the real Play again button signal created a fresh running world. The captured debrief was visually inspected.

| Observation | Value |
|---|---:|
| Rendered frame intervals | 21,944 |
| Median / P95 / maximum interval | 16.67 / 17.31 / 45.88 ms |
| Peak simultaneous mobile units | 52 |
| Frames with active audio voices | 6,413 |
| Highest managed-memory sample (30-second cadence) | 10.7 MiB |

The run completed with exit 0 and no negative-credit/population invariant failure. Another pre-existing game instance remained running; these frame measurements are not an isolated performance benchmark. Managed-memory samples are not process footprint or a memory-leak proof. One deterministic rules-only match does not establish human usability, model concurrency, every map/faction, high-density sustained performance or clean-machine acceptance. Existing independent archive checks passed 619 self-tests, UI, tutorials, naval training and integrity/signature checks.

## Interrupted first attempt and observation correction

The first attempt's redirected stdout appeared inactive. A native sample showed Metal nextDrawable waits, initially misinterpreted as a launch stall. Terminating that audit process flushed logs proving it had actually advanced normally to 150 seconds. Its termination is not a successful full-match test or evidence of a spontaneous game crash. No unrelated old game/editor process was closed. The second process was allowed to exit naturally and is the successful record above.

## Reproduce with live logging

From the repository, run `tools/run_macos_audit.command`. The wrapper starts the exported app's native match audit, records its output and debrief image under a timestamped .build-cache directory, allocates a PTY and uses macOS script -F to flush the transcript. Child exit status is propagated. Optional arguments select another audit, for example `tools/run_macos_audit.command --ui-layout-audit --settle-audio`; that native UI run passed and its transcript is retained in native-audit-transcript-ui.log. The wrapper does not change gameplay or write into the app bundle.

Evidence: native-match-complete.log, native-match-debrief.png, native-match-archive.log. The incomplete first attempt is retained separately as native-match-interrupted.log.
