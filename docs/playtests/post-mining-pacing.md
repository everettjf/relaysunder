# Post-mining full-match and difficulty review

The current 771-check packaged gameplay was exercised with ordinary resources, normal vision and the existing fortified-combined-arms diagnostic player. All six Standard cases retain the preceding winners and durations. Mining fixes do not change these short cases; isolated recovery evidence should not be interpreted as a pacing improvement.

## Difficulty comparison

| Difficulty | Player wins / 6 | Seconds (min–max) | Median seconds |
| --- | ---: | ---: | ---: |
| Relaxed | 4 | 413–558 | 478.5 |
| Standard | 0 | 276–374 | 287 |
| Veteran | 0 | 224–355 | 310.5 |

All 18 end by core destruction within 900 simulated seconds. This validates these scripted cases, not a guarantee against every stalemate. Veteran is not uniformly faster than Standard; build orders and combat composition affect duration.

## Construction-decision confound

The baseline repeatedly rebuilds defensive towers inside observed enemy firing sectors, losing many during construction. A diagnostic-only `--threat-aware-player` flag filters proposed sites against visible armed enemies capable of hitting ground, their range plus one tile, and line of fire (Atlas ignores intervening rocks). The player uses the same paid build/order APIs and gets no hidden enemy knowledge or extra credits. If there is no safe site, it releases the building reserve so recruitment can continue. The default diagnostic policy and actual player/opponent gameplay are unchanged.

| Map | Faction | Baseline seconds / winner | Threat-aware seconds / winner | Unfinished structures lost, before → after |
| --- | --- | --- | --- | ---: |
| Ashen Crossing | Bastion | 297 / Computer | 419 / Computer | 10 → 0 |
| Ashen Crossing | Veil | 276 / Computer | 275 / Computer | 10 → 0 |
| Split Basin | Bastion | 297 / Computer | 419 / Computer | 10 → 0 |
| Split Basin | Veil | 276 / Computer | 275 / Computer | 10 → 0 |
| Tidal Reach | Bastion | 277 / Computer | 406 / Player | 10 → 0 |
| Tidal Reach | Veil | 374 / Computer | 437 / Player | 10 → 0 |

The construction-only decision change wins both coastal cases and extends some land cases; it does not resolve all defeats. This materially limits using the baseline’s six losses to justify broad computer nerfs. Next balance work should use the stronger policy alongside real input-driven play, and inspect land-map defenses and faction matchups. No gameplay numbers were changed and no new distribution was exported for this diagnostic-only review.

Evidence: post-mining-matches.log, post-mining-difficulties.log, threat-aware-player-matches.log and their result JSON. This is headless rules evidence; it does not close native performance, human play, hybrid AI, art/audio or release acceptance.
