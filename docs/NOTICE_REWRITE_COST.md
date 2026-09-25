# Rewrite cost for the 33 files that carried a GPL notice

Prepared 2026-09-16, after the owner asked whether rewriting these files could settle the notice
question. Read this with `SOURCE_LICENSE_REVIEW.md`, which holds the evidence, and
`playtests/license-header-history.json`, which holds the per-file introduction record.

## The question this document does not answer

**A rewrite does not by itself settle a provenance question, and this document does not claim it
does.** Editing a file that may be derived from GPL code produces a file that may still be derived
from GPL code: reorganisation, renaming and restyling are not independent creation. Avoiding
derivation needs a clean room - a specification taken from legitimate sources, and an implementer who
has never seen the original. The assistant that would perform any of this work has already read
these files in this project's own sessions, so it is not a clean room and cannot certify independence.
That certification is the thing a rewrite would have to produce, and it is the one thing this route
cannot deliver.

The owner is free to direct the work anyway, as a quality or tidiness change. The costs below are so
that the decision can be made with the real numbers.

## What is being rewritten

33 files, 5,398 lines. Measured dependents are the count of other source files that reference the
file's uniquely declared API (long method names declared in only one file, or its public types).
Test files are leaves and have none.

| group | files | lines | what it is |
|---|---|---|---|
| tests | 12 | 1,416 | unit tests, all registered in `Tests.cs`, inside `TESTS_OK 2338` |
| rules (`partial Simulation`) | 5 | 1,331 | hierarchical pathfinding, storm / chrono / field superweapons, tactical warhead, Lifter transport |
| interface and audits (`partial Main`) | 11 | 1,694 | replay browser and its four panels, session settings, layout / superweapon / strike-air audits |
| standalone | 5 | 957 | `Loc`, replay storage, replay diff, replay diagnostics, skirmish comparison |

## Cost, cheapest first

Difficulty: **S** about two hours, **M** half a day, **L** one to two days, **XL** more, because the
file is an algorithm rather than a feature. Risk is the chance a rewrite changes behaviour in a way
the existing gates do not catch.

| file | lines | layer | dependents | what verifies it | difficulty | risk |
|---|---|---|---|---|---|---|
| PathBurstTests.cs | 57 | test | – | rule suite | S | low |
| ReplayDiffTests.cs | 69 | test | – | rule suite | S | low |
| SkirmishCompareTests.cs | 72 | test | – | rule suite | S | low |
| HierarchicalPathTests.cs | 75 | test | – | rule suite | S | low |
| PlateauTests.cs | 77 | test | – | rule suite | S | low |
| LocalizationTests.cs | 82 | test | – | rule suite | S | low |
| PlateauAuthoringTests.cs | 92 | test | – | rule suite | S | low |
| ReplayFileTests.cs | 141 | test | – | rule suite | S | low |
| WarheadTests.cs | 145 | test | – | rule suite | S | low |
| SuperweaponTests.cs | 171 | test | – | rule suite | S | low |
| ChronoFieldTests.cs | 203 | test | – | rule suite | S | low |
| StrikeAircraftTests.cs | 232 | test | – | rule suite | S | low |
| ReplayComparisonPanel.cs | 64 | ui | 4 | review panels gate | S | low |
| SessionSettings.cs | 66 | ui | 3 | ui layout gate | S | low |
| ReplayDiagnosticsPanel.cs | 97 | ui | 5 | review panels gate | S | low |
| ReplayDiffPanel.cs | 112 | ui | 5 | review panels gate | S | low |
| ResizeLayoutAudit.cs | 144 | ui | 1 | ui layout gate | M | low |
| ReplayOrdersPanel.cs | 151 | ui | about 5 | review panels gate | M | low |
| StrikeAirAudit.cs | 163 | ui | 1 | strike air gate | M | medium |
| SkirmishCompare.cs | 178 | standalone | 2 | SkirmishCompareTests, `--skirmish-compare=` | M | low |
| ReplayStorage.cs | 180 | standalone | 5 | ReplayFileTests, review panels gate | M | low |
| ReplayBrowser.cs | 193 | ui | 5 | review panels gate, locale audit | M | medium |
| ReplayDiff.cs | 106 | standalone | 6 | ReplayDiffTests | M | medium |
| ReplayDiagnostics.cs | 144 | standalone | 7 | ReplayFileTests, ReplayDiagnosticsPanel | M | medium |
| ReplayComparison.cs | 179 | standalone | 9 | ReplayAudit, ReplayComparisonPanel | M | medium |
| Localization.cs | 170 | standalone | **67** | localization gate (925 keys, pending 0), locale audit, every menu and overlay capture | M | **high** |
| Transport.cs | 166 | rules | 8 | rule suite, strike air gate | L | medium |
| ReplayAudit.cs | 371 | ui | 1 | ui layout gate | L | medium |
| SuperweaponAudit.cs | 333 | ui | 1 | superweapon gate | L | medium |
| Superweapons.cs | 258 | rules | **22** | superweapon gate, SuperweaponTests | L | **high** |
| Warhead.cs | 236 | rules | **22** | superweapon gate, WarheadTests | L | **high** |
| SuperweaponPowers.cs | 338 | rules | 15 | superweapon gate, ChronoFieldTests | L | **high** |
| HierarchicalPath.cs | 333 | rules | **2** | HierarchicalPathTests, PathBurstTests, playtest suite | **XL** | medium |

