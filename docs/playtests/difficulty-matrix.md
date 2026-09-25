# Full difficulty skirmish matrix

Build passed with zero warnings/errors. `--skirmish-benchmark --all-difficulties` ran all three difficulties × three maps × two player factions. All 18 games ended through the simulation before the 900-second limit; process exit 0. Normal starting funds, real construction/recruitment costs, rules-only computer, scripted player. No live model or human input. Raw evidence: `difficulty-matrix-skirmishes.log`.

| Difficulty | Map | Player faction | Seconds | Winner |
| --- | --- | --- | ---: | --- |
| Relaxed | Ashen Crossing | Bastion | 217 | Player |
| Relaxed | Ashen Crossing | Veil | 209 | Player |
| Relaxed | Split Basin | Bastion | 205 | Player |
| Relaxed | Split Basin | Veil | 196 | Player |
| Relaxed | Tidal Reach | Bastion | 203 | Player |
| Relaxed | Tidal Reach | Veil | 206 | Player |
| Standard | Ashen Crossing | Bastion | 350 | Computer |
| Standard | Ashen Crossing | Veil | 273 | Computer |
| Standard | Split Basin | Bastion | 228 | Computer |
| Standard | Split Basin | Veil | 231 | Computer |
| Standard | Tidal Reach | Bastion | 261 | Player |
| Standard | Tidal Reach | Veil | 310 | Computer |
| Veteran | Ashen Crossing | Bastion | 255 | Player |
| Veteran | Ashen Crossing | Veil | 346 | Computer |
| Veteran | Split Basin | Bastion | 234 | Computer |
| Veteran | Split Basin | Veil | 450 | Computer |
| Veteran | Tidal Reach | Bastion | 243 | Computer |
| Veteran | Tidal Reach | Veil | 366 | Computer |

The scripted player wins 6/6 Relaxed, 1/6 Standard and 1/6 Veteran. These are outcomes for one fixed build/order policy, not estimates of human win rates. The Veteran Ashen/Bastion result reverses the Standard result; faster production alone does not guarantee a stronger matchup. The same Standard results reproduce the prior 64-cap matrix.

Matches last 196–450 seconds, below the planned 12–18-minute pacing. No Atlas was produced in any of these runs; Tidebreakers appear in only three runs. Drone/air presence does not establish substantial swarms or late combined-arms play. The scripted player does not procure naval units, use support powers or expand via relay, so this matrix cannot certify those pathways or explain all short-game causes.

Next balance work should improve player-policy coverage of defense/expansion and late-game investment, then inspect actual economy and engagements before tuning damage, income or attack timings. No combat values were changed based on these results. Default benchmark remains six Standard games; the new flag broadens coverage without changing the game. This evidence does not close human playability, late-game balance or native-platform release gates.
