# Tactical local core defense

The post-clearance Ashen/Bastion baseline defeat left three healthy player tanks idle at their factory rally while the core was destroyed. Their current location was outside weapon range and the scripted player waited for a six-unit attack group. This identifies a missing autonomous response for Tactical ground reserves, not an economic inability to build tanks.

Idle player Tactical infantry, rockets and tanks within eight tiles of their core now respond to currently visible armed ground raiders within seven tiles of that core. Up to six eligible guards are considered every half second. Pending hold and completed rally states can enter the mission; Basic units, active player/model tasks, manual locks, disabled units and critical-health troops are excluded. Existing owned defense missions retain targets without revision churn. Losing current visible base contact ends pursuit in place; the rule does not send troops on an offensive or pursue hidden enemies. New orders advance revisions so stale model replies cannot erase the local reaction.

New checks cover actual task acquisition, Basic/manual/model protection, stale-response rejection, real movement and damage, and stopping after visibility loss. The original four-second movement expectation was insufficient for the grid route at tank speed; the bounded test now stops on damage or after twelve seconds and retains position/action diagnostics. The final fixture moved the guard from (2,15) to approximately (6,13.69) and damaged the raider to 198 HP. This is a movement/combat test, not a full native performance acceptance run.

The full suite also exposed a Relaxed population overshoot: expansion harvesters could raise the computer from its 12-unit target to 14. Refinery queues now respect the same difficulty army target as other recruitment. Existing natural naval/economy checks pass again without increasing their expected limit. Initial failure evidence is retained separately.

Source build passed with zero warnings/errors and all 669 checks passed. The English AI tooltip/manual explain the new response. Full match comparison and package refresh are pending at this checkpoint. Evidence: player-defense-build.log, player-defense-tests.log, player-defense-initial-failure.log.


## Full-match comparison

All 24 refined-spacing cases completed through core destruction with valid funds/population. Baseline wins remain 6/6 Relaxed, 0/6 Standard and 0/6 Veteran. Standard baseline durations change from 196/226/216/252/213/214 to 205/268/394/311/245/238 seconds. Combined-arms remains two player wins out of six, but the winning matchups change: Ashen/Veil improves while Tidal/Veil regresses. Current combined times are 491/424/433/220/307/223 seconds. No global win-rate or universal tactical improvement is claimed. These scripts do not establish human balance or native frame-time effects.

The local response addresses idle-reserve behavior and preserves explicit task priority; future balance work must consider army assembly, deployment and player experience rather than simply force scripted winners. Raw evidence: player-defense-difficulties.log and player-defense-combined.log. Export verification is in progress.


The macOS package built at 2026-09-10T00:38:45.437599+00:00 passed 669 standalone checks and independent extraction, UI/lifecycle, all six map/faction tutorials, naval training and integrity/signature validation. See player-defense-export.log and player-defense-archive.log. Native full-match/human tactical acceptance remains open; this is a development build.