Roughly twenty-five working days of focused rewrite, plus a full gate sweep and review. The two
numbers worth noticing are the ends of the risk column: `Localization.cs` has 67 dependents and every
user-visible string in the game flows through it, while `HierarchicalPath.cs` has two.

## Recommendation

**Do not rewrite the twelve test files or the four replay panels for this purpose.** They are the
verification and the presentation of code, they carry no external-facing claim, and rewriting tests
weakens the evidence they exist to provide. A rewritten test that drops an assertion still passes.

**`HierarchicalPath.cs` is the only file where a rewrite is defensible on its merits.** It implements
a published algorithm (HPA*, Botea et al. 2004), its own introduction commit already states that it
implements that algorithm independently, it has two dependents, and it carries 333 lines with two
dedicated test files. Rewriting it spec-first, from the paper rather than from the current code, is
the one case where the result is meaningfully less derivative than what is there now - and even then
it is a risk reduction, not a clearance, because the same person has read both versions.

## What was actually done

`HierarchicalPath.cs` was rewritten on 2026-09-16, spec-first against the HPA* design rather than by
editing the old file: separate node sets for the abstract and cluster-local searches, entrance discovery
in a single pass with a shared predicate, one cache entry per abstract edge with an explicit
routable flag instead of two parallel dictionaries and an empty path meaning failure, and its own
scratch state instead of borrowing the flat search's arrays. The policy is unchanged - 12-cell clusters,
four-cell entrance sampling, blocked cells always kept, live edge weights against the current building
set, failures cached, stitched route validated with a fallback to the flat search - because that policy
is this project's measured design rather than something the paper prescribes.

The public contract was held: all 9 assertions in `HierarchicalPathTests` and `PathBurstTests` pass, and
`TESTS_OK 2338` is unchanged. `--routing-benchmark --routing-units=64 --routing-hierarchical` over the
eight shipped maps gives a median repath of 1.213 ms against the previous 1.623 ms, a combined P95 of
0.768 ms against 0.732 ms, and 20,265 bytes per tick against 20,522 - equivalent within noise, with no
regression to justify reverting. The first attempt did regress: it merged the abstract search's node set
with the local breadth-first search's, so every local hop erased the abstract state, and the test caught
it on the first assertion. That is the reason the tests exist and the reason this is worth doing behind
a suite rather than by inspection.

**Everything else is a records problem, not a code problem.** The introduction history shows 33 of 33
files appearing with their notice already attached, every introduction commit a first-party feature
commit, none describing its file as ported or adapted, and an upstream screen against 1,309 OpenRA
C# files finding no matching eight-line window. That does not prove the code is original, and the
review says plainly that it does not. It does mean the cheapest path to a defensible position is to
finish the provenance review, not to spend a month re-typing code that the same review would have to
examine all over again.
