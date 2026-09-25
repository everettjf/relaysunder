# Mixed air formation and boundary bombing pass

Baseline `b053988`. Extending the existing 64-aircraft formation test from Wisp/Hornet/Kestrel to all six air roles reproduced a stuck Skyhammer. It had `Action=hold`, an active bombing pass and its original distant formation goal, while stopped against the map edge near the enemy core.

The pass's temporary route can reach the map boundary and become empty. The ordinary player-move completion block treated that as mission completion, clearing the player lock and changing the action to hold before the pass expired. The completion block now waits until an active Skyhammer pass ends. Existing expiry logic then restores the original mission path; player-selected destinations and normal non-pass completion remain intact.

Before: mixed formation failed with unit 11 at (23.454876,9.50808), goal (8,2.25). After: `MIXED_AIR_ARRIVAL []`, all 64 mixed-speed aircraft reach their assigned slots, and all 1310 rules pass. The count is unchanged because the existing formation scenario was strengthened. Build zero errors, six existing warnings. Raw before/after evidence: `air-formation-pass-before.log`, `air-formation-pass-after.log`.

This resolves a concrete command-execution failure, not all crowded-air visual readability or focused performance. Final package currently predates this fix; full candidate refresh remains required.
