# Rejected sea approach optimization — 2026-09-09

Shipyard rendering requests a sea approach direction each frame; naval orders and service also use the same query. Replaced its LINQ filtering/ordering pipeline with a direct minimum scan. It preserves ordering by distance to goal, distance from vessel, X and Y; blocked tiles remain excluded and no candidate returns the original fallback.

Added 160 seeded differential cases against the previous implementation with varied water/rock sets and query points, plus deterministic coordinate ties, vessel-distance ties, fully blocked and empty water. All 619 self-tests passed. The fixed native 4K workload base frame is RGB-pixel-identical before/after.

The first performance run overlapped the end of self-tests and is discarded. Only the subsequent isolated run is eligible for comparison. This change does not claim final performance acceptance or change naval rules.

Isolated result: shipyard draw mean 0.2907 ms versus baseline 0.2833 ms, frame median 16.65 ms/P95 18.21 ms/max 33.45 ms versus 16.66/17.52/23.79 ms. No measured improvement; single runs cannot assign causality for the increased tail. The production implementation and temporary test additions were reverted. The experiment rules out retaining this change as an evidenced rendering improvement. Next investigation should isolate shipyard geometry submissions. Current distributable remains the previous 614-test build.
