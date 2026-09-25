# Current source core-flow review

Source following 8943a2d, committed with this record. These are development-source checks before candidate freeze, not exported-package acceptance.

- UI layout audit passed. It includes actual save recovery UI, failed settings-save retry, replay browser/playback/seek/order list/diagnostics, manual interaction, provider fallback feedback and tutorial mode switching.
- The model recovery audit now explicitly executes 60 live frames while an inference task remains unresolved. Simulation time advances, the same request remains pending, and the player's manual order and revision remain intact. This uses an injected pending task, not a network timeout or model-quality evaluation.
- All 22 map/faction teaching cases passed using ordinary starting resources, actual build/recruit/input handlers, ore delivery and relay capture. Teaching completion also starts a fresh ordinary skirmish. The process exited successfully; a completion marker alone was not treated as process termination.
- Three recorded 90-second scenarios (default map, map 7, map 9) replayed with all 90 checkpoint hashes matching. Dropping the first input produced a detected divergence in each case. This is replay determinism evidence, not a full-length battle or old-version save compatibility guarantee.

The replay benchmark initially quit the scene tree directly and reported four leaked ObjectDB instances. It now returns its exit status to Main, which uses the existing mixer-drain and stream-disposal shutdown path. The repeated benchmark retained its positive/negative results and exited with no object-leak warning.

Evidence: `core-ui.log`, `tutorial-flow.log`, `replay-cleanup.log`. Documentation and asset inventory validators also passed; asset inventory validation is not legal clearance. Full M1–M4 acceptance remains open, including remaining roster visuals/sound, isolated native performance and an independently verified final package.
