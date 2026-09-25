# Current native combined-arms performance

2026-09-09, Apple M3 Pro, Metal Mobile renderer. Current source after Sentinel artwork/picking and relay label changes. Command: Godot `--camera-render-audit --render-performance --full-armies --long-performance --native-resolution --autonomous-scouts`.

The process exited 0. Window 3840×2160, rendered content 3456×2160. Initial fixture: 80 air, 32 ground, 16 sea units, 12 buildings, 120 water tiles; 1,800 measured frames with fixture restoration every 180 frames. Minimum surviving mobile count 95. No model calls. Scout routes were active in all 1,800 frames, with maximum two waypoints after route smoothing.

| Measurement | Median ms | P95 ms | Maximum ms |
| --- | ---: | ---: | ---: |
| Whole frame | 17.10 | 19.56 | 24.24 |
| Main drawing submission | 9.158 | 9.774 | 11.739 |
| Simulation | 1.762 | 3.977 | — |
| UI update | 0.133 | 0.165 | — |

Mean drawing phases: water 0.922 ms, units 5.100 ms, effects/fog 0.844 ms, labels 0.583 ms. Whole-frame timing includes scheduling; submission timing excludes GPU work and child UI drawing. No concurrent agent build or other CPU tool workload ran during measurement.

The earlier pre-smoothing backoff run recorded frame median/P95 16.65/18.08 ms and simulation 1.748/3.882 ms. The current single sample is slower, with costs increasing across drawing phases, not isolated to labels. Changed routes also changed casualty counts (previous minimum 92). These runs do not establish a causal regression from the new tower or label work. Stable 60 FPS is not demonstrated.

Coverage correction: `FullArmyFixture` contains power plants, factories, drone bays, shipyards and bases, but no Sentinel towers. It cannot establish dense Sentinel drawing performance. Further work should separately measure defense-heavy scenes before optimizing their geometry, and preserve natural full-match validation as a separate gate. Native Windows, Intel Mac and live-model performance remain unverified.

Evidence: `sentinel-armies-performance.log`. Base, zoom and reset render captures passed; this turn did not change game code or distribution archives.
