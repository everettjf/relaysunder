# Debrief and training-to-skirmish transition

September 9, 2026. Replaced the single oversized multiline outcome label with a graphite debrief panel: distinct result heading, readable reason, compact time/production/income/model-order statistics, and separate actions. A fullscreen dimming layer reduces battlefield distraction and blocks background pointer interaction. The panel stays centered and changes height for training graduation.

Successful training now offers Start skirmish, retaining Play again and Main menu. It uses the normal StartMatch path; regular matches and failed training do not show the graduation action. All six paid guided-training cases now activate the actual new button and verify fresh $1200 funds, time zero, enabled opponent, preserved map, no training modes and hidden result panel. Existing UI checks for normal defeat/victory/rematch and menu flow passed.

Native Metal render at 3840 x 2160 passed training/defeat layout bounds and action visibility checks. Both screenshots were visually inspected: debrief-training-native.png and debrief-defeat-native.png. An initial render audit exited before outcome audio settled and emitted a two-object cleanup warning; the final audit waits 0.8 seconds and exited without that warning. This is not a general proof that every shutdown path is leak-free.

Evidence: debrief-build.log (zero warnings/errors), debrief-native.log, debrief-training.log, debrief-ui.log. Render fixtures use synthetic result statistics and are not evidence of human match completion. Full release gates remain open. Final package results follow.

Mac archive built 2026-09-09T16:58:03.261138+00:00. Independent verification exited 0: 601 simulation tests, UI lifecycle checks, six complete training/graduation cases, checksum/CRC and signature passed. SHA256: 00e1f462ae7f5b56c884d776a870d1c9e4b52998f4cd59aa66d802772fad87a9. Logs: debrief-macos-archive.log and debrief-standalone-*.log. Ad-hoc development build, not a finished public release.
