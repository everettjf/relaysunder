# Base defense and ground recovery — 2026-09-09

## Observed defect and change

The new reactive ground defense exposed an existing mission-lifecycle gap. In Split Basin/Bastion, the first defense-only run reached 900 seconds with both cores alive. The final state showed fully repaired infantry, rockets, tanks and a rover still on Rules retreat missions with empty paths. They occupied army capacity indefinitely. See skirmish-base-defense-state.log for HP, positions, goals, path lengths and task reasons.

Computer base defense now checks visible armed ground raiders within seven tiles of its core, up to twice per second. It redirects at most six eligible nearby rifles, rockets or tanks from local staging/strike missions. It preserves manual and model authority, active recovery, hidden enemy information and existing valid defense targets. Lost contact ends the interception and returns the computer to staging or its strike mission. It does not add free units, money or damage bonuses. Air and naval threats retain their separate systems.

Completed local ground retreats now exit recovery when the path is finished, health is at least 60% (or the configured retreat threshold if greater), and no immediate visible threat or nearby incoming shell remains. Computer combat units return to staging and the normal squad launch rule; repair rovers return to local support. Player units hold for orders. Explicit player retreats are untouched. Existing remembered artillery-evasion strike missions retain their resume behavior.

## Same-strategy comparison

Player commands, map geometry, prices, damage, production timings and initial resources were unchanged across these comparisons. The last benchmark revision adds final-state logging only.

| Map / player faction | Original baseline | Defense only | Defense + recovery |
| --- | --- | --- | --- |
| Ashen Crossing / Bastion | 3:44 / player | 3:48 / player | 4:02 / player |
| Ashen Crossing / Veil | 3:41 / player | 3:46 / player | 11:51 / player |
| Split Basin / Bastion | 5:46 / computer | 15:00 / unfinished | 4:12 / computer |
| Split Basin / Veil | 4:08 / computer | 4:08 / computer | 3:33 / computer |
| Tidal Reach / Bastion | 5:54 / player | 4:26 / computer | 4:26 / computer |
| Tidal Reach / Veil | 5:34 / player | 8:58 / player | 6:49 / computer |

All six final runs ended by core destruction without reaching the 900-second limit. The previously stalled Split Basin/Bastion match now finishes at 4:12. This demonstrates resolution of the observed retreat deadlock, not a guarantee against all stalemates. The scripts are deterministic and cover one player strategy on fixed sides, not a statistical win-rate or human-playability test.

529 simulation checks passed (ground-recovery-tests.log), including actual interception movement and damage, no repeated revision churn, manual/model priority, stale inference rejection, lost visibility, restored repaired squad regrouping, and resumed rover support. Build succeeded with no compiler errors; NuGet vulnerability-metadata access still emits NU1900 in this environment. Benchmark exits 0 and emits SKIRMISH_BENCHMARK_COMPLETE without runtime errors.

## Remaining release gaps

Most runs remain substantially shorter than the 12–18 minute design target. The new range is 3:33–11:51. Faction/map outcomes are strongly strategy-dependent, and these fixtures omit player expansion, support casts and naval recruitment. Do not mark pacing or combined-arms balance complete. Native play, Windows runtime, visual polish and fresh distribution packages remain separate work. Existing packaged archives predate these source changes.
