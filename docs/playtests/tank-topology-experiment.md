# Rejected tank hull topology cache experiment

September 9, 2026. Investigated five per-frame Geometry2D triangulations in DrawBattleTank. Candidate retained triangle indices keyed by exact normalized heading, bounded to 64 entries, while still updating positions/colors every draw. It did not quantize headings or lower rendering resolution.

Same 1,800-sample 3840 x 2160 dense-defense workload as current-ui-complete-performance.log: 128 initial mobile units, 36 buildings, 16 Sentinels, repeated workload, no inference. Candidate frame median/P95/max: 17.87/21.37/35.27 ms versus baseline 17.01/20.17/28.42 ms. Candidate unit drawing mean 5.301 ms versus 5.014 ms; water and other phases also increased. A focus transition was logged with focus-pause disabled. This sequential single-machine result does not establish a causal regression, but provides no evidence of a worthwhile improvement.

RGB comparison of the fixed initial native frames found zero differing pixels across 3840 x 2160. This validates that view only, not every possible heading or geometry degeneracy.

The cache was removed and the original triangulation path restored. Rebuild passed (tank-topology-revert-build.log). No game package was replaced. Retained raw evidence: tank-topology-performance.log; baseline: current-ui-complete-performance.log. Future work should measure drawing cost by unit type before retaining extra cache complexity. The stable-60-FPS release gate remains open.
