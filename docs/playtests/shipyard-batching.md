# Shipyard face batching — 2026-09-09

Each of the six shipyard blocks formerly submitted three opaque quadrilateral faces separately. Reusable 12-vertex buffers and an 18-index triangle array now submit each block once, preserving wall/side/roof ordering and all intervening detail/animation calls. Block-face submissions fall from 18 to 6; unrelated drawing remains unchanged.

Fixed native 4K base frame is RGB-pixel-identical against the retained pre-experiment frame. Isolated 1800-frame dense combined-arms measurement: shipyard mean draw 0.1934 ms versus retained baseline 0.2833 ms (about 32% lower). Frame median 16.66 ms, P95 17.58 ms, max 23.39 ms versus baseline 16.66/17.52/23.79 ms. This is a local CPU submission improvement, not evidence of a whole-game FPS gain. Same 80 air/32 ground/16 sea/36 building initial fixture, minimum 93 living mobile units. No concurrent build/test was running during measurement.

Benchmark limitations remain: manual 1/60 ticks, selected UI updates, muted audio, no model calls, no active scout-route frames, one developer Mac and profiling overhead. Full interactive match, GPU isolation and sustained frame-rate acceptance remain open. The earlier SeaApproach experiment stays reverted.

Final exported app passed native 4K naval rendering at base, zoomed and reset views. Independent archive verification passed 614 self-tests, UI, all six guided tutorials, naval training and integrity/signature checks.
