# Full-width UI performance baseline

2026-09-09, Apple M3 Pro, Metal, 3840 x 2160 window and actual content. Current graphite sidebar and expanded canvas. Command: Godot --path . -- --camera-render-audit --render-performance --full-armies --autonomous-scouts --defense-heavy --long-performance --native-resolution.

1,800 measured samples, initial 128 mobile units (80 air, 32 ground, 16 sea), 36 buildings including 16 Sentinels. Workload restored every 180 samples to avoid casualty-driven simplification. Minimum 93 mobile units, final 132 living entities. No model calls. No active scout waypoints in this defense-heavy scenario; this does not measure moving scouts through safe routes.

Frame latency median 17.37 ms, P95 20.60 ms, maximum 28.01 ms. Main drawing callback median 8.694 ms; simulation median 2.971 ms; UI update median 0.177 ms. CPU timings exclude child Control rendering and GPU execution. Native base, zoom and reset captures all matched window size; audit exited 0.

This is a current single-machine baseline, not a stable 60 FPS claim. Earlier letterboxed measurements used fewer content pixels and cannot isolate the impact of this UI change. No concurrent build or benchmark was run during measurement. Log: fullwidth-ui-performance.log.
