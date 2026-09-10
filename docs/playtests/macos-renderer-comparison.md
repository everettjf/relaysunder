# macOS renderer comparison — 2026-09-09

The project now prefers the Mobile renderer with the native Metal driver on macOS. The global default remains GL Compatibility, so the Windows configuration is unchanged. RenderingDevice-to-OpenGL fallback remains enabled. Normal launch on this development Mac reports Metal 4.0 / Forward Mobile / Apple M3 Pro without renderer command-line overrides. This is a platform-specific choice based on measured frame pacing, not a claim that Mobile is universally faster for 2D games.

## Measured comparison

All runs used a 3840x2160 fullscreen window, 3456x2160 aspect-fitted native content, 64 drones, 24 ground units and two cores, no model requests. The short comparisons used 180 samples after warmup. The long run used 1800 samples, restarting the same fixture every 180 frames so casualties or victory could not make the workload progressively cheaper. Fixture reset work happens before the timing start; resulting allocation/GC effects can still affect later frames. This repeated workload is not a continuous full-match stress test.

| Configuration | Samples | Median frame wait | P95 | Maximum |
| --- | --- | --- | --- | --- |
| Compatibility, VSync | 180 | 17.93 ms | 33.49 ms | 34.52 ms |
| Compatibility, no VSync | 180 | 15.05 ms | 17.22 ms | 18.10 ms |
| Explicit Metal, VSync | 180 | 16.67 ms | 16.76 ms | 16.84 ms |
| Project-default Metal, VSync | 1800 | 16.67 ms | 16.77 ms | 17.02 ms |

These measurements cover wall time through FramePostDraw, including frame scheduling, not isolated GPU execution or display presentation latency. They support steadier pacing in this fixture on this Mac; they do not prove stable 60 FPS in all gameplay. Metal increased the Main._Draw CPU callback from about 2.3 ms to about 6.8 ms, so larger CPU-bound drawing workloads still need attention. The long run's UI median was 0.082 ms, simulation median 0.482 ms, and draw median 6.764 ms.

Evidence: current-native-performance.log, current-native-no-vsync.log, native-metal-performance.log, default-metal-long-performance.log. The final default was also checked with a native building render at normal/2.011/reset zoom: default-metal-art-render.log and default-metal-buildings.png. The image was visually inspected for sprite detail, labels and UI legibility. Headless UI/input/lifecycle checks passed in default-metal-ui.log. A forced OpenGL compatibility startup also exited successfully in compatibility-override-startup.log; automatic fallback on unsupported hardware was not exercised.

## Reproduction and limits

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --camera-render-audit --render-performance --long-performance --native-resolution
```

To explicitly use the compatibility path for diagnosis:

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . --rendering-method gl_compatibility --rendering-driver opengl3
```

Godot documents renderer/driver separation and RenderingDevice fallback in its [renderer overview](https://docs.godotengine.org/en/stable/tutorials/rendering/renderers.html), and the macOS Metal driver setting in [ProjectSettings](https://docs.godotengine.org/en/4.5/classes/class_projectsettings.html). Runtime evidence above is from the installed 4.7.2 .NET engine.

No Intel Mac, other Apple GPU, Windows runtime, clean-machine, or full-match-plus-model performance was established. Existing packaged archives predate this configuration change. Build succeeded with no compiler errors; the known NU1900 vulnerability-metadata warning remains. Visual completeness, balance and platform/Steam release gates remain open.
