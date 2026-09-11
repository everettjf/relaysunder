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

## Complete frame-interval accounting (2026-09-10 rerun)

The latency timer above starts after the per-180-frame snapshot restore and ends at
`FramePostDraw`, so it cannot see restore, reporting, collection or scheduling work. The audit
now also times the interval between successive `FramePostDraw` callbacks, which covers every
kind of work in the loop, and it separates fixture overhead from gameplay:

- `RENDER_COMPLETE_INTERVAL`: all intervals.
- `RENDER_INTERVAL_ATTRIBUTION ordinary[...] restoreOnly[...] restoreReport[...]`: restore
  frames (snapshot rebuild every 180 frames) and report frames (percentile print plus memory
  sampling every 1800 frames) are reported separately so a fixture cost is not read as a
  player-facing hitch.
- `RENDER_HITCH frame=...`: any ordinary interval above 33.3 ms, listed with its frame index.
- `RENDER_ENVIRONMENT frame=begin|N|end`: window focus, vsync mode, screen refresh rate,
  max-FPS cap, window mode and size, so a pacing shift in a long run can be attributed.

A diagnostic-only run injected a known 75 ms stall and asserted that the new interval report
captures it (`FRAME_INTERVAL_PROBE_OK ... countedGapMs=83.71`), proving the pre-update work is
counted. That stall is excluded from acceptance.

Two full 18,000-frame native runs of the same command produced different pictures, and the
environment line explains why:

| Run | Window focus | Ordinary intervals | Fixture restore | Fixture restore + report |
|---|---|---|---|---|
| 1 | lost at game time 252.53 s and not regained | max 1196.51 ms, 4 over 33.3 ms | median 16.90, max 28.85 | median 18.62, max 29.00 |
| 2 | held for the whole run | median 16.66, P95 18.53, max 33.31 ms, 0 over 33.3 ms | median 26.19, max 29.34 | median 26.90, max 27.38 |

Run 1 also shifted its median from 16.66 ms to about 12.0 ms from frame ~10800 onward and lost
about 200 MB of resident memory, while run 2 held a 16.66–16.67 ms complete-interval median and
18.55–18.89 ms P95 in every one of its ten segments with focus, vsync `Enabled`, 60 Hz refresh
and an unchanged fullscreen 3840 × 2160 window throughout. The 1.2 s stall and the regimen change in run 1 are
therefore attributed to the lost-focus window and the operating system, not to game load — an
inference from the recorded environment, not a profiler trace. Run 1 was not a benchmark of the
game; it was a benchmark of a backgrounded window.

Result: with the window focused, the five-minute native 4K dense fixture shows no ordinary
frame interval above 33.3 ms (the single slowest ordinary interval was 33.31 ms, one dropped
vsync interval). The fixture's own restore and report frames cost 26–29 ms and are now visible
instead of being silently mixed into the gameplay distribution. Resident memory moved
474 → 481 MB, dropped to 417 MB after a reclaim and stayed at 416.7 MB; managed memory stayed
between 10.7 and 12.2 MB with generation-2 collections advancing from 3 to 6. These remain
sparse samples, not a leak proof, and this is still one machine, one workload and one build.

Evidence: `playtests/interval-attribution-unfocused.log` (run 1), `playtests/interval-attribution-focused.log` (run 2) and `playtests/interval-probe.log` for the injected stall. Both runs exited cleanly. No gameplay, art, save state or distribution package changed.

Large-theater pathfinding, which this fixture does not exercise, is measured separately in
[large-map-routing.md](large-map-routing.md).

## Where the remaining frame time goes: garbage collection

The same loop now also records, for every interval, whether the generation-0 collection count
changed inside it and how many bytes the main thread allocated. Three 1800-frame native dense runs
were captured. The window was unfocused in all three, so they ran uncapped at an 11.9–14.0 ms
median instead of the 16.67 ms vsync interval; the comparison between buckets is still valid
because both buckets come from the same runs.

| Bucket | Frames | Median | P95 | max | over 33.3 ms |
|---|---:|---|---|---|---:|
| ordinary, a generation-0 collection occurred | 30–31 | 12.6–15.8 ms | 19.5–26.1 ms | 23.8–30.1 ms | 0 |
| ordinary, no collection | 1760–1761 | 11.9–14.0 ms | 16.6–17.3 ms | 212–1202 ms | 2–6 |

- The main thread allocates about **140 KB per frame** (worst single frame 1.5 MB), which produces
  roughly one generation-0 collection per second.
- A collection costs that frame about 0.7–2 ms and lifts its P95 to 19–26 ms, but **no collection
  frame exceeded 33.3 ms in any of the three runs**.
- Every interval above 33.3 ms — including the ~1.2-second stalls — happened in a frame with **no**
  collection, which matches the unfocused-window stalls recorded in the interval section above.
  Garbage collection is therefore not the cause of the frame tail.
- Cutting allocation would remove about one slightly slow frame per second, not the outliers. The
  ~140 KB per-frame rate is now measured, and it is the next candidate if per-frame cost has to fall
  further.

The focused 60 Hz regime could not be captured today: the window lost focus in all three attempts.
At 60 Hz each frame runs more simulation than in these uncapped runs, so per-frame allocation and
collection frequency would be somewhat higher than measured here.

## Frame composition and the residual tail

Three focused 1800-frame runs of the dense native fixture (3840 × 2160, 60 Hz vsync, quiet live
audio, no model). `_Process` is the whole update including simulation, UI and audio; `_Draw` is the
main drawing-submission callback.

