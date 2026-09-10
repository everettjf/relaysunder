# Current 4K dense-defense performance and measurement scope

September 9, 2026. Apple M3 Pro / Metal, native 3840 x 2160 window and content, 1,800 samples. Initial 128 mobile units: 80 air, 32 ground, 16 sea; 36 buildings including 16 Sentinels, 12 visible. The same scenario restores every 180 samples, minimum mobile count 93 and final living entity count 132. No concurrent builds or benchmarks during measurements.

The first current-code run used the prior benchmark's economy-UI-only preparation. It recorded frame median 17.01 ms, P95 20.41 ms, max 28.16 ms, UI median 0.176 ms. Log: current-release-performance.log.

Inspection showed this skipped the new core-alert update, support UI and AI diagnostics. The benchmark now invokes those updates as well and mutes audio. The corrected run recorded frame median 17.01 ms, P95 20.17 ms, max 28.42 ms; drawing callback median 8.527 ms; simulation median 2.914 ms / P95 6.188 ms; UI preparation median 0.187 ms / P95 0.221 ms. Unit/building drawing mean was 5.014 ms, water 0.885 ms, effects/fog 0.789 ms and labels 0.250 ms. Log: current-ui-complete-performance.log. Both exited 0 and passed native-size base/zoom/reset captures. Small timing differences are run variance, not a measured optimization win.

This is a rendering/simulation workload, not a complete live gameplay benchmark. It ticks simulation at 1/60 per measured frame rather than Main's normal 30 Hz accumulator, has no model requests or real audio playback, and does not exercise active user interactions/tutorial state. Dense AA prevented active scout waypoints in this fixture, so it does not cover moving scouts through safe routes. CPU phase timings exclude child Control drawing and GPU execution. It does not establish stable 60 FPS, model-enabled full-army responsiveness, other hardware performance or human-play acceptability.

Only benchmark coverage changed; shipping gameplay and the current Mac archive are unchanged. Keep performance release gate open. The largest measured drawing phase remains units/buildings; further optimization should target that work without reducing the requested native resolution.
