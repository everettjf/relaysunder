# Frigate submission batching

Baseline: `cb0198e`, retaining the preceding tank batching. The change groups three bridge faces in the existing face order and combines four recessed-cell line submissions into one. Launch-cell coordinates now use scalar loops and reused points instead of allocating iteration arrays. No unit behavior, shape, color or rotation quantization changed.

Two independent native 3840×2160 expanded-theater runs on Apple M3 Pro used the same 1,800-frame mixed-army/defense/scout fixture, runtime cadence and quiet live audio. No model ran. Mean unit drawing was 4.517 and 4.507 ms versus the previous two runs at 4.681 and 4.675 ms, a repeatable approximately 3.5% reduction. Complete-interval P95 was 20.08 and 19.97 ms; maxima 34.17 and 37.65 ms; intervals above 33 ms were 1 and 9. The second run therefore does not establish uniformly improved pacing. This optimization is retained for repeatable submission-time savings, not as closure of the performance gate.

The native rotation audit passed 360 headings and 240 critical views. The zero-angle screenshot was inspected for the bridge, launch cells, turret and team stripe; screenshots remain local and ignored. No ERROR entries were found in the three logs. Build completed with zero errors; nullable warnings remain. Both pressure processes exited 0. Geometry at arbitrary headings is covered by the audit, but full M3 artwork acceptance and full M4 model-concurrent/long-session/export acceptance remain open.

Evidence: `frigate-batch.log`, `frigate-batch-load.log`, `frigate-batch-repeat.log`. These runs retain the periodic restoration and survivor-count limitations of the preceding dense workload.
