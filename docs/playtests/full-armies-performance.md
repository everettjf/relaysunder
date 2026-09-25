# Full-army combat rendering — 2026-09-09

Added `--full-armies` to the renderer performance audit. The fixture directly creates 64 mobile units per team on Tidal Reach: 80 aircraft (Hornets, Kestrels, Wisps), 32 ground units (tanks/rockets), 16 frigates, 12 buildings and 120 water tiles. Units receive real attack-move orders and run local combat/reactions. This is a funded/direct-spawn stress fixture, not a natural economy buildup; no model requests are made.

The 1800-sample run restores a serialized initial state every 180 frames, outside timing. Thirty warmup frames are excluded. Combat casualties reduce the minimum live mobile count to 89; all comparisons report the same minimum and final alive count. This is repeated peak-to-casualty combat, not 128 continuously surviving units. Fog visibility remains enforced; not every enemy is visible in every frame.

Native configuration: Apple M3 Pro, Metal / Mobile, fullscreen 3840x2160, aspect-fitted 3456x2160 content, default camera zoom during timing. Drawing phases were then instrumented to locate the cost. Counters are active only during benchmark measurement.

| Run | Draw CPU median | Unit phase mean | Frame median | Frame P95 | Frame maximum |
| --- | ---: | ---: | ---: | ---: | ---: |
| Initial baseline | 11.266 ms | Not recorded | 18.93 ms | 20.89 ms | 22.75 ms |
| Instrumented baseline | 11.236 ms | 6.117 ms | 18.88 ms | 20.87 ms | 23.75 ms |
| Batched aircraft lines | 9.734 ms | 4.548 ms | 17.56 ms | 19.71 ms | 22.17 ms |

Optimization: four drone rotor outlines now use one multiline call with precomputed arc segment offsets and a reused translated vertex buffer; crossing arms are batched as well. Kestrel engine strips share one multiline call. Rotor segment count, dimensions, colors, alpha and line widths are preserved. This reduced measured unit-phase time by about 26%. It did not change simulation or remove units/effects.

Evidence: `full-armies-performance.log`, `full-armies-phases.log`, `full-armies-batched-lines.log`, all exit 0 / CAMERA_RENDER_OK. Final build passed with zero warnings/errors. The final zoom image `full-armies-batched-native.png` was inspected: rotor outlines and aircraft exhaust remain visible, but dense aircraft overlaps and combat clutter remain an art/readability issue. The screenshot is after measured combat and has casualties; it is not a 128-live-unit picture.

Command: `Godot --path . -- --camera-render-audit --render-performance --full-armies --long-performance --native-resolution`.

This workload still misses sustained 60 FPS. Final simulation CPU median/P95: 1.779/4.002 ms; water phase mean 1.824 ms; effects/fog 1.160 ms; labels 0.572 ms. Frame intervals include scheduling through FramePostDraw, not isolated GPU time/presentation latency. Windows, other GPUs, inference contention, large selected formations, all weapon types and prolonged unreset matches remain unverified. No distribution refresh was performed.
