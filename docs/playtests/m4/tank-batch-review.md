# Tank face submission batching

Measured against the expanded-theater workload introduced at `a21a013`, using the uncommitted tank batching change subsequently committed with this report. No simulation or workload rules changed. Both runs completed independently on Apple M3 Pro at native 3840×2160, with normal runtime cadence, autonomous scouts, dense defenses and quiet live audio. No model inference ran.

The renderer groups projected solid pod, armor and turret faces into separate triangle submissions. Reused exact-sized arrays avoid per-frame batch allocation. Panel highlights, seams and cooling lines use grouped line submissions. Heading remains continuous; hull triangulation, team rails and muzzle transform are unchanged. Wall outlines now follow their face group, so this is not claimed pixel-identical.

| Measurement | Baseline | First batch run | Repeat |
| --- | --- | --- | --- |
| Mean unit drawing, ms | 5.957 | 4.681 | 4.675 |
| Complete interval P95, ms | 22.56 | 20.10 | 20.22 |
| Complete interval maximum, ms | 43.02 | 34.14 | 36.29 |
| Intervals above 33 ms | 8 | 1 | 3 |
| Active scout routing frames / 1800 | 1798 | 1791 | 1793 |

The repeated ~21.5% reduction in unit submission time supports retaining this optimization. Both complete-interval P95 measurements still exceed the 20 ms target; M4 performance acceptance remains open. Periodic world restores and real casualties mean these are not sustained 128-survivor measurements. No result certifies model concurrency, a long session, or the final exported package.

The native rotation audit completed 360 headings and 240 critical views with no engine errors in its log. The diagonal screenshot was inspected for armor layers, team markers and continuous directional appearance; local PNGs remain outside Git. Existing art inconsistencies in other roles are not closed by this change.

Evidence: `tank-batch-performance.log`, `tank-batch-performance-repeat.log`, `tank-batch-rotation.log`. Build completed with zero errors and eight existing nullable warnings. The repeat process exited with code 0.
