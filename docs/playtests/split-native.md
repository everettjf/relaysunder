# Split Basin full native match — September 9, 2026

The current exported Mac app completed Split Basin / Bastion / Standard in rules-only mode, using the existing scripted player baseline and normal real-time _Process. No simulation speedup, world resets or inference occurred. This package includes artillery building priority, aircraft formation movement and large-selection overlays.

Computer victory by command-core destruction occurred at 251.49 game seconds / 251.67 wall seconds. The native debrief was visually inspected and the actual replay button created a fresh running world; process exit was zero. The run recorded 145 local repair pulses across both teams, peak 57 mobile units and no naval units. Economy and reserved-population invariants remained valid.

At 3840×2160 over 15,088 frame samples: median 16.67 ms, P95 18.28 ms, maximum 26.93 ms. Periodically sampled peak managed memory was 13.0 MiB. An older game instance, two editors and the idle Ollama app were present (split-native-processes.log); no existing apps were closed. This is current-environment evidence, not an isolated optimization comparison or a hardware-wide 60 FPS guarantee.

The result agrees with the rounded 251-second Split/Bastion baseline headless case after artillery targeting changes. This adds native lifecycle coverage for the remaining map but does not prove every map/faction/difficulty/mode combination or human balance. It also does not exercise a full 64-aircraft player formation during combat; separate fixtures cover that interaction.

Evidence: split-native.log, split-native-results.json, split-native-debrief.png. The package timestamp and configuration are retained in the JSON. Command: tools/run_macos_audit.command --native-match-audit --audit-map=split --audit-faction=bastion, with RA7_AUDIT_OUTPUT=/private/tmp/ra7-split-native-current. No code or package changes were required by this audit.
