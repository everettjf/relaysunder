# Jev player acceptance — 2026-09-22

Real provider: `jev-1.13.0`, TypeSafe System One. Key loaded locally, never recorded.
Command: native Godot `--jev-live-audit`; game advances at 4× wall time to shorten the test.

- Finished match: Bastion external player vs Veil rules AI, Veil won.
- Simulated duration: 207.35 seconds; wall time: 52.35 seconds.
- 24 real API calls, 62,794 reported input tokens.
- Mean round trip 135.6 ms; last 126.6 ms.
- 27 accepted non-wait choices; 2 rejected stale/invalidated choices.
- 0 API errors; 0 expired responses.
- 44 recorded game inputs, 209 hash checkpoints; full replay matched (`JEV_REPLAY_OK`).
- Native expanded/collapsed panel captured at 1600 × 1000; subsequent spacing refinement separates it from the field-manual controls.
- Complete simulation suite: `TESTS_OK 2497`, including 18 Jev tests (provider parsing, pause invalidation, budgets, fog, idempotency, revisions, authenticated loopback HTTP and replay).

This is integration evidence for one real match, not a win-rate or general model-strength benchmark. No scripted economy/tactics director ran for the external seat. Jev built structures, recruited units and issued army orders through the same validated adapter exposed by the HTTP API.

Final-layout rerun: finished at 214.48 simulated seconds (54.12 wall seconds), 24 calls, 55,777 input tokens, 150.4 ms mean latency, 0 API errors, 0 late replies. Veil won again. All 43 recorded inputs and 216 hash checkpoints reproduced. The final cyan probability bars and compact header were visually inspected; the panel clears the existing manual/monitor buttons. Native `--ui-layout-audit` passed, and localization verification reports 971 entries with zero missing strings.

Final boundary regression: all 19 Jev tests pass after rejecting null/empty candidate IDs before they reach telemetry. The pure API panel now shrinks to its content; the Chinese native expanded/collapsed audit passes with the smaller panel.
