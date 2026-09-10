# Scout and siege normal-economy coverage

The opt-in siege player now plans a drone bay from 150 seconds after factory/second-harvester establishment, reserves its construction cost, and prioritizes one living/queued Wisp. First/replacement spotters can use missile savings while essential construction money remains reserved. All units use real production costs, timers and population limits. Baseline and defensive-only policy behavior are unchanged.

Build passed with zero warnings/errors. Six Standard games ended normally, benchmark exit 0. Raw evidence: `scout-siege-economy-skirmishes.log`.

| Map | Player faction | Seconds | Winner | Player Wisps produced | Player Atlas produced | Player missile launches |
| --- | --- | ---: | --- | ---: | ---: | ---: |
| Ashen Crossing | Bastion | 350 | Computer | 3 | 1 | 5 |
| Ashen Crossing | Veil | 244 | Computer | 2 | 1 | 3 |
| Split Basin | Bastion | 240 | Computer | 2 | 0 | 0 |
| Split Basin | Veil | 341 | Computer | 1 | 1 | 9 |
| Tidal Reach | Bastion | 511 | Computer | 8 | 1 | 17 |
| Tidal Reach | Veil | 512 | Player | 1 | 2 | 22 |

All six now exercise actual player scout procurement, with five exercising scout and Atlas production plus missile launches in the same game. No shot-by-shot visibility attribution was collected, so the numbers do not prove that Wisp vision caused every missile launch. Only one player victory; this scripted investment policy is not validated balance advice.

Tidal/Bastion produces eight Wisps over 511 seconds despite a one-live/queued-scout target, indicating repeated replacement losses. Current patrol destinations are selected from public-sector visibility, without explicit known-AA route screening. This makes threat-aware reconnaissance the next concrete behavior to inspect; the aggregate count alone does not identify each death cause. Computer missile production remains absent. Native input/visual play and overall release validation remain open. No game economy/combat values changed in this pass.
