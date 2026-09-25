# Planetary terrain and map picker verification

2026-09-23, macOS on Apple M6, Godot 4.7.2 .NET. The committed gameplay captures are in `Assets/Previews`; these two UI captures show how they appear in the actual picker:

- `mire-delta-1280-en.png`: 1280×800, marsh base view and full 13-row list.
- `frost-summit-1920-zh.png`: 1920×1080, Chinese snow-highland base view and full list.

Native `--camera-render-audit --map-picker-render` loaded all 39 800×450 battle screenshots, changed among the three views, checked Scenic/Tactical/Height visibility and height hover, captured the H2 snow and marsh height overlays, confirmed browsing does not change the match until Deploy, and captured 1920×1080 English and Chinese layouts. `--camera-render-audit --expanded-map-render` passed opening, overview, minimap, and camera bounds on all 13 maps. `--terrain-audit` passed plateau occlusion and all nine style captures. `--locale-audit` reported 1012 translated strings and no missing keys. `--tutorial-flow-audit` completed 39 map/faction cases. `--self-test` passed 2675 checks, including both new maps' ramp reachability, resources, symmetry, wetland passability, and save/restore.

The local macOS archive was rebuilt and independently verified: `ARCHIVE_OK` checked checksum, CRC, required files, signature, standalone rule/UI/locale/audio checks and 39 tutorial cases. `tools/verify_map_previews.py` and the asset inventory confirm all 39 images match the committed map/renderer/source-art digests. This is a local test archive, without Developer ID notarization.

Fixed native 1280×800 render workload, 90 alive units, 64 air and 24 ground, 1800 frames, same machine and game settings:

| Revision | Median wall-frame interval | P95 | Mean ordinary process | Mean ordinary draw |
| --- | ---: | ---: | ---: | ---: |
| `1363bf8` before change | 3.72 ms | 4.45 ms | 0.59 ms | 0.90 ms |
| `2045849` terrain/previews | 3.72 ms | 4.47 ms | 0.59 ms | 0.90 ms |

P95 changed by +0.02 ms (+0.45%), within the plan's provisional 5% budget for this fixed workload. These are wall-frame samples affected by scheduling and GPU presentation. The separate Mire Delta battle workload below establishes a local P95 for that scene; texture-memory change, other hardware, a 20–30 second human-played firefight, and a timed blind terrain-recognition playtest remain open. An earlier no-display release sweep passed 15/18 gates before the archive was rebuilt; the remaining failures were missing Pillow in system Python, the then-stale archive, and the scripted-player balance target (Relaxed median 1157 s versus 420–780 s). The current archive and sprite verifier pass independently. After reducing the diagnostic player's overinvestment in raiders, the full [39-match Mac suite](../suite/20260923-230425/report.md) passes all of its thresholds (Relaxed median 601 s); this changes only the automated player's strategy and does not certify human balance.

## Map and wetland follow-up

The map picker and battle before/after pairs were captured at 1280×800 for Glacier Strait and Mesa Shelf, using the same native fixtures and map indexes. The picker pairs are `glacier-before-1280.png` / `glacier-after-1280.png` and `mesa-before-1280.png` / `mesa-after-1280.png`; the corresponding battle overview pairs are `glacier-battle-before.png` / `glacier-battle-after.png` and `mesa-battle-before.png` / `mesa-battle-after.png`. The battle captures retain fog of war and initial-unit state; they establish renderer and UI changes, not a route-choice comparison from a human match. In an informal view of three unnamed terrain images, the player said they all looked acceptable and interesting. Because the response did not identify each terrain or use a timed trial, the formal blind-recognition criterion remains unmeasured.

A separate 1280×800 native workload on Apple M6/Godot 4.7.2 ran 1800 frames and 30.5 simulated seconds with 94 mobile units initially (64 airborne, 30 ground), two bases, full terrain visibility and active advance orders. A diagnostic 75 ms stall verifies that wall-frame timing includes work outside `_Process`; it is excluded from ordinary-frame summaries. Wetland polygons for Mire Delta had 97 merged runs. Batching their triangles into one canvas submission retained the visual cover and brought the fixed Mire Delta P95 from 6.30 ms to 5.69 ms, with 480 frames containing shots and at least 91 mobile units throughout. The hidden-wetland diagnostic measured 5.45 ms under the same load. These are sequential runs, so the 0.24 ms gap from the diagnostic is an estimate, not isolated GPU time.

