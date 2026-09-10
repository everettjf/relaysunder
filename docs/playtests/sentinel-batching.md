# Batched Sentinel architecture

2026-09-09. Replaced 24 separate filled-polygon submissions per tower with one colored triangle array (96 reusable vertices, 144 indices). Armor faces and recessed cell covers retain their order and colors; small team strips, antenna and sensor lights remain separate. Picking is unchanged. Build passed with zero warnings/errors.

Same native dense-defense fixture, 1,800 samples, Apple M3 Pro Metal, 3456×2160 content in a 3840×2160 window, 128 initial mobile units, 16 Sentinels, no model calls. Before/after frame median: 22.00 → 18.01 ms; P95: 25.38 → 21.26 ms; maximum: 30.37 → 29.69 ms. Mean unit drawing: 7.861 → 5.342 ms. Median total drawing submission: 11.715 → 9.011 ms. Label phase remains approximately 0.25 ms. No concurrent CPU tool work ran during measurement. Both workloads finished with 132 living entities.

Native audit exited 0 and passed base/zoom/reset captures. `sentinel-batched-native.png` was visually compared with `context-label-native.png`: armor sides, launcher covers, team strips and sensor crown remain present without obvious depth errors. Log: `sentinel-batched-performance.log`. This remains single-machine sequential evidence, not stable 60 FPS or Windows validation. Construction/disabled state and OpenGL need follow-up rendering checks after batching. Distribution archives predate the contextual-label and batching changes.

Pillow RGB comparison of those two base captures found zero changed pixels across 7,464,960 pixels. Thus this fixed initial view is pixel-identical; it does not prove every camera, animation or construction state is identical.