| Run | Ordinary median | P95 | max | over 33.3 ms | mean `_Process` | mean `_Draw` | Frames with `_Process` over 5 ms | Their mean interval |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 16.67 | 16.92 | 21.83 | 0 | 1.03 | 7.72 | — | — |
| 2 | 16.67 | 17.23 | 22.32 | 0 | 1.11 | 7.77 | 65 of 1791 | 18.96 |
| 3 | 16.67 | 17.19 | 21.95 | 0 | 1.10 | 7.68 | 48 of 1791 | 19.14 |

Composition of the five slowest ordinary frames of run 1:

| Frame | Interval | `_Process` | `_Draw` | Accounted | Rest |
|---:|---:|---:|---:|---:|---:|
| 44 | 21.83 | 9.51 | 6.68 | 16.19 | 5.64 |
| 1512 | 21.51 | 8.89 | 8.11 | 17.00 | 4.51 |
| 1692 | 21.45 | 9.04 | 8.24 | 17.27 | 4.18 |
| 792 | 21.40 | 8.95 | 7.76 | 16.71 | 4.69 |
| 612 | 21.38 | 9.02 | 7.66 | 16.68 | 4.70 |

- The two measured callbacks explain 16.2–17.3 ms of each 21.4–21.8 ms slow frame; only 4.2–5.6 ms is
  scheduling, present/GPU wait or engine work outside them. The earlier suggestion that the residual
  tail was GPU or scheduler cost **is not supported**: the slow frames are the frame's own CPU work.
- Every slow frame is the 30 Hz accumulator running **two simulation steps in one frame**: 48–65 of
  1791 ordinary frames (2.7–3.6%) have `_Process` over 5 ms, and their mean interval is 19.0–19.1 ms
  against 16.6 ms for the whole run.
- Everyday cost is `_Draw` 7.7 ms — 5.1 ms of it unit drawing — plus `_Process` 1.0–1.1 ms, against a
  16.67 ms budget, so about 8 ms of headroom.
- **No ordinary frame reached 33.3 ms in any of the three runs**, and generation-0 collections cost
  well under a millisecond on the 20 frames that contained one.

Read together with the earlier sections: the dense fixture's "P95 above the 16.67 ms budget" is a
sub-millisecond spread above a vsync-locked median plus a 3% population of two-step frames reaching
~19–22 ms. It is a mild pacing cost, not a stutter, and no frame missed two vsync intervals. The
remaining headroom work, in measured order, is unit-drawing CPU (5.1 ms), those two-step frames and
simulation allocation (37.7 KB per frame).

Evidence: `playtests/frame-tail-1.log`, `frame-tail-2.log` and `frame-tail-3.log`.

## Native confirmation of the simulation fixes

The three simulation changes documented in [large-map-routing.md](large-map-routing.md) —
collecting building cells once per path request, selecting targets in one ordered pass, and
removing the per-expansion array and repeated tests from A* — were measured against the pre-fix
`v0.1.0` source (`de60d7f`) by swapping only `Scripts/Simulation.cs`, so the harness, rendering and
instrumentation are identical between builds.

Native dense workload (the fixture above, 1800 frames, 3840 × 2160; all four runs were focused from
the first frame to the last):

| Build | Runs | `_Process` median | `_Process` P95 | Frame interval median | Frame P95 | Frame max |
|---|---:|---|---|---|---|---|
| before the fixes | 2 | 0.916 / 0.832 ms | 6.898 / 6.910 ms | 16.66 ms | 19.55 / 19.90 ms | 24.50 / 25.01 ms |
| all three fixes | 2 | 1.080 / 0.408 ms | 4.977 / 4.990 ms | 16.67 ms | 18.22 / 17.54 ms | 23.17 / 23.50 ms |

- Simulation/host CPU P95 fell from 6.90 ms to 4.98 ms (−28%) in **both** runs.
- Presentation interval P95 fell from 19.55–19.90 ms to 17.54–18.22 ms, and the worst interval from
  about 25.0 ms to 23.5 ms.
- The median is the 60 Hz vsync interval in all four runs, so a vsync-locked scene does not show a
  median change.
- The median `_Process` stays bimodal (0.41–1.08 ms in both builds), so it is not usable as a
  comparison; only the P95 is.

Complete native rules-only match (Frontier Expanse / Bastion / combined-arms / Standard,
3840 × 2160, live audio). The simulation is deterministic, so both builds played the same
255.69-second match with the same winner and the same 58 peak living units:

| Build | Frames | Median | P95 | max | over 33.3 ms | Average cores | CPU ms/frame |
|---|---:|---:|---:|---:|---:|---:|---:|
| before the fixes | 15,338 | 16.66 ms | 17.53 ms | 44.66 ms | 2 | 0.530 | 8.83 |
| all three fixes | 15,340 | 16.67 ms | 16.87 ms | 33.03 ms | 0 | 0.519 | 8.65 |

Both runs stayed in the 60 Hz vsync regime — 15,338 against 15,340 frames over the identical match —
so the pairing is meaningful, but the pre-fix run's window was flagged unfocused for most of its
duration while the post-fix run held focus. In an earlier attempt the same flag coincided with an
uncapped 6.97 ms median and twice the frame count, so **this match pairing is weaker evidence than
the dense workload above**, where focus held end to end. Treat the match result as consistent with a
small tail reduction (P95 17.53 → 16.87 ms, two frames over 33.3 ms → none), not as a controlled one.

What this confirms and what it does not: the fixes reduce the simulation CPU tail and, on the dense
native workload, the frame-interval tail, while leaving a vsync-locked median unchanged. Neither
test is a played match, neither uses a profiler or GPU counter, and the rules-only match is not a
balance or playability assessment.

Raw evidence: `playtests/confirm-a-{before,after}-{1,2}.log` for the dense workload and
`playtests/confirm-b-{before,before-2,after}.log` for the rules-only match, including the rejected
first control attempt.
