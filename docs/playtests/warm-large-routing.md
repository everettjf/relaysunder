# Warm candidate large-map routing

Packaged application source b4b360d. Ran the existing routing benchmark with 64 tanks, 24 additional buildings per team, hostile buildings placed in the player sector, and 1,800 ticks per map. All eight expanded maps completed with ROUTING_BENCHMARK_OK and process exit 0.

Command: `"dist/Signal Front.app/Contents/MacOS/RA7 · Signal Front" --headless -- --routing-benchmark --routing-units=64 --routing-buildings=24 --routing-hostile-buildings --routing-ticks=1800`.

| Map | Combined tick P95 ms | Maximum ms | Furthest travel, tiles |
|---|---:|---:|---:|
| Frontier Expanse | 1.934 | 11.219 | 59.01 |
| Iron Corridor | 1.621 | 2.264 | 57.57 |
| Tempest Coast | 1.756 | 2.598 | 55.02 |
| Glacier Strait | 1.834 | 2.769 | 54.44 |
| Canyon Pass | 1.567 | 2.284 | 56.92 |
| Bitumen Flats | 1.820 | 2.385 | 56.98 |
| Ashfall Atoll | 1.758 | 2.640 | 53.74 |
| Mesa Shelf | 1.729 | 2.323 | 56.88 |

The benchmark checks initial route walkability, adjacent steps and arrival near the requested goal, then repeatedly orders the army over 60 simulated seconds per map. Each map issued 576 repeat orders after its cold setup. It is a synthetic CPU simulation workload, with no rendering, model inference or opponent policy, and does not prove that every unit reaches every later destination or that natural crowds never stall. Hostile structures exercise a stressful layout but this run does not isolate target acquisition cost.

The measured tick durations do not suggest a new optimization is needed for this bounded workload. Raw evidence is `warm-large-routing.log`; the native dense-render result is recorded separately and must not be combined into an inferred frame rate.
