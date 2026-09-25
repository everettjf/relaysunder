# Batched water geometry — 2026-09-09

Water tile fills now use one RenderingServer.CanvasItemAddTriangleArray call with indexed quads instead of 120 individual DrawPolygon calls on Tidal Reach. Vertex/color/index buffers are reused; positions and colors are refreshed on every draw, so same-size map replacements cannot retain old coordinates. Empty water maps return without submitting geometry. Shore foam and ripple strokes are still drawn above the combined surface. Shared corner colors, world-space animation and native-resolution rendering remain.

The Godot 4.7.2 C# API documentation installed with GodotSharp explicitly supports this indexed CanvasItem drawing API. Quads use a fixed diagonal; exact pixel identity with the former automatic polygon triangulation is not claimed.

Same 1800-frame full-army workload as `full-armies-performance.md`, on M3 Pro / Metal, native 3456x2160 content in a 3840x2160 window. Initial 128 mobile units, minimum live count 89, final total alive 107, repeated state restoration, no model calls.

| Measurement | Before water batching | After |
| --- | ---: | ---: |
| Water draw phase mean | 1.824 ms | 0.854 ms |
| Main draw CPU median | 9.734 ms | 8.667 ms |
| Frame interval median | 17.56 ms | 16.63 ms |
| Frame interval P95 | 19.71 ms | 18.02 ms |
| Frame interval maximum | 22.17 ms | 19.54 ms |

Evidence: `full-armies-batched-lines.log` versus `full-armies-batched-water.log`. Build passed with zero warnings/errors. Native base/zoom/reset checks passed, and base screenshot `full-armies-batched-water-native.png` was visually inspected. A separate native OpenGL Compatibility naval render also passed and was visually inspected (`batched-water-compatibility.log`, `batched-water-compatibility.png`). This confirms both rendering paths on this Mac; it is not Windows execution evidence.

P95 remains above a 16.67 ms frame budget, so sustained 60 FPS remains unproven. Model contention, other GPUs, full-match balance and dense-aircraft readability still need work. Distribution archives predate this optimization.
