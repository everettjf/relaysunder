# Continuous combat review video — 2026-09-26

[Watch the silent recording](sustained-combat-2026-09-26.mp4).

The native Godot movie writer recorded maps 13, 20 and 21, each with 30 seconds of fixed-step simulation. Two owners field all three factions’ tanks, infantry and rocket infantry in prepared waves. Movement and firing use actual commands and simulation; no injected shot or destruction effects. This is a diagnostic scenario, not a naturally played match.

The final H.264 MP4 is 1600 × 1000 at 30 FPS, 2776 frames / 92.533 seconds including startup and map transitions. It has no audio track. SHA-256 and exact byte count are in [the machine-readable record](combat-video-2026-09-26.json).

| Map | Observed shots | Unit losses | Shots in successive 10-second windows |
| --- | ---: | ---: | --- |
| 13 | 322 | 42 | 96 / 106 / 120 |
| 20 | 335 | 40 | 101 / 109 / 125 |
| 21 | 335 | 40 | 101 / 109 / 125 |

Native diagnostics passed firing coverage, casualties, particle budgets and render-read-only world hash checks. The first recording exposed stale sidebar data; the video diagnostic now refreshes economy and map/time text each frame, and the entire recording was repeated. Final frames decoded at 10, 25, 40, 55, 70 and 85 seconds; visual inspection at 10, 40 and 85 seconds confirmed upright scenes, refreshed map labels and unit counts. This does not certify every frame’s readability. Large plain terrain regions and repeated office silhouettes remain visible targets for further art work.

The AVI could not be imported directly by AVAssetExportSession. A temporary RIFF/MJPEG decoder used ImageIO and AVAssetWriter to transcode all 2776 frames; AVURLAsset then independently verified duration, dimensions and rate and extracted the review frames. Temporary scripts and logs remain in `.build-cache/`.

Reproduce with a diagnostics-enabled source build:

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . --write-movie .build-cache/combat.avi --fixed-fps 30 --disable-vsync -- --camera-render-audit --sustained-combat-video
```

The new switch changes diagnostics only and is not present in the previously delivered v4 app. Normal gameplay and visual assets remain those of v4. Current desktop session was locked; the movie writer’s fixed-frame timings are not foreground FPS measurements. This evidence does not complete physical mouse/trackpad input, audio listening, production/movement recordings, three cameras per sample, full-roster combat, user visual review or the complete quality plan.
