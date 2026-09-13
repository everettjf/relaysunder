# Budget-capped counter engagements

Added `--counter-benchmark` to measure actual simulated combat rather than infer outcomes from damage tables. Each side has a 1320-credit cap, rounded down to whole units; actual expenditures are reported. Both sides use the same faction, separately Bastion and Veil, and each matchup swaps starting sides. Basic units receive direct nearest-visible-target orders every three seconds; no model, production or opponent economy. The existing compact map has rocks cleared and cores moved away from the engagement; this is an isolated encounter, not a complete authored-map battle.

All 16 cases completed in under 14 simulated seconds:

| Encounter | Actual expenditure | Result across all four variants |
| --- | --- | --- |
| 18 infantry / 11 rockets | 1260 / 1320 | Infantry win, 16–17 survivors |
| 11 rockets / 6 tanks | 1320 / 1320 | Rockets win, 3–5 survivors |
| 6 tanks / 18 infantry | 1320 / 1260 | Tanks win, 5–6 survivors |
| 4 interceptors / 8 drones | 1120 / 1200 | Interceptors win, 4 survivors without damage |

This supports the existing basic counter relationships without a balance-value change. The air outcome is expected because Hornets cannot fire at air. Equal caps are not equal spend or equal production time. It does not prove mass-drone balance against mixed forces, defensive investment balance, terrain, tactical AI, micro, faction asymmetry or human enjoyment. Winner assertions are intentionally absent: the benchmark reports changes for review instead of forcing a desired outcome.

Build zero errors; benchmark exited 0. Evidence: `counter-engagements.log`. The last exported app predates this diagnostic-only addition.
