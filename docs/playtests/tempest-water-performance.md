# Tempest Coast water rendering — 2026-09-10

The repaired full source match completed, but its native 4K frame median was 27.80 ms. A paid-economy Tempest Coast fixture at 180 simulation seconds reproduces the map workload: 1920 water tiles, 7 airborne and 47 ground units, 19 buildings, default 0.8 zoom. All below use native 3840 × 2160 on this Apple M3 Pro; no other game or build ran during measurement.

## Measured changes

The first 180-frame profile measured water CPU submission at 16.511 ms, total drawing median 22.086 ms, wall-frame median 31.32 ms / P95 34.44 ms. Caching the per-draw viewport origin alone made little difference (water 15.820 ms).

Caching static coastal colors/shoreline and omitting offscreen ripple strokes reduced water to 6.229 ms. Sharing identical water corners reduced vertex storage without a measurable extra frame-rate benefit. Native base/zoom/reset captures through this stage were pixel-identical to the original.

An 1800-frame normal-runtime profile then isolated the remaining cost: color updates 0.095 ms, mesh submission 0.047 ms, shores 0.036 ms, individual ripple calls 6.140 ms. Batching the same ripple segments, with their individual alpha/color and animation, removed the per-ripple call overhead.

Final source normal-runtime result: water 0.554 ms, ripple portion 0.376 ms, frame median 16.66 ms / P95 16.81 ms / max 21.58 ms across 1800 frames. The 30 Hz simulation advanced 30.01 seconds, with full HUD and quiet music/effects; 1165 frames had an active effects voice. The workload resets every 180 frames to prevent casualties making later samples cheaper. This is sustained repeated-workload coverage, not a full-match or model-concurrency guarantee.

The final default capture was inspected. Batching uses disconnected segments, so antialiasing at segment joins differs slightly: 2861 of 8,294,400 pixels differ, mean RGB deltas below 0.001 on the 0–255 scale, maximum 10. No map, shore, unit or wave motion was removed. Default/zoom/reset rendering and clean shutdown completed without engine errors.

Logs: tempest-profile-before.log, tempest-runtime-before-batch.log, tempest-runtime-after-batch.log in this directory. Captures remain local under /private/tmp/ra7-tempest-ripple-final. These are source Debug-runtime results; the updated exported package needs its own acceptance.
