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

Remaining: exact historical native hybrid workload rerun, economy recovery evidence, crowd/transport checks, provider failure checks and full M1 acceptance. A small deterministic reproduction is evidence for this defect, not a substitute for the historical match.
