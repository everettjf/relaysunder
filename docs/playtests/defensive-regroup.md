# Defensive regroup regression

The opt-in defensive benchmark now admits completed Player hold missions (Player objective complete or its own regroup reason) to the normal offensive staging group. This applies only to the defensive policy; baseline policy and gameplay rules are unchanged. The existing six-unit, 60%-health, near-core staging requirements remain in effect.

Build passed with zero warnings/errors. All six Standard scenarios completed before the 900-second limit, process exit 0. Raw evidence: `defensive-regroup-skirmishes.log`.

| Map | Player faction | Seconds | Winner |
| --- | --- | ---: | --- |
| Ashen Crossing | Bastion | 795 | Player |
| Ashen Crossing | Veil | 450 | Computer |
| Split Basin | Bastion | 307 | Computer |
| Split Basin | Veil | 277 | Computer |
| Tidal Reach | Bastion | 316 | Player |
| Tidal Reach | Veil | 401 | Player |

The previously unresolved Ashen/Bastion case now ends at 795 seconds (13:15), with a player victory. Tidal match outcomes also change. This supports the diagnosed staging-policy gap; no forced winner, free funds, timer victory or weakened opponent was introduced. It does not establish that every economic stalemate is resolvable.

Three player and three computer wins are not a human balance estimate. Five matches still last under eight minutes, and no Atlas appears. Only Tidal/Veil produces frigates (two, computer side). Next work remains expansion/late-tech player-policy coverage and native complete-match validation. One scenario reaching the target duration does not satisfy the 12–18-minute overall pacing goal or the release objective.