| Native terrain workload | P95 wall frame | Mean ordinary draw submission |
| --- | ---: | ---: |
| Mire Delta, original per-run wetland drawing | 6.30 ms | 2.34 ms |
| Mire Delta, batched wetland drawing | 5.69 ms | 1.91 ms |
| Mire Delta, wetland layer hidden (diagnostic) | 5.45 ms | 1.87 ms |
| Frost Summit, snow highland | 5.83 ms | 1.93 ms |
| Iron Corridor, grass/rock reference | 5.38 ms | 1.80 ms |

The native picker audit loaded every scenic view and measured the synchronous UI/texture selection call: 13 map switches had a 4.00 ms median and 5.18 ms maximum; 39 view selections had a 3.54 ms median and 4.22 ms maximum. A repeat after the final diagnostic change measured 4.41/4.93 ms for map median/maximum and 3.92/4.40 ms for view median/maximum. These calls exclude display presentation latency. The 39 PNGs have updated source digests and inventory entries.


## Continuous battle video and preview memory

[30-second Mire Delta battle video](mire-delta-battle-30s.mp4) shows the native 1600×1000 game viewport, two scripted armies moving across the shallow wetlands, and sustained fire around the central relay. It is a real game-rendered capture, not a promotional animation or a human-operated match. Godot recorded 1967 frames at 60 FPS from `--camera-render-audit --render-performance --terrain-performance-map=11 --long-performance`; frames 165–1964 were sampled every sixth frame and encoded as 300 H.264 frames at 10 FPS. The source run had 480 simulation frames containing shots and at least 91 of 94 initial mobile units throughout. Film recording changes frame timing, so the P95 figures above come from separate nonrecording runs. The video should be reviewed alongside the same-camera stills above.

The initial picker used Godot's default resource cache, retaining imported textures as the reviewer cycled through maps. A native 1280×800 audit that displayed all 39 scenic views without screenshots measured renderer video memory rising from 385.00 to 444.92 MB (+59.92 MB, +15.6%), above the plan's provisional 10% budget. The picker now loads each view outside the resource cache, disposes the previous texture on switching, and releases the last one when the picker closes. It keeps the original lossless preview imports; the final Mire Delta preview crop is pixel-identical to the pre-optimization capture (mean absolute RGB difference 0).

The same audit on the final picker measured 387.25 MB before switching, 387.25 MB peak while cycling all 39 views, and 389.39 MB after closing (+2.14 MB, +0.55% relative to the starting total). A repeat produced the same renderer values. The final full picker audit passed all 13 maps, mode changes, confirm/cancel and 1920×1080 layouts; synchronous map-switch median/maximum were 4.02/5.00 ms and view-switch median/maximum were 3.51/4.09 ms. The renderer's texture-only counter became invalid on some frames, so this is a **total renderer video-memory** result, not an exact texture-only measurement. The code-level lifetime bound is one active 800×450 preview texture. Cross-platform memory and frame pacing, direct reliable texture-only memory, human-operated battle footage and a timed blind terrain-recognition test remain open.

The Mac texture-only counter was checked again at the current source revision through both `RenderingServer.GetRenderingInfo(TextureMemUsed)` and `Performance.GetMonitor(RenderTextureMemUsed)`. Two independent 39-view native runs gave the same baseline 40.47 MB, highest valid sample 44.24 MB, and 11 invalid samples in both APIs. The first invalid reading was `1.8446744073708227E+19` bytes (near 2^64), followed by similarly wrapped values as views changed; the final texture reading was also invalid. These APIs expose the same underflow here, so even the 44.24 MB valid peak is **not** a certified peak for the full sweep. In those same runs, total renderer video memory started and peaked at 387.25 MB, was 387.05 MB at the last view, and measured 389.39 MB after closing. Imported previews have no mipmaps and are 800×450; the picker releases the previous image on each switch. Direct texture-only accounting remains an engine/driver measurement limitation, while the total-memory result and bounded resource lifetime support the Mac budget review.

## Snow highland route choice in natural matches

`./run --headless -- --terrain-route-audit` runs two 360-second scripted-player versus local-rule-opponent matches on the shipped Frost Summit map, once per player faction. For each faction it repeats the same match after clearing only the diagnostic copy's elevation and ramp arrays; rock, water, ore, starting resources, command policy and opponent AI remain the same. The audit fails if the authored ground route no longer uses a ramp or differs from the flat route, or if natural matches no longer cross a height boundary, fire from H2 and detour around the plateau. [The exact output](frost-route-audit.log) records both variants.

| Player faction | Authored/flat direct path | Authored ramp steps | Height crossings in natural match | Ground shots fired from H2 | Units crossing x=24 north/south of plateau (authored/flat) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Bastion | 30 / 24 cells | 4 | 251 | 125 | 11 / 0 |
| Veil | 30 / 24 cells | 4 | 270 | 32 | 13 / 0 |

