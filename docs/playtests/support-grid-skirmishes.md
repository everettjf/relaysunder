# Support-enabled complete skirmish audit

2026-09-09. Current power-grid rules, ordinary starting resources, scripted siege player with optional visible-target support spending versus the production local-rule computer. Three maps, two player factions, three difficulties. No model requests or human input. The player prioritizes visible generators for Veil and visible cores for Bastion; all casts use the normal API and costs. Computer strategy is unchanged.

| Difficulty | Map | Player faction | Seconds | Winner | Support casts player/computer | Generator blackout seconds player/computer |
|---|---|---|---:|---|---|---|
| Relaxed | Ashen Crossing | Bastion | 216 | Player | 1 / 0 | 0.00 / 0.00 |
| Relaxed | Ashen Crossing | Veil | 203 | Player | 1 / 0 | 0.00 / 0.00 |
| Relaxed | Split Basin | Bastion | 204 | Player | 0 / 0 | 0.00 / 0.00 |
| Relaxed | Split Basin | Veil | 194 | Player | 1 / 0 | 0.00 / 1.57 |
| Relaxed | Tidal Reach | Bastion | 203 | Player | 1 / 0 | 0.00 / 0.00 |
| Relaxed | Tidal Reach | Veil | 204 | Player | 1 / 0 | 0.00 / 0.00 |
| Standard | Ashen Crossing | Bastion | 307 | Computer | 0 / 0 | 0.00 / 0.00 |
| Standard | Ashen Crossing | Veil | 262 | Computer | 1 / 0 | 0.00 / 10.00 |
| Standard | Split Basin | Bastion | 279 | Computer | 0 / 0 | 0.00 / 0.00 |
| Standard | Split Basin | Veil | 233 | Computer | 0 / 0 | 0.00 / 0.00 |
| Standard | Tidal Reach | Bastion | 359 | Player | 0 / 0 | 0.00 / 0.00 |
| Standard | Tidal Reach | Veil | 448 | Computer | 0 / 0 | 0.00 / 0.00 |
| Veteran | Ashen Crossing | Bastion | 252 | Player | 0 / 0 | 0.00 / 0.00 |
| Veteran | Ashen Crossing | Veil | 275 | Computer | 1 / 0 | 0.00 / 10.00 |
| Veteran | Split Basin | Bastion | 202 | Computer | 0 / 0 | 0.00 / 0.00 |
| Veteran | Split Basin | Veil | 248 | Computer | 0 / 0 | 0.00 / 0.00 |
| Veteran | Tidal Reach | Bastion | 328 | Player | 1 / 0 | 0.00 / 0.00 |
| Veteran | Tidal Reach | Veil | 382 | Player | 0 / 0 | 0.00 / 0.00 |

All 18/18 matches finished within the 900-second cap. Duration range: 194–448 seconds. Each tick checked nonnegative funds and the reserved population cap. Audit exited successfully.

## Findings and limits

The computer cast no support powers in these matches. Its director requires credits above both a 650 threshold and technology reserve plus 400, but does not reserve support funds against ordinary recruitment. This is a concrete follow-up for strategic AI; do not interpret the successful match endings as proof that all faction mechanics are used well. Support spending must not starve harvester recovery or urgent defense.

Generator blackout occurred in only three matches; most support targets were destroyed, unavailable, or outside a visible generator cluster. The separate blackout-grid regression proves full-duration production slowdown and save/load behavior. These match samples are deterministic scripted cases, not human win rates or evidence of final difficulty balance.

Source additions only instrument the benchmark and add --support-player; shipping simulation behavior is unchanged in this checkpoint. The Mac package from 16:19:59 remains current for gameplay. Raw evidence: support-grid-skirmishes.log.
