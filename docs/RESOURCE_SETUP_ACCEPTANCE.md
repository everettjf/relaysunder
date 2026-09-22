# Starting funds, fast Jev decisions, and ore fields

New matches default to 5,000 credits per seat, with 1,200 and 10,000 options. Quick start, custom participants, and Jev setup share the selection, which is saved between launches. Archived simulations keep their original economy.

Jev defaults to a 200 ms wall-clock request interval; setup offers 100, 200, 500, and 1,000 ms. A single request remains in flight, and action validation still rejects stale or illegal choices. Legal building sites are cached and revalidated to avoid repeatedly checking the entire map. The session stops at 10,000 requests or 20 million input tokens.

New ore fields span approximately six tiles, with mineral beds, crystal clusters, rocks, and a decorative mine entrance. Opening deposits move toward the perimeter where valid routes and spacing permit. Interior expansion resources remain available. The field is clickable for harvesting and excluded from building placement; each field retains its existing shared resource pool and total amount. Radius and position survive saves and deterministic replays; old saves retain compact deposits.

Validation on 2026-09-22:

- Full rules suite: `TESTS_OK 2543`, including equal funds, saved resource footprints, opening miner access on all 11 maps, placement exclusion, deterministic replay, and 200 ms cadence.
- Native resource review: funding choices and Jev setup verified, screenshots inspected for grass, snow, and ashen battlefields. Rendering leaves the world hash unchanged.
- Real Jev match at 200 ms: 371 requests over 84.57 wall-clock seconds, average response 178.54 ms, zero API errors and zero late decisions. 220 applied decisions and 24 rejected actions; the replay verified 270 inputs and 338 hashes.
- The real match used accelerated simulation and Jev lost to the rules opponent. This validates request throughput and replay correctness, not an improved win rate.
- UI/settings persistence, all 33 map/faction teaching cases, and naval graduation checks pass. The batch tutorial audit yields one frame between cases to drain queued UI updates.
- Documentation and localization checks pass: 973 translated entries, no missing glyphs.

Reproduce the targeted native review with `--resource-review`; use `--self-test`, `--ui-layout-audit`, `--tutorial-flow-audit`, and `--naval-training-audit` for rules, settings, and teaching flows. The macOS archive verifier repeats the packaged regression and teaching checks outside the repository.
