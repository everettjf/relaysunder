# Naval water performance — 2026-09-09

The renderer audit now supports combining `--naval-render` and `--render-performance`: it retains the naval scene instead of replacing it with the swarm fixture. Workload logs report actual air/sea/ground/building counts instead of hard-coded swarm counts.

Long naval runs serialize the starting state to an immutable JSON string and decode a fresh state every 180 samples. A shallow Snapshot would retain mutable Unit references and would not restore the initial workload. Restoration occurs before timing begins; later allocation/GC effects may still influence samples. This fixture repetition is not an uninterrupted full battle.

Command: `Godot --path . -- --camera-render-audit --naval-render --shipyard-render --render-performance --long-performance --native-resolution`.

Measured on Apple M3 Pro, default Metal / Mobile renderer, 3840x2160 fullscreen window, 3456x2160 content, default camera zoom. Workload: 120 water tiles, three frigates, one scout, six buildings, no model requests. Thirty warmup frames followed by 1800 measured frames.

| Measurement | Median | P95 | Maximum |
| --- | --- | --- | --- |
| Wall frame interval through FramePostDraw | 16.67 ms | 16.88 ms | 17.33 ms |
| Main._Draw CPU callback | 4.181 ms | 4.491 ms | 7.546 ms |
| Simulation CPU | 0.057 ms | 0.400 ms | Not reported |
| UI update CPU | 0.098 ms | 0.145 ms | Not reported |

Evidence: `naval-water-performance.log`, exit 0, `CAMERA_RENDER_OK`. Build passed with zero warnings/errors. Resolution and window mode remained constant throughout measurement. Base/zoom/reset capture checks also passed.

This establishes a small naval-scene baseline including the new water; there is no measured before/after water comparison. It does not prove stable 60 FPS for large fleets, full combined-arms battles, model inference, other GPUs or Windows. Draw CPU excludes child Control rendering and GPU execution; wall intervals are not isolated GPU time or presentation latency. No package refresh was performed in this pass.
