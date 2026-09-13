# Body dispatch regression guard

The rotation audit enables a set collecting living visible unit kinds that fall through the main body-render dispatch. After each rendered frame it fails if any are present. Normal gameplay leaves the collection null. This guards missing dispatch, not pixel quality inside an implemented drawer.

The repaired source passes the full rotation run and dedicated aircraft captures. A temporary negative control removed Skyhammer/Marauder/Lifter from the dispatch, reproducing the previous defect; the engine audit failed and named all three. The wrapper initially expected their names in a fixed order and misreported that valid failure; unordered-name inspection confirms the detector found exactly the omitted kinds. The source was restored in finally and rebuilt with zero errors. No fault injection remains in the worktree.

Evidence: `body-dispatch-positive.log`, `body-dispatch-negative.log`. Pixel quality still requires screenshot inspection; the previous exported app does not yet include this repair and guard.