These are game-simulation matches with ordinary economy and AI orders, not a human player's chosen route. The direct path and natural-match observations together show that the snow plateau is playable and changes movement and combat position rather than merely drawing a raised shape. The flat copy is an audit-only counterfactual; shipped map data, saves and replays keep the authored height.

The expanded `--replay-benchmark` passed six 90-second record/replay/hash matches, including Mesa Shelf (map 10), Mire Delta (11) and Frost Summit (12). Each new terrain map recorded 47 external orders and 90 world-hash samples; playback reproduced every hash, while deliberately dropping the first recorded order diverged at tick 60 as expected. This verifies the authored map route state survives the replay path, complementing the save/restore height assertions in `PlateauAuthoringTests`.

## Preview cell-to-rules audit

The picker now reads the same preview terrain fact for its height overlay and hover label. Wetland hover explicitly says that the shallow ground is walkable, separating it from deep water. `PreviewTerrainTests` checks every cell of all 13 shipped maps against a fresh simulation for land passability, elevation, ramps, rock and deep water, plus the authored wetland layer. It also checks that the tactical preview's pixel-to-cell mapping points ore, both bases and the relay at their actual match cells. The full self-test passed `TESTS_OK 2675`, and the native 13-map picker pass reported `MAP_PICKER_OK` with a 4.79 ms maximum synchronous map switch. Chinese localization reported `LOCALE_AUDIT_OK` with 1012 translated strings. This is a structural/UI correspondence check; timed human interpretation of the terrain is still open.

The same audit found that H3 vision was calculated to reach the seventh cardinal cell, but a fixed six-cell scan stopped short. The scan now follows its calculated radius, with a regression check for that outer cell. The six-map 90-second replay benchmark still passed `REPLAY_BENCHMARK_OK` after the correction.

## Current Mac terrain pacing

The current game code (`de9255a`) was also measured in the native 1280×800 window with the same 1800-frame, 30.5-simulated-second two-army fixture on all four plan samples, plus Frost Summit. [The captured workload and frame lines](mac-current-performance.log) include focus, refresh and shot counts. The window was unfocused for all five runs, VSync was enabled at 60 Hz, and the benchmark had no model calls. P95 is a wall-frame interval, not isolated GPU time or a measured 60 Hz presentation guarantee.

| Map | Shot frames | Mobile units remaining at minimum | P95 wall frame |
| --- | ---: | ---: | ---: |
| Split Basin grassland | 1035 | 80 / 94 | 6.49 ms |
| Glacier Strait snow coast | 0 | 94 / 94 | 6.48 ms |
| Mesa Shelf walkable highland | 388 | 92 / 94 | 5.50 ms |
| Mire Delta wetland | 480 | 91 / 94 | 5.51 ms |
| Frost Summit snow highland | 291 | 93 / 94 | 5.96 ms |

Glacier Strait's fixture units moved but did not fire, so its row is a terrain/navigation load rather than a firefight. All five runs emitted `CAMERA_RENDER_OK` and had no frames over 33 ms. The rows are different maps with different shot counts; their P95 differences cannot be attributed solely to terrain drawing.

For a Glacier Strait combat check, `--terrain-performance-combat` replaces eight of each side's 32 unarmed Wisps with real Hornet raiders while retaining the 94-unit spawn layout. A native 1800-frame run produced 100 frames with shots, P95 wall-frame time 6.43 ms, and no frame over 33 ms; [the audit excerpt](mac-glacier-combat.log) records the focus and workload. This is a different fixture from the five-map table, so its P95 is not a before/after improvement claim. The audit keeps one continuous match for the full 30.5 simulated seconds; it does not reset this terrain fixture every 180 frames.

## Three ecosystem battle frames

The native two-army fixture also produced one continuous-match frame for each first-batch ecosystem: [Split Basin grass battle](split-basin-battle-15s.jpg), [Frost Summit snow battle](frost-summit-battle-25s.jpg), and [Mire Delta wetland battle](mire-delta-battle-25s.jpg). Each 1600×1000 capture includes a real base, road and ore, visible terrain boundaries and units in the contested area. Snow and marsh use the diagnostic `--terrain-review-wide` 0.65× battle camera so the base and central fight fit together; the grass map fits at the ordinary camera scale. The respective 30.5-second source matches recorded 1035, 291 and 480 frames containing shots. These are game-rendered scripted fixture battles, not human-controlled matches or separate artwork. The selected frames and the wetland video remain subject to human visual review for whether terrain can be recognized at playing scale.
