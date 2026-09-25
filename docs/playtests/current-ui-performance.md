# Current UI performance baseline — 2026-09-09

Measured the current source after the denser 1440 × 900 base UI, infantry art, audio fixes, placement feedback and map boundary changes. Native Apple M3 Pro / Metal rendering at 3840 × 2160; 1800 measured frames after warm-up, repeated workload every 180 frames. Initial population: 80 air, 32 ground, 16 sea and 36 buildings; at least 93 living mobile units throughout. No build or second benchmark ran concurrently.

Frame median 16.66 ms, P95 17.52 ms, max 23.79 ms. Main drawing callback median 7.289 ms/P95 7.621 ms. Simulation median 2.936 ms/P95 6.180 ms. Selected UI preparation median 0.240 ms/P95 0.277 ms. Unit drawing mean 3.764 ms; water 0.857, effects/fog 0.818, labels 0.250 ms.

Largest measured unit draw groups: Tidebreaker 0.8102 ms/frame, Kestrel 0.7598, Tank 0.5706, Sentinel 0.5076. Shipyard has only one visible instance but 0.2833 ms/frame; its drawing direction currently recalculates SeaApproach through walkability filtering. These are investigation targets, not proven optimization gains.

Previous retained drone-art run: median 16.66 ms/P95 17.21 ms/max 23.44 ms. Current results are close; there is no obvious large regression, but this is one sample per version, not statistical equivalence.

Limitations: the fixture manually ticks at 1/60 rather than the normal 30 Hz accumulator, invokes selected UI updates, disables audio and makes no model calls. It includes profiling overhead, excludes child Control drawing from Main callback timing and does not isolate GPU cost. Despite the autonomous-scout flag, recorded active scout-route frames were zero, so this run does not certify route-overlay load. It does not prove sustained 60 FPS or full-match performance. No gameplay/export changes were made in this measurement turn.
