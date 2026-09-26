# Production exits and mining routes — 2026-09-26

[Watch the silent native recording](production-route-2026-09-26.mp4).

Added `--camera-render-audit --production-route-video`. It prepares powered infrastructure on existing map terrain, then submits paid tank recruitment, factory rally and mining commands through `BattleCommands`. Every recorded frame advances one normal 1/30-second simulation tick. Production times, mining batches, cargo and movement are not accelerated or injected. Rendering is checked against the world hash every frame; the sidebar updates with the actual world.

| Map / faction | Simulated duration | Tanks produced and leaving exit | Ore deliveries | Ore extracted / earned | Tank displacement from exit |
| --- | ---: | ---: | ---: | ---: | --- |
| 13 / Bastion | 30 s | 2 | 2 | 400 / 320 | 5.71 / 3.29 cells |
| 20 / Veil | 30 s | 2 | 2 | 400 / 320 | 5.72 / 3.26 cells |
| 21 / Resonance | 30 s | 2 | 2 | 400 / 320 | 5.71 / 3.29 cells |

The resulting 2776-frame H.264 movie is 1600×1000, 30 FPS, 92.533 seconds including setup/transitions, without audio. Independent AVURLAsset decoding confirmed the dimensions, duration and frame rate and extracted frames at 10/25/40/55/70/85 seconds. The 25/55/85-second frames were visually inspected: three faction factories and mobile bodies are visible; queues, credits, power, cargo trips and scene labels refresh. The second tank is still travelling toward its rally when the 30-second segment ends; the check requires exit clearance and displacement, not both tanks reaching the final rally.

Infrastructure, initial miner and the nearby ore deposit are prepared by the diagnostic. Their locations do not pass player construction placement, and some fixture buildings overlap road surfaces. This is production-exit/mining evidence, not an approved natural base layout, a whole match or comprehensive alley visual review. One faction is paired with each map; this is three scenarios, not the nine-map/faction cross product. Normal gameplay is unchanged from v4; this diagnostics switch is newer than that package.

Fresh world-atlas diagnostics separately passed 33 pedestrian map checks and 31 roadside map checks. Pedestrian checks verify footprint perimeter connectivity and one real infantry traversal per map; roadside checks verify actual entry for added offices and half-cell road-clearance samples. The atlas also passed snapshot/replay and development checks for 2/4/6 participants. These rule checks do not certify physical input or every rendered gap.

Build passed with zero errors and two NU1900 vulnerability-feed warnings. Native recording and final atlas audit exited 0 without engine errors. The first sandbox atlas run completed its checks but could not write application logs; the full run was repeated outside that restriction. Sandboxed video encoding failed at initialization, leaving an empty output; that output was retained under `.build-cache/`, and encoding outside the restriction succeeded. Logs, exact video hash and byte count are in [the data record](production-route-2026-09-26.json).

Reproduction:

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . --write-movie .build-cache/production.avi --fixed-fps 30 --disable-vsync -- --camera-render-audit --production-route-video
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . res://Scripts/Diagnostics/DiagnosticHost.tscn -- --world-atlas-audit
```

This advances W0 continuous production/movement evidence. It does not complete three-camera coverage, every unit’s route, foreground performance, listening, user visual acceptance or the full plan.
