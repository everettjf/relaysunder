# Warm candidate dense rendering checkpoint

Application source: `b4b360da15103db553765cc78efc3b5762d83f67`, current packaged Release executable. Hardware reported Apple M3 Pro; native Metal renderer, 3840 × 2160 fullscreen, 60 Hz, VSync enabled, focus true at start and end.

Command from repository root:

```sh
'dist/Signal Front.app/Contents/MacOS/RA7 · Signal Front' -- --camera-render-audit --render-performance --full-armies --autonomous-scouts --defense-heavy --runtime-cadence --frame-interval-probe --native-resolution --capture-dir=/private/tmp/ra7-warm-dense-release
```

The 1,800-frame repeated combined-arms fixture completed with exit code 0 and CAMERA_RENDER_OK. Minimum mobile count was 90. Ordinary intervals: median 16.67 ms, P95 16.84 ms, maximum 22.00 ms; no ordinary interval exceeded 33 ms. The intentionally injected 75 ms diagnostic stall appeared as a 99.23 ms complete interval and is not a naturally occurring performance regression. These are FramePostDraw intervals, not display presentation timestamps.

Main drawing submission median/P95: 7.481/7.826 ms. Process CPU median/P95: 0.575/1.351 ms. Simulation advanced 30.07 seconds; all 1,800 samples had quiet effects audio active. Screenshot inspected to confirm the warm HUD and dense sea/air/land fixture rendered. Raw log: `warm-dense-release.log`.

This short offline workload does not establish full-match performance, expanded-map routing, model concurrency, physical Intel performance or sustained memory stability. Scout active frames were zero despite the option, so it supplies no scouting-path coverage. No game code or numerical balance was changed on the strength of this sample; it did not expose an ordinary-frame performance problem requiring a speculative optimization. Fixture screenshots are not marketing screenshots.
