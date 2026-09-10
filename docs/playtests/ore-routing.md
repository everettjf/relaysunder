# Reachable mineral selection

Automatic ore selection previously sorted known in-range deposits by straight-line distance without testing connectivity. It now skips deposits that cannot be reached by the worker. Player mining assignments explain blocked routes without replacing the current order, and model proposals pass the same reachability guard before application.

Standing mining cycles re-evaluate blocked targets on the existing replanning cadence and can switch to another known reachable field within their configured work area. With no eligible field, workers clear stale paths and periodically retry. Clearing terrain makes a field available again. Existing cargo-return behavior remains in place. No unknown ore amounts are used by the preference selector. Pathfinding uses the game's existing terrain and occupancy model.

Five behavior checks cover automatic fallback, rejected model proposals, manual rejection and preserved revision, actual fallback extraction/delivery, and selection/assignment after clearing a route. Full verification passes 771 checks, including expansion recovery, cargo return, visibility, and surface traffic. An intermediate regression exposed a depleted worker retaining its old route before its next replan; the fix clears that path immediately and retains compatible English feedback.

This is simulation verification, not native visual, whole-match balance or sustained performance acceptance. Export and independent extracted-package checks are recorded in ore-routing-export.log and ore-routing-archive.log. Public release requirements remain open in RELEASE.md.
