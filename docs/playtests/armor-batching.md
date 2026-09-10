# Tank hull batching

Five ordered hull polygons now share one colored triangle submission and reused vertex/color/index buffers. Polygon triangulation still runs for each face, preserving oblique side-face handling. Projected facing axes are calculated once per tank. The turret, cooling slots, team markings and rail barrel retain their drawing order.

Build passed with zero warnings/errors. Native Metal eight-heading base/zoom/reset captures passed at 3456×2160. The zoom image (`armor-batched-native.png`) was visually inspected against `armor-native.png`; a read-only RGB comparison found 20 changed pixels across the full image. This is near-equivalence for these eight poses, not proof of exact equivalence for every possible heading. Mac OpenGL Compatibility base/zoom/reset also passed at the test's 1280×800 window, and `armor-batched-compatibility.png` was visually inspected. Production fullscreen/HiDPI settings are unchanged. This does not establish Windows runtime compatibility.

Full-army native Metal benchmark uses the same 1,800-frame periodically restored fixture as the preceding visual pass: 128 initial mobile units, 12 buildings, minimum 89 mobile survivors, no model calls.

| Run | Draw CPU median (ms) | Frame median (ms) | Frame P95 (ms) | Frame max (ms) |
| --- | ---: | ---: | ---: | ---: |
| Before batching | 9.068 | 16.77 | 18.50 | 21.56 |
| Batched first run | 8.622 | 16.63 | 17.89 | 20.43 |
| Batched clean repeat | 8.749 | 16.66 | 17.99 | 22.01 |

A 0.47-second screenshot-comparison process overlapped the first batched measurement, so a second run was performed without that work. Both support retaining the optimization, but these sequential local runs are not a statistical hardware survey. The clean repeat improves drawing median about 3.5% over the previous pass; the worst frame is not improved, and P95 still exceeds the 16.67 ms budget. Do not claim stable 60 FPS. Logs: `armor-batched-performance.log`, `armor-batched-performance-repeat.log`, `armor-batched-render.log`, `armor-batched-compatibility.log`.

Exports were not refreshed. Cohesive visual polish, sustained performance, normal-play balance and native Windows verification remain release work.
