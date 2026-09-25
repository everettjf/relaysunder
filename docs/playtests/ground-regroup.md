# Computer ground reserve regrouping

The current smoothed-scout siege matrix exposed another unfinished Ashen/Bastion game at 900 seconds (`smoothed-scout-siege-skirmishes.log`). Inspection showed healthy computer reserves dispersed into small groups. Standing orders previously only launched a squad already within four tiles; there was no convergence step.

If at least four eligible reserves exist but no local squad forms, the computer now routes distant reserves toward the eligible teammate closest to its own core. Reachability is checked; current travel is preserved, completed regroup travel becomes staging-eligible, and nearby threats can interrupt regrouping for base defense. Manual locks, explicit model/player orders, injured units and active combat missions remain excluded. Existing 150-second opening gate and normal squad thresholds remain.

Build passed with zero warnings/errors. TESTS_OK 567 (`ground-regroup-tests.log`, exit 0). New tests verify actual dispersed movement, no in-progress revision churn, and convergence into a launched attack. Existing player/model priority checks pass. Six current siege-policy Standard matches all resolve, process exit 0:

| Map | Player faction | Seconds | Winner | Player/computer missile launches |
| --- | --- | ---: | --- | --- |
| Ashen Crossing | Bastion | 307 | Computer | 8/0 |
| Ashen Crossing | Veil | 368 | Computer | 4/0 |
| Split Basin | Bastion | 279 | Computer | 0/0 |
| Split Basin | Veil | 233 | Computer | 0/0 |
| Tidal Reach | Bastion | 359 | Player | 13/0 |
| Tidal Reach | Veil | 448 | Computer | 0/2 |

Raw match evidence: `ground-regroup-skirmishes.log`. The formerly unfinished Ashen/Bastion ends in computer victory at 307 seconds. Tidal/Veil now includes two actual computer cruise-missile launches, establishing at least one ordinary-economy computer procurement/firing path in this policy matchup. These outcomes do not certify global balance or eliminate all possible stalemates. Most matches still end well before the planned 12–18-minute range. Native movement review, larger-scale performance, difficulty matrix refresh and package refresh remain outstanding.
