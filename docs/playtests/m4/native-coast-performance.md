# Isolated native coastal match

Source commit: 30f19e2. Apple M3 Pro, Godot 4.7.2 .NET, Metal Forward Mobile, 3840×2160 fullscreen. No concurrent builds, offline simulations or image generation ran during the match. Quiet live audio was enabled. Tempest Coast / Veil / Standard, fortified scripted player versus local rules; no model requests.

Command:

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path . -- --native-match-audit --audit-map=tempest --audit-faction=veil --audit-policy=fortified --capture-dir=/private/tmp/ra7-native-coast-30f19e2
```

Result: computer victory by command-core destruction at 493.87 game seconds, 499.40 wall seconds. The ordinary debrief appeared, audio/inference lifecycle settled, and its replay/restart button created a fresh live world. Process exit was 0.

| Measurement | Observed |
| --- | ---: |
| Collected frame intervals | 29,616 |
| Median | 16.66 ms |
| P95 | 17.08 ms |
| Maximum, all intervals retained | 1,659.64 ms |
| Intervals over 33 ms / 50 ms | 4 / 4 |
| Maximum mobile units, both teams combined | 53 |
| Maximum completed naval units | 4 |
| Sampled resident memory baseline / peak | 439.38 / 515.86 MB |
| Sampled managed memory peak | 22.08 MB |
| Average process CPU usage | 0.735 cores |
| Focused intervals | 29,616 / 29,616 |

The three large intervals (1,610–1,660 ms, around frames 14,399 / 17,993 / 21,587) align with synchronous screenshot capture at game seconds 240 / 300 / 360. Their game update/draw callbacks totaled roughly 10–12 ms, with no generation-0 collection inside those intervals. This strongly points to audit capture overhead; it is not an instrumented capture-duration proof. The fourth interval was 50.20 ms at startup frame 1. No intervals were removed from the reported percentiles or maximum. A final candidate performance run should omit screenshot capture during measurement.

Resident memory later returned to 408.5 MB at the 480-second sample. Sparse samples do not prove absence of leaks and do not measure peak GPU memory. This run meets the plan's 20 ms P95 target for this particular real battle. It is not a 128-unit saturation test, a model-concurrent performance test, a multi-hardware guarantee or an exported-candidate acceptance.

Evidence: `native-coast-30f19e2.log`. Native battle/debrief screenshots remain local under the command's capture directory (ignored by repository policy). The 360-second frame was visually inspected: spaced base, legal coastline port, visible frigate and full-height battle area. Remaining M1–M4 gates stay active.
