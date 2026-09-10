# Tidal Reach / Veil native hybrid match — September 9, 2026

The source-native application completed a normal real-time 4K match on Tidal Reach with Veil, Standard difficulty and qwen2.5:7b. The scripted baseline issued player economy and attack-move commands through the existing benchmark policy; normal rendering, quiet live audio, local rules and model scheduling ran through _Process. No world resets or simulation speedup occurred. Support-cohort/prompt experiments were not enabled.

Result: computer victory by core destruction at 466.97 game seconds / 467.33 wall seconds. The actual debrief replay button created a fresh live world, and the process exited zero. The debrief capture was visually inspected. Peak mobile population was 57, including up to two live ready ships. This proves ships were present; the log does not attribute damage or tactical success to them.

There were 42 completed model replies, 178 applied orders, zero request failures, and 25 rejected outdated/unavailable orders. Response median was 9.25 seconds and maximum 17.2 seconds. Thirteen Medic decisions were observed, nine accepted; 323 repair pulses include local-rule repairs on both teams. Maximum logged scheduling age was 107.8 seconds, which is not continuous time in the eligible queue.

Native frame statistics over 27,706 samples: median 16.67 ms, P95 25.92 ms, maximum 66.14 ms. Periodically sampled peak managed memory was 12.8 MiB. A prior game instance and two editors were running and were left intact; see tidal-native-processes.log. This is not an isolated performance comparison or stable 60 FPS acceptance.

The run logged 84 periodic-review unit entries out of 214 request-unit entries (including the unfinished final request), alongside 64 initial-review entries. Periodic work is substantial, but these counts alone do not prove it was unnecessary. A future scheduling experiment should compare event coverage, accepted decisions and idle periodic work before increasing review intervals; changing the interval blindly could hide tactical stagnation.

The audit now accepts --audit-map=ashen|split|tidal and --audit-faction=bastion|veil, rejects unknown values, and reports actual selected names plus peak live naval population. Default selection remains Ashen/Bastion. These diagnostic additions are source-only; the existing macOS distribution package is unchanged by this run. Source compilation passed with zero warnings/errors.

Evidence: tidal-native.log, tidal-native-results.json, tidal-native-debrief.png. Command: Godot --path . -- --native-match-audit --audit-map=tidal --audit-faction=veil --audit-model=qwen2.5:7b --capture-dir=/private/tmp/ra7-tidal-native.

This adds a second map/faction full native hybrid lifecycle case. Human balance, broader tactical acceptance, model throughput, stable performance and public distribution gates remain open.
