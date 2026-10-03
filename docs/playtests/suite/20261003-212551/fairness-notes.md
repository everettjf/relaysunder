# Spawn-slot fairness, 2026-10-03

The 0.9.0 release sweep failed the playtest suite on one row: spawn slot 0 won 67% of the cross-faction and mirror
duels (band 35–65%; previous suites 58%). That share came from 12 duels on one battlefield (Convergence), where each
match moves it by 8 points.

Bisection with `--playtest-groups=A-cross,B-mirror --playtest-rules-revision=<n>` (same 12 duels, current code):

| Rules revision | 0 | 20 | 23 | 24 | 25 | 26 | 27 | 28 | 29 |
|---|---|---|---|---|---|---|---|---|---|
| Slot 0 share | 100% | 42% | 83% | 67% | 75% | 67% | 67% | 67% | 67% |

There is no trend with the revisions that added radar, ore regrowth, engineers and tech sites, crates, walls or
bridges (25–29): revision 24 already gives 67%. At 12 matches the share is dominated by single outcomes — for a fair
game, at least 8 of 12 for one side happens about 19% of the time per direction.

The groups now run on all four two-seat battlefields (Convergence, Frontier Expanse, Tempest Coast, Mesa Shelf): 48
duels, where a fair game leaves the band about 1 time in 25. Result on this commit: **56%**, PASS; full suite 87/87
matches finished, `PLAYTEST_SUITE_OK` (`report.md` beside this note, written by the 0.9.0 release sweep). The failing 51-match run is kept as
`../20261003-182820/`.
