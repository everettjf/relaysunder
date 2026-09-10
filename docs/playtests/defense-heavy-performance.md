# Dense defense workload

2026-09-09. Added opt-in `--defense-heavy` to the full-army native rendering audit. It adds eight Sentinel towers and four power plants per team to the existing 128-mobile combined-arms fixture. Ordinary game behavior and the default benchmark are unchanged. `DEFENSE_WORKLOAD` reports initial tower visibility.

Apple M3 Pro Metal, 3840×2160 window / 3456×2160 content, 1,800 measured frames with periodic fixture restoration, no model calls. Build passed; runtime exited 0 with base/zoom/reset captures. Initial 36 buildings include 16 Sentinels (12 visible to the player). Minimum mobile survivors 93.

Whole-frame median/P95/max: 25.94/29.17/34.95 ms. Drawing submission: 15.644/16.555/17.894 ms. Simulation median/P95: 2.991/6.445 ms. Mean drawing phases: water 0.896 ms, units 7.666 ms, effects/fog 0.857 ms, labels 4.386 ms. Compare the prior non-defense fixture's labels at 0.583 ms and whole-frame median 17.10 ms; this changes buildings, combat, visibility and routing together, so it does not isolate tower drawing cost.

Visual inspection of `defense-heavy-native.png` exposes excessive repeated building captions and long leader lines. Combined with label-phase timing, this identifies label presentation/layout as a concrete next optimization target. Keep selected-building identity and construction/status information accessible while reducing repetition; do not simply hide all information to improve the benchmark.

`--autonomous-scouts` was enabled but active scout-route telemetry was zero: dense observed anti-air leaves no active safe routes in the measured fixture. This run exercises unsuccessful planning and waiting, not moving-scout route following. It must not be presented as the latter. Scene directly spawns structures; it does not prove normal-economy progression or human gameplay balance.

Evidence: `defense-heavy-performance.log`. Distribution archives remain on the prior gameplay/art checkpoint; this change only adds benchmark coverage.
