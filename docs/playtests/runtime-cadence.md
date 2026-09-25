# Normal update-loop performance — 2026-09-09

Added optional --runtime-cadence to the existing native render-performance fixture. Automatic node processing remains disabled so the harness can call the actual Main._Process once per rendered frame using elapsed wall time. This exercises its normal 30 Hz accumulator, local AI, complete UI updates, event handling and native AudioStreamPlayer processing. Audio is enabled at 0.001 effects volume to avoid loud benchmark playback; preferences are not saved. Rules-only mode is enforced and the harness fails if a model request appears. It records simulated time and frames with an active audio voice, requiring both to be nonzero.

Initial native 3840 × 2160 run: 1800 samples, frame median 16.66 ms/P95 17.84 ms/max 22.82 ms; _Process median 2.510 ms/P95 6.737 ms; 30.04 simulated seconds, 1701 audio-active frames. Initial 80 air/32 ground/16 sea/36 buildings, repeated every 180 frames to prevent casualties from making the test progressively cheaper.

Removed obsolete HUD, network, selection-detail and feed assignments in Main._Process that were immediately overwritten unconditionally by UpdateEconomyUI. This avoids duplicate label invalidation and string work without changing the final presented text; training-specific overrides still run afterward.

Limits: synthetic repeated workload, no physical input, no inference concurrency, quiet audio without subjective mixing acceptance, no whole uninterrupted match, single developer Mac, no isolated GPU timing. Frame tails above 16.67 ms still preclude claiming stable 60 FPS. Runtime _Process costs cannot be equated to the older benchmark's separate simulation/UI timings.

After redundant HUD removal: frame median 16.66 ms/P95 17.65 ms/max 22.70 ms; _Process median 2.321 ms/P95 6.546 ms; 30.01 simulation seconds and 1705 audio-active frames. No build or other test overlapped either eligible run. One run each suggests reduced update cost, not statistical FPS certification.

Final exported app passed a short 180-frame runtime smoke check (3.00 simulated seconds, 180 audio-active frames), run after archive checks completed. This short run is not comparable to the long repeated workload. Independent archive verification passed 614 self-tests, UI, six full tutorials, naval training and integrity/signature checks.
