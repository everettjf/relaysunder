# Bombing pass retains the mission

Runtime source `0e5055b` (run began with the identical changes on top of `89aee48`). Skyhammer breakaway steering overwrote `Goal` each frame, so an advance order finished at the last escape point instead of continuing toward its original destination. Breakaway now changes only the temporary path; at pass expiry the aircraft requests a route to the retained mission goal.

Six new checks cover move/advance orders, a real bomb release, destination retention during the pass and JSON save/restore during breakaway followed by arrival at the original destination. The complete rules suite passes `TESTS_OK 1310`. Build has zero errors and six pre-existing nullable warnings.

All six Mesa difficulty/faction cases now finish: Relaxed Bastion 519 s, Relaxed Veil 545 s, Standard Bastion 415 s, Standard Veil 589 s, Veteran Bastion 464 s, Veteran Veil 421 s. The formerly failing Relaxed/Veil case finishes through gameplay, without injected credits or forced victory. This fixes the observed causal chain together with the earlier offline strike mission assignment; it does not claim every depleted economy can be rebuilt or every strategy is free of stalemates.

Raw evidence: `bombing-mission-rules.log`, `bombing-mission-mesa.log`. The subsequent three-map matrix is reported separately under M2. Native rendering/performance and the final export are still pending; current dist predates these gameplay changes.
