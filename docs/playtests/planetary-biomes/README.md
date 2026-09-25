# Coast and volcanic battlefield sample

The map picker previously showed Tempest Coast as an almost uniform green plain and Ashfall Atoll as a dark island with little volcanic character. This sample changes the **same live battlefield renderer used in play**: the two authored northern ocean fronts now have a smooth dry-land shore transition, and Ashfall's central island has cooled cinder patches and thin basalt seams. The latter are visual marks, not damaging lava or obstacles. Water, land, roads, elevation, pathing, save identity and replay rules are unchanged. Ashfall now opens its picker on the center view, while BASE remains one click away.

| Map | Before | Current live-render preview |
| --- | --- | --- |
| Tempest Coast | [old center](coast-before.png) | [coast center](../../../Assets/Previews/map-05-center.png) |
| Ashfall Atoll | [old center](volcano-before.png) | [volcanic center](../../../Assets/Previews/map-09-center.png) |

Both before/after pairs use the same map and scenic camera anchor. Nine affected scenic PNGs (all views for Tidal Reach, Tempest Coast and Ashfall Atoll) were regenerated; unchanged map images were retained. `python3 tools/verify_asset_inventory.py --release` checks source hashes and the 39-view manifest. `./run -- --generate-map-previews` now reimports changed PNGs after capture. This matters: before the second import, the source PNG hash had changed but the native picker still showed Godot's old imported texture; after reimport the native picker displayed the cinder details. The preview verifier detects this local stale-import condition.

Matched native Mac 1280×800, 1800-frame dual-army samples used `--camera-render-audit --render-performance --terrain-review-wide --terrain-performance-combat --long-performance --terrain-performance-map=<5|9>` with and without `--legacy-planetary-biomes`. The same map workloads produced 566 coast shot frames and 30 volcanic shot frames in each pair. Results:

| Map | Frame interval P95 before → after | Draw callback P95 before → after |
| --- | ---: | ---: |
| Tempest Coast | 6.88 → 6.91 ms (+0.4%) | 2.250 → 2.278 ms |
| Ashfall Atoll | 6.89 → 7.00 ms (+1.6%) | 2.146 → 2.171 ms |

Raw results: [coast baseline](coast-before.log), [coast update](coast-after.log), [volcanic baseline](volcano-before.log), [volcanic update](volcano-after.log). All four runs reported `focusedSamples=0/1800`, so these are fixed-workload same-host comparisons, not focused-window or physical input acceptance. The native terrain occlusion/height render audit and all-13-map picker audit passed; the latter displayed the current imported center art after the cache refresh. Human recognition, normal-play footage and sustained focused-window performance remain open in the [experience plan](../../ORBIRAZE_EXPERIENCE_PLAN.md).
