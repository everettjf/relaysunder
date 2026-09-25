# Measured frigate hull batching

September 9, 2026. Added opt-in --profile-unit-draw instrumentation to the existing render benchmark. It records CPU submission time and visible draw count per unit kind only during measured samples. It excludes visibility/sorting, later health/label overlays and GPU execution; instrumentation adds some overhead, so compare instrumented runs together.

The dense-defense baseline identified Tidebreaker as the largest measured unit class: 1.1055 ms/frame, 91.68 microseconds per visible instance, mean 12.06 visible. Hornets followed at 0.9233 ms/frame, Kestrels 0.7597, tanks 0.5715 and Sentinels 0.4988. Log: unit-draw-profile.log.

Replaced four consecutive convex planar frigate hull/shadow/deck polygon submissions with one colored triangle array. Static fan indices preserve face order; 27 reusable vertices/colors retain the original coordinates, colors and alpha. Bridge, turret, trim, wake, picking, combat and movement are unchanged. No heading cache or lower-resolution rendering was introduced.

Same 1,800-sample native 3840 x 2160 instrumented workload: Tidebreaker mean fell from 1.1055 to 0.8254 ms/frame (about 25%), 91.68 to 68.45 microseconds/instance, with mean visible count unchanged at 12.06. Frame median/P95 were 17.33/20.48 ms before and 16.87/20.10 ms after. Maximum increased from 25.87 to 30.36 ms; this is single-machine sequential evidence, not a stable-60-FPS or tail-latency guarantee. Model calls and real audio are excluded; see current-release-performance.md for benchmark scope. Log: frigate-batch-performance.log.

RGB comparison of fixed initial 3840 x 2160 frames found zero changed pixels across 8,294,400 pixels. An additional eight-heading native fixture passed base/zoom/reset captures and was visually inspected (frigate-headings-native.png, frigate-headings-native.log). This demonstrates those views, not every possible combat scene. Build passed with zero warnings/errors. Final Mac package evidence follows.

Mac archive built 2026-09-09T17:26:11.624877+00:00. Independent verification exited 0: 609 tests, full UI lifecycle, all six guided-training/graduation cases, naval combat/service/retry/graduation, signature, integrity and notices passed. SHA256 7a1642164cee6c13eb68ee6cc2fb8afcab0315467824cb5383c0da0cd0f6c2e1. Evidence: frigate-batch-macos-archive.log and frigate-batch-standalone-*.log. Development build; complete release gates remain open.
