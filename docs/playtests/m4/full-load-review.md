# High-density performance coverage

Source baseline 6111f7d on the same Apple M3 Pro, 3840×2160 fullscreen. Each run used 1,800 samples, normal _Process with wall-clock delta, 30 Hz simulation accumulator and quiet live audio. They ran independently, without concurrent compilation or other stress work.

The existing compact full-army fixture starts with 128 mobile units and 36 buildings, including 16 Sentinel arrays. Its P95 was 19.19 ms, max 31.64 ms. However, casualties reduced mobile count to 90 between the three-second fixture resets, and autonomous scout routing was active in zero frames. Thus it is not sustained 128-unit or scout-routing certification.

The new `--expanded-theater` option places the same mixed forces on Tempest Coast, with scouts away from immediate combat and unexplored sectors to patrol. It retains normal fog, combat, damage, local autonomy and the same periodic workload restoration. Port/ground/sea positions are moved with their proper terrain layers. The ordinary game is unchanged.

The expanded run actually exercised scout routes in 1,798/1,800 frames (maximum two waypoints). Initial forces were 80 air, 32 ground and 16 naval, with minimum 89 mobile survivors between resets. Full frame interval P95 was **22.56 ms**, max 43.02 ms, eight intervals above 33 ms. This fails the planned 20 ms P95 target for this workload; it must not be merged into the passing full-match result.

A separate instrumented diagnostic attributed about 2.52 ms/frame to tank draw calls, the largest single role, with total unit submission about 6 ms/frame. Instrumentation adds overhead, so that run is attribution evidence only. An experimental fixed triangulation for planar tank roofs produced P95 22.45 ms and unchanged draw cost (~10.95 ms median); the benefit was not established and the change was reverted. Profiling the command submission path is the next action.

Evidence: `compact-full-load.log`, `expanded-full-load.log`, `expanded-full-load-profile.log`, `rejected-topology-experiment.log`. Full M4 performance acceptance remains open. These repeating synthetic workloads do not replace a complete match, model-concurrent run, or final exported package verification.

Follow-up: [tank batching](tank-batch-review.md) reduces mean unit drawing to 4.68 ms and complete-interval P95 to 20.10–20.22 ms in two runs. The target remains open.

Further follow-up: [frigate batching](frigate-batch-review.md) lowers unit submission to about 4.51 ms; P95 19.97–20.08 ms remains marginal and does not close the broader gate.
