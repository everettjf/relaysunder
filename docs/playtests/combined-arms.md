# Economy and combined-arms player audit

Source-only diagnostic policy `--skirmish-benchmark --combined-arms-player`. Build passed with zero warnings/errors; six Standard matches completed by core destruction, process exit 0. Normal funds, actual build/production/order APIs, fog-constrained target checks and per-tick economy/population invariants. No model, extra credits, spawned armies or changed combat values. Current exported package is unchanged.

The policy caps its ground screen, captures the relay with a real rifle squad, builds a second refinery, funds up to four harvesters, then invests in a drone bay, up to twelve Hornets, interceptors against observed air threats, one Atlas against a visible building and up to two frigates where a legal coastal site exists. It defends the base and starts ground assault commands after five minutes. The policy is a diagnostic opponent of the normal computer, not a promoted computer strategy.

| Map / faction | End seconds | Winner | Player missile launches | First Atlas | First 8 live Hornets | First player frigate |
| --- | ---: | --- | ---: | ---: | ---: | ---: |
| Ashen Crossing / Bastion | 348 | Player | 13 | 205.35 | 245.32 | — |
| Ashen Crossing / Veil | 364 | Player | 11 | 208.35 | 278.45 | — |
| Split Basin / Bastion | 333 | Player | 12 | 211.82 | 254.33 | — |
| Split Basin / Veil | 332 | Player | 12 | 211.35 | 254.33 | — |
| Tidal Reach / Bastion | 389 | Player | 17 | 205.35 | 378.53 | 222.32 |
| Tidal Reach / Veil | 317 | Computer | 3 | 267.06 | — | — |

## Findings

Every final run captured the relay at approximately 73 seconds and completed the second refinery at 87.73 seconds. All six produced an Atlas and launched cruise missiles. Five reached eight simultaneously ready, living Hornets; this is a stronger swarm observation than lifetime production totals. Tidal/Bastion produced its first frigate at 222.32 seconds and the opposing computer at 258.36 seconds. Tidal/Veil lost at 317 seconds without a completed player shipyard, but the opponent fielded a frigate. Do not claim successful player navy in both coastal cases.

The initial policy misplaced the opening refinery near the core instead of the nearest explored live ore. Ashen income was only 1,120 credits per player by defeat. The corrected policy uses ore-centered legal placement, consistent with the existing baseline policy. The initial log is retained separately and is not the final evidence.

These results contradict interpreting the earlier baseline/defensive absence of Atlas as proof that normal economics cannot support advanced units. Expansion plus restrained ground spending does fund advanced forces before the match ends. They still do not establish the intended 12–18-minute pacing or human playability: final matches last 317–389 seconds and the diagnostic player wins five of six.

Next computer review should inspect expansion and air-pressure responses. In particular, current ComputerTick has a global two-harvester target even after ExpandComputer creates a new refinery, whereas this player can field four. This is a candidate strategic limitation, not yet proof that increasing computer miners improves balance. Any change should retain real spending, reachable known ore, survival reserves and population limits, and be compared against both rush and expansion policies.

Evidence: `combined-arms.log`, `combined-arms-results.json`, `combined-arms-build.log`; rejected opening-policy evidence: `combined-arms-initial.log`. New milestones are observational and enabled only for this diagnostic policy. No broad release gate is closed by this headless experiment.
