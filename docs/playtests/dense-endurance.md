# Dense combined-arms endurance — 2026-09-10

## Scope and workload

Current gameplay/art is the `de836f9` checkpoint. A native macOS packaged baseline ran on Apple M3 Pro, Metal Forward Mobile, 3840×2160. The fixture starts with 80 air units, 32 ground units, 16 ships and 36 buildings including 16 Sentinel defenses. Normal `_Process` uses measured wall delta, the 30 Hz simulation accumulator, UI updates and active quiet audio; model requests are disabled. Every 180 samples restores the original snapshot so casualties cannot progressively empty the workload. This is synthetic stress testing, not a naturally played match or proof of strategic AI quality.

The legacy coastal fixture deliberately uses zoom 1.0 and dense on-screen forces rather than the new 0.2 expanded-map opening view. Autonomous scout mode was enabled, but the measured short run recorded zero active scout-route frames; it must not be cited as long-range scouting/pathfinding coverage.

## Packaged 1,800-frame baseline

All 1,800 measured frames completed with no engine errors and clean exit. Median/P95/max wall-frame latency was 16.66/16.81/32.92 ms. Minimum mobile count was 90 (128 at each snapshot reset); 1,696 sampled frames had active effects audio. Simulation advanced 30.01 seconds across the repeated workload.

Main drawing CPU submission median/P95 was 6.795/7.218 ms. Per-unit profiling attributed a mean 1.642 ms/frame to tanks (15.24 visible on average), the largest mobile-unit category. This is CPU submission, not isolated GPU time; it does not by itself justify simplifying the tank art. A single process RSS sample at 20 seconds was 499,776 KiB (~488 MiB), which is not a peak or memory-growth measurement.

Evidence: `dense-current.log`; original captures `/private/tmp/ra7-dense-current/` are local only.

## Longer diagnostic

The source-only `--endurance-performance` mode extends the existing repeatable native workload to 18,000 frames, records a percentile report every 1,800 frames and samples resident/managed memory without forcing garbage collection. It adds diagnostics only; the local player package remains the preceding verified build until a future export. Segment logs are printed after measured rendering; their small reporting cost and normal scheduling can affect the following frame. RSS samples include process memory and are not GPU allocation accounting or a leak proof.

## Completed 18,000-frame result

The source Debug build completed all ten 1,800-frame segments at native 4K, cleanly exited, and logged no engine errors. It exercised 300.06 seconds of simulation and 16,899 frames with active effects audio; minimum mobile count was 90. Overall measured frame latency median/P95/max was 16.66/18.95/25.47 ms. Individual segment P95 values stayed between 18.82 and 19.06 ms, without progressive degradation. Source Debug and the earlier Release package are different build configurations; their results are not a controlled optimization comparison.

Resident memory started at 472.97 MiB, peaked among sparse samples at 481.64 MiB and ended at 419.81 MiB. Managed memory samples ranged from 6.65 to 14.31 MiB and ended at 7.30 MiB; generation-2 collection count advanced from 3 to 6. These samples show no monotonic growth in this five-minute repeatable scenario, not proof of no leaks across long sessions. `GC.GetTotalMemory(false)` is a heap estimate and can include garbage awaiting collection; RSS changes do not identify their cause.

Main drawing CPU submission median/P95 was 7.865/8.283 ms. Whole `_Process` CPU median/P95 was 1.218/6.784 ms. The existing latency timer starts after the per-180-frame snapshot restoration and ends at FramePostDraw; it is not a full presentation-to-presentation interval and excludes restoration/reporting overhead. Screen captures before/after the measurement are also excluded. Treat this as stable measured runtime/render workload latency, not a comprehensive player-facing stutter acceptance test.

The initial native screenshot was inspected to confirm the dense sea/air/land fixture rendered. Remaining work: real expanded-map long-distance traffic/scouting, presentation interval/hitch accounting, optional model concurrency, longer natural matches and other hardware. This closes the immediate question of gross five-minute degradation in this controlled offline workload, not the full release performance gate.

Reproduce from a built source checkout:

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --render-performance --full-armies --autonomous-scouts --defense-heavy --runtime-cadence --endurance-performance --native-resolution --capture-dir=/private/tmp/ra7-dense-endurance
```

Raw evidence: `dense-endurance.log`. Source build: `.build-cache/dense-endurance-build.log` (zero warnings/errors). No gameplay, art, saved user state or distribution package changed during this diagnostic pass.
