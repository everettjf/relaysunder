# Unit AI contract — current implementation

Inspected 2026-09-13 for M1. This describes current code, not a claim that all long-match acceptance is complete.

## Authority

Explicit player orders are recorded with a permanent manual lock until the player releases autonomy or replaces the order. Queued player orders retain that authority. Movement recovery may compute a route for the same mission; it must not replace the mission, source, target or manual lock. Hold does not become attack-move.

Simulation movement and combat are local. Targets must pass normal team visibility, weapon-layer, range and weapon-line checks before firing. The new partial attack-move path approaches the reachable perimeter of a blocked destination; it does not grant sight or fire at hidden objects. Ordinary move orders retain exact-destination behavior.

## Local and model responsibilities

HybridAi handles emergency responses, drone/naval service and standing-role behaviors. GroundStandingOrders organizes eligible computer ground groups; explicit tasks and recovery remain protected. Basic/Tactical and retreat settings determine unit autonomy; this does not mean an HTTP request per unit per frame.

AiScheduling selects bounded batches from eligible units, using waiting age and urgency. The main loop allows one pending inference request. AiRequestLifetime cancels an outstanding request when all tracked revisions become obsolete. Simulation.Apply validates each response against current unit revision and action legality.

ModelProvider has a 45-second HTTP timeout. Main applies bounded failure backoff (up to 30 game seconds) and exposes fallback status while local rules continue. AiReconsideration requests review when relevant observations change or a role-dependent interval expires. HybridAi releases safe idle model standby after 20 game seconds; it preserves useful firing positions and active threats.

These existing mechanisms must be tested together under enabled, unavailable and slow-provider scenarios. They do not by themselves establish tactical quality or eliminate all stalemates.

## M1 regression now added

BlockedAdvanceTests constructs a command core enclosed by buildings with artillery initially outside firing range. It checks actual approach and damage, preserved player authority, no unsolicited movement for hold, bounded retries for an entirely enclosed unit and no crossing impassable terrain.

The original code fails the first approach assertion. Revised pathing keeps the advance goal and finds the nearest reachable perimeter when the goal is enclosed. ComputePath renews the retry deadline, preventing a failed route from being searched every tick after the initial deadline.

The native Frontier hybrid rerun completed with a destroyed command core and a successful debrief/restart check; its log is `playtests/m1/frontier-hybrid-recovery.log`. Concurrent offline work means this run is behavioral evidence, not an isolated performance baseline. Crowd/transport checks, provider failure checks and full M1 acceptance remain outstanding.

## Depleted economy and relay recovery

When known home resources are exhausted and a known forward field needs relay construction rights, the computer may send a surviving eligible capturer without waiting for a four-unit squad. Unknown fields cannot trigger this mission. A returning ore load or productive home work area suppresses it.

If no healthy or queued capturer exists and credits cannot buy infantry, the computer may salvage one unthreatened specialist facility to pay for infantry. It retains the core, power, refinery and barracks, checks population capacity before selling, and uses actual salvage refunds. This is a limited recovery decision, not a free resource grant. Existing unit orders are not changed by the budget action.

Safe idle miners released from expired model standby resume their local harvesting duties. Fresh model decisions and explicit player commands remain protected. The recorded coastal snapshot demonstrates recovered relay ownership and actual new ore income; fresh whole-match runs are still required because a different combat trajectory may expose another failure.
