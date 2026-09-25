# Autonomous scout routing performance

The old full-army fixture gave every unit manual advance orders, so it did not exercise autonomous Wisp routing. Added `--autonomous-scouts` with `--full-armies`: its 16 Wisps use Tactical local AI; other units retain their original manual orders. Total initial population remains 80 aircraft, 32 ground units, 16 ships and 12 buildings. `SCOUT_ROUTING_WORKLOAD` records active scout-route frames and maximum waypoint count.

Three native Metal runs on the same Apple M3 Pro, 3840×2160 window / 3456×2160 content, 1,800 samples, periodically restored fixture, no model calls:

| Version | Simulation median/P95 ms | Frame median/P95/max ms |
| --- | --- | --- |
| Initial routing | 1.894 / 7.705 | 16.68 / 22.30 / 26.05 |
| Safe-route reuse experiment | 1.922 / 7.726 | 16.77 / 22.70 / 26.25 |
| Idle planning retry interval | 1.748 / 3.882 | 16.65 / 18.08 / 23.75 |

All runs record active routes in all 1,800 sampled frames, maximum 21 waypoints, minimum 92 surviving mobile units and 111 final living entities. Direct-spawn periodically reset fixtures are not continuous natural full-army matches. Route telemetry is observed before the per-frame simulation timer.

Safe-route reuse showed no benefit and was removed. Investigation found that idle scouts with no safe destination retried several BFS searches on every hybrid tick. Tactical destination planning now also respects the existing 1.2-second repath interval; moving scouts retain their 1.2-second recheck. The final run reduces simulation P95 approximately 50% and whole-frame P95 approximately 19% relative to initial routing. This is local sequential-run evidence, not a hardware survey or stable 60-FPS claim: frame P95 remains above 16.67 ms.

Final build: zero warnings/errors. `scout-routing-backoff-tests.log`: TESTS_OK 564, exit 0. Native base/zoom/reset captures pass in all three runs. Logs: `autonomous-scouts-performance.log`, `autonomous-scouts-reuse-performance.log`, `autonomous-scouts-backoff-performance.log`. The intermediate test log `scout-route-reuse-tests.log` is retained for the discarded experiment. Native visual path review, 64 fully autonomous scouts, live-model concurrency, Windows and export refresh remain unverified.
