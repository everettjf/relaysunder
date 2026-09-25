# Large-theater routing and simulation cost — 2026-09-10

## Scope

The dense endurance fixture runs the compact coastal map at zoom 1.0 on a 24 × 20 grid; it
never exercises ground pathfinding across a large theater, and its own scouting counter
reported `activeFrames=0`. `Scripts/RoutingBenchmark.cs` fills that gap. It creates a real
large-map simulation, removes the starting units, spawns a ground army on free land near the
player core, orders every unit to a distant reachable destination, validates every returned
route and then runs the ordinary `Simulation.Tick` loop while the army repeatedly crosses the
map.

This is a synthetic pathfinding/simulation workload. It renders nothing, requests no model,
runs no opponent AI and does not represent a played match. The source build was a Debug build
on the same Apple M3 Pro machine; no CPU profiler was used.

Reproduce:

```sh
Godot --headless --path . -- --routing-benchmark
Godot --headless --path . -- --routing-benchmark --routing-buildings=24
Godot --headless --path . -- --routing-benchmark --routing-map=frontier --routing-buildings=24 --routing-hostile-buildings --routing-idle
```

Options: `--routing-units=1..48`, `--routing-ticks=60..18000`, `--routing-repath-every`,
`--routing-buildings=0..48` per team, `--routing-kind=tank|infantry|rocket|medic|harvester`,
`--routing-idle`, `--routing-hostile-buildings`, `--routing-map=<name|index>`.

## Route validation

Every measured route is checked before any timing is reported: it must be non-empty, every
consecutive waypoint must be four-directionally adjacent on terrain, the last waypoint must be
the goal cell or one tile from it, and the step count must be at least the Manhattan distance
between start and end. A route that jumps, crosses impassable terrain, stops short or is
impossibly short fails the run. All three large theaters passed with 48 units. One earlier
fixture revision failed this check (`route of 75 steps is shorter than its 76 cell
separation`) because the route legitimately ended on a walkable approach tile one cell short of
a blocked goal; the comparison was corrected to measure against the route's own end cell.

## Cold long-range path cost

48 tanks, one long order each, after one discarded warm-up path so the sample is not
JIT-inflated. Median/p95 are per path in milliseconds.

| Theater | Playable cells | Route waypoints | Median | P95 | Max | All 48 |
|---|---:|---:|---:|---:|---:|---:|
| Frontier Expanse 96 × 72 | 6882 | 82–100 | 1.334 | 1.961 | 2.215 | 66.85 ms |
| Iron Corridor 80 × 60 | 4760 | 66–88 | 0.968 | 1.426 | 2.048 | 47.70 ms |
| Tempest Coast 96 × 72 | 4988 | 83–102 | 1.692 | 2.644 | 2.992 | 81.37 ms |

With 24 structures per team added around each team's own core (`--routing-buildings=24`, 50
buildings total including the two command cores) the same orders cost roughly three times as
much:

| Theater | Route waypoints | Median | P95 | Max | All 48 |
|---|---:|---:|---:|---:|---:|
| Frontier Expanse | 82–100 | 3.803 | 5.272 | 5.588 | 186.17 ms |
| Iron Corridor | 66–88 | 2.549 | 3.862 | 4.482 | 121.08 ms |
| Tempest Coast | 83–102 | 3.888 | 5.550 | 6.207 | 196.91 ms |

The increase is consistent with `Walkable()` scanning every building for each candidate tile
that A* expands; a single `FindPath` is affordable, but a whole-army order in one frame is not.

## Sustained movement

1800 ticks (60 s of simulation) at 1/30 s, with every unit re-ordered to the opposite far
destination every 180 ticks (six seconds), producing nine re-order bursts. `tick` is
`Simulation.Tick` only; `repath` is the whole-army re-order burst timed separately but paid in
the same frame.

| Theater | Layout | Tick median | Tick P95 | Tick max | Repath median | Repath max | Allocated/tick |
|---|---|---:|---:|---:|---:|---:|---:|
| Frontier | open | 0.098 | 3.094 | 5.193 | 35.4 | 63.8 | 146.6 KB |
| Frontier | developed | 0.228 | 4.999 | 5.761 | 98.0 | 159.2 | 154.7 KB |
| Iron Corridor | open | 0.097 | 2.835 | 3.282 | 22.9 | 41.6 | 111.5 KB |
| Iron Corridor | developed | 0.228 | 4.920 | 5.259 | 60.0 | 104.2 | 121.6 KB |
| Tempest Coast | open | 0.106 | 2.844 | 3.128 | 37.9 | 77.5 | 144.9 KB |
| Tempest Coast | developed | 0.238 | 4.790 | 5.028 | 102.8 | 183.7 | 152.9 KB |

**A whole-army long-range re-order costs 23–103 ms in a single frame (worst observed 183.7 ms).**
That is the largest measured hitch source in this workload and it exceeds a 16.67 ms frame
budget by a wide margin. Steady movement itself stays cheap: the moving simulation costs
~0.23 ms median even on a developed 96 × 72 theater. The allocation rate is 20–155 KB per
tick, i.e. roughly 0.6–4.6 MB/s at 30 Hz, which is a plausible contributor to periodic
collection pauses. The game runs simulation through a 30 Hz accumulator, so a 0.2 ms tick is
amortized, but a re-order burst is paid inside one rendered frame.

## What drives the steady-state cost (controls)

Frontier Expanse, 48 units, 1800 ticks. `idle` holds every unit in place so the same map and
structures are measured without movement, crowd separation or re-pathing.

| Layout | Kind | Idle | Tick median | Tick P95 | Tick max | Allocated/tick |
|---|---|---:|---:|---:|---:|---:|
| Open (2 cores) | tank | no | 0.098 | 3.094 | 5.193 | 146.6 KB |
| Open | tank | yes | 0.059 | 3.112 | 5.410 | 42.8 KB |
| Hostile structures staged in the player sector | tank | no | 3.121 | 7.539 | 8.706 | 151.3 KB |
| Hostile structures staged in the player sector | tank | yes | 1.916 | 6.629 | 7.822 | 51.6 KB |
| Hostile structures staged in the player sector | harvester | yes | 0.636 | 3.312 | 4.977 | 20.6 KB |

The armed tanks cost about three times the unarmed harvesters under an identical layout, and
the difference persists when nothing moves, so it is not crowd separation or movement. It is
consistent with the per-tick target acquisition loop in `Simulation.Tick`, which for every
armed unit scans every hostile entity and evaluates vision and weapon-line geometry. Buildings
are valid ground targets, so structure count contributes directly. An earlier fixture revision
that interleaved an enemy structure beside nearly every unit reached 9.5 ms median on the same
control, which shows how strongly this cost depends on how many hostile entities are actually
in vision and range; treat 1.9–3.1 ms as the measured staged-assault range before the fix recorded
below, not a general constant.

## Limits

- Synthetic Debug-build fixtures on one Apple M3 Pro; not a played match, not Windows, not
  Intel, not a release package.
- No rendering, audio, model inference or opponent AI runs during these numbers, so they are a
  lower bound on real frame cost, not a frame-rate result.
- No CPU profiler was used. The armed-target-acquisition explanation is inferred from
  armed/unarmed and idle/moving controls plus the source path; it is not a sampled call tree.
- The developed layout places structures in legal positions with one-tile gaps, but it is still
  a constructed layout rather than organic late-game base growth.
- Run-to-run variance on this machine reached roughly 2× on the re-order bursts under
  background load; the tables above are single runs.

## Fix: building occupancy is collected once per path request

`Walkable()` tested `Terrain(p) && !Units.Any(u => u.Alive && u.Building && Cell(u.Position) == p)`,
so every A* expansion scanned the whole unit list. Building occupancy cannot change during a
single path request, so `FindPath` now collects the blocked cells once into a `HashSet` and
probes it in O(1); the collection is built inside the call from the live unit list, so no
invalidation or cross-call cache is involved and semantics are unchanged. The 846-check
self-test suite, including the building-approach and expanded/large-map route checks, still
passes.

Same benchmark, same command, same 24-path warm-up, only `FindPath` swapped:

| Theater | Layout | Cold all-48 before | Cold all-48 after | Re-order burst median before | after | Burst max before | after |
|---|---|---:|---:|---:|---:|---:|---:|
| Frontier Expanse | open | 64.45 ms | 73.07 ms | 34.6 | 12.5 | 62.2 | 69.7 |
| Frontier Expanse | developed | 184.94 ms | 77.28 ms | 97.7 | 13.8 | 157.4 | 43.0 |
| Iron Corridor | open | 47.71 ms | 16.46 ms | 22.7 | 8.2 | 40.9 | 14.9 |
| Iron Corridor | developed | 124.09 ms | 16.00 ms | 61.0 | 8.1 | 106.8 | 14.1 |
| Tempest Coast | open | 79.63 ms | 31.95 ms | 36.7 | 14.7 | 74.7 | 29.8 |
| Tempest Coast | developed | 200.02 ms | 30.09 ms | 103.9 | 15.8 | 184.7 | 28.0 |

The whole-army long-range re-order dropped from 23–104 ms to 8–16 ms median, and a developed map
is no longer more expensive than an open one (before: 2.5–2.9×; after: 0.94–1.06×). Steady
movement is unaffected (tick median 0.095–0.241 ms, as before), and the allocation rate fell
from 147–155 KB to 91–103 KB per tick on Frontier Expanse. Frontier Expanse cold orders were
unchanged within run-to-run variance (64.45 ms before; 72.4–74.8 ms across three after runs), so
that map's dominant path cost is something other than the building scan and is not yet
identified. A whole-army order on Frontier Expanse and Tempest Coast still costs more than one
16.67 ms frame even after the fix.

## Fix: armed-unit target acquisition is one ordered pass

The controls above attributed the staged-assault tick cost to the per-tick target scan. Every
armed unit selected its target with a LINQ `Where(...).OrderBy(...).ThenBy(...).ThenBy(...)`
query, which allocated a closure, an enumerator and a sort buffer for every armed unit on every
tick, and which evaluated vision and weapon-line geometry before the cheapest rejection test.
`Simulation.Tick` now runs a single index loop that tests life, team and target layer, then the
visibility grid, then the squared range, and only then the weapon-line raycast, keeping the best
candidate with the same selection key (artillery still prefers buildings, then nearest, then
lowest id). `Range` and `MinRange` are switch expressions, so they are hoisted out of the
candidate loop.

Behavior preservation, because this is the combat targeting path:

- The 846-check self-test suite passes.
- `--skirmish-benchmark` runs twelve deterministic scripted matches (six maps × two factions,
  Standard, 900-second limit, scripted player versus local rules). Two consecutive runs are
  byte-identical, and the post-change output is byte-identical to the pre-change output, so no
  match outcome, milestone or economy figure moved.

Effect on the isolated control (Frontier Expanse, 48 units, 1800 ticks; the idle rows compute no
paths at all, so they isolate targeting). The "before" column is the pre-fix build measured in
round one.

| Layout | Kind | Idle | Before median | After median | Before alloc/tick | After alloc/tick |
|---|---|---:|---:|---:|---:|---:|
| Hostile structures staged in the player sector | tank | yes | 1.916 | 0.134 | 51.6 KB | 15.4 KB |
| Hostile structures staged in the player sector | tank | no | 3.121 | 0.205 | 151.3 KB | 64.5 KB |
| Hostile structures staged in the player sector | harvester | yes | 0.636 | 0.057 | 20.6 KB | 16.1 KB |
| Open (2 cores) | tank | yes | 0.059 | 0.055 | 42.8 KB | 8.0 KB |

The armed/unarmed gap effectively disappears: 1.916 ms against 0.636 ms before, 0.134 ms against
0.057 ms after. The moving row also includes the earlier pathfinding fix, so it is not a targeting
measurement on its own.

End-to-end effect on the native dense fixture (`--camera-render-audit --render-performance
--full-armies --autonomous-scouts --defense-heavy --runtime-cadence --long-performance
--native-resolution`, 1800 frames, focused window, 3840 × 2160, `_Process` median/P95):

| Build | Runs | Median | P95 |
|---|---:|---|---|
| before this fix | 4 | 0.716–0.756 and 2.314 ms (bimodal) | 6.701–6.804 ms in every run |
| after this fix, earlier iterations of the same rewrite | 4 | 0.898–1.001 ms | 4.736–4.778 ms |
| after this fix, current source | 2 | 0.889–0.963 ms | 4.849–4.854 ms |

The P95 is the consistent end-to-end result: **6.70–6.80 ms before, 4.74–4.85 ms after, a ~28%
reduction in every one of the ten measured runs.** The median is tighter after the fix, but the
pre-fix build produced both ~0.72 ms and ~2.31 ms medians across runs, so the median is too
unstable in this fixture to support a claim either way, and the higher post-fix median in the
first A/B is reported rather than hidden.

## Fix: A* inner loop

The whole-army orders above were still dominated by `FindPath` itself. Three avoidable costs sat in
the expansion loop: it allocated a fresh four-element `Vector2I` array for every expansion, it
re-read `cost[p]` once per neighbour, and it re-ran the terrain and building tests for every
neighbour even when that tile had already been reached. `FindPath` now uses a shared static
direction array, hoists the parent cost, and skips the terrain and building tests for tiles already
in `cost` — they passed those tests when they were added and neither terrain nor occupancy can
change during one request. Recall the earlier fix in this document: the route's own correctness
validation (adjacency, terrain, approach tile, Manhattan lower bound) still runs on every path.

Behavior preservation: the 846-check self-test suite passes, and the twelve deterministic scripted
matches of `--skirmish-benchmark` are byte-identical to the pre-change build, so no unit moved
differently.

Cold whole-army order, 48 units, one order each, two interleaved runs per configuration:

| Theater | Layout | Before | After | Change |
|---|---|---:|---:|---:|
| Frontier Expanse | open | 74.1–77.7 ms | 47.0–47.4 ms | −38% |
| Frontier Expanse | developed | 77.8–78.9 ms | 51.2–51.7 ms | −34% |
| Iron Corridor | open | 16.8–17.0 ms | 10.0–10.4 ms | −40% |
| Iron Corridor | developed | 16.6–17.1 ms | 10.2–10.6 ms | −38% |
| Tempest Coast | open | 32.7–33.6 ms | 18.4–18.7 ms | −44% |
| Tempest Coast | developed | 31.4–35.5 ms | 17.7–22.8 ms | −36% |

Whole-army re-order bursts (open layouts, median of nine bursts per run):

| Theater | Burst median before | after | Burst max before | after |
|---|---:|---:|---:|---:|
| Frontier Expanse | 13.2–13.4 ms | 7.8 ms | 35.1–53.0 ms | 33.6–42.1 ms |
| Iron Corridor | 8.4 ms | 5.4–5.5 ms | 14.9 ms | 9.1 ms |
| Tempest Coast | 15.6 ms | 8.6–8.8 ms | 30.7 ms | 17.1 ms |

Allocation also fell: the Frontier open cold sample went from 12.67 MB to 9.97 MB, and the developed
sustained sample from 67.1 KB to 58.8 KB per tick.

After this fix the **median** whole-army long-range re-order is inside one 16.67 ms frame on all
three theaters (5.4–8.8 ms), where it previously was not on Frontier Expanse and Tempest Coast. A
tail remains: Frontier Expanse still shows single bursts of 33.6–42.1 ms, so a large order can still
cost two frames there, and the cause of that tail is not yet attributed.

## Fix: reusable A* scratch buffers

The remaining Frontier Expanse tail was allocation, not search. Per-burst instrumentation showed
nine whole-army re-orders allocating 56,842 KB in total — about **131 KB per long path** — with
eight generation-0 collections, and the worst burst (44.02 ms) coinciding with a collection while
the median burst (7.7 ms) allocated the same order of magnitude. Neither a gen-1 nor a gen-2
collection occurred.

`FindPath` now uses reused instance arrays indexed by `y*Width+x` with visit stamps instead of a
`Dictionary<Vector2I,float>` cost map, a `Dictionary<Vector2I,Vector2I>` predecessor map and a
lazily built `HashSet<Vector2I>` of building cells. The priority queue, its priorities and the
insertion order are unchanged, so the search visits nodes in the same order and returns the same
route. The buffers are owned by one `FindPath` call for its whole duration; nothing reachable from
the search calls `FindPath` again.

Behavior preservation: the 846-check self-test suite passes and the twelve deterministic scripted
matches are byte-identical. An intermediate revision of this change returned a route shifted by one
tile at each end because the reconstruction advanced to the predecessor before recording the current
cell; the self-test suite failed immediately (`expansion recovery: zero-credit depleted home
rebuilds a working forward economy using real salvage`) and the reconstruction was corrected before
any measurement was taken.

Cold whole-army order, 48 units, two runs per configuration:

| Theater | Layout | Before | After | Cold allocation before | after |
|---|---|---:|---:|---:|---:|
| Frontier Expanse | open | 47.0–47.4 ms | 25.8–25.9 ms | 10,209 KB | 655 KB |
| Frontier Expanse | developed | 51.2–51.7 ms | 27.1–27.3 ms | 10,261 KB | 655 KB |
| Iron Corridor | open | 10.0–10.4 ms | 8.5–8.6 ms | 7,850 KB | 511 KB |
| Iron Corridor | developed | 10.2–10.6 ms | 8.5 ms | 7,490 KB | 498 KB |
| Tempest Coast | open | 18.4–18.7 ms | 14.5–15.5 ms | 12,333 KB | 791 KB |
| Tempest Coast | developed | 17.7–22.8 ms | 14.5–14.9 ms | 10,899 KB | 719 KB |

Whole-army re-order bursts, nine per run:

| Theater | Layout | Burst median before | after | Burst max before | after | Burst allocation before | after | Gen-0 in bursts before | after |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Frontier Expanse | open | 7.76–7.78 ms | 6.67–6.68 ms | 33.6–42.1 ms | **21.7–24.3 ms** | 56,842 KB | 3,950 KB | 8 | 0 |
| Frontier Expanse | developed | 8.52–8.67 ms | 7.01–7.12 ms | 32.8–33.7 ms | 21.7–21.8 ms | — | 3,851 KB | — | 0 |
| Iron Corridor | open | 5.39–5.54 ms | 4.39–4.42 ms | 9.1 ms | 7.4–7.8 ms | — | 2,851 KB | — | 0 |
| Tempest Coast | open | 8.84 ms | 7.19–7.32 ms | 17.1 ms | 13.8–14.8 ms | — | 3,905 KB | — | 0–1 |

Allocation per long path fell from about 131 KB to about 8 KB (**−94%**), and no whole-army
long-range re-order exceeds 33.3 ms on any theater or layout any more. Generation-0 collections
during the re-order bursts fell from eight to zero in the Frontier runs, which is what the tail was.

A native dense run pair was taken as well. Simulation `_Process` P95 moved from 4.98 ms to 4.86 ms
in both runs, but both lost window focus and the single worst frame interval moved the other way
(23.2 ms to 26.2–27.7 ms), so **no native framing improvement is claimed for this change**; the
interleaved headless benchmark above is the evidence.

## Next

- The Frontier Expanse re-order tail is now attributed to allocation and removed; re-check it if
  the pathfinder changes again.
- The three simulation fixes were confirmed in native workloads (`dense-endurance.md`): the dense
  fixture's `_Process` P95 fell 6.90 → 4.98 ms and its frame-interval P95 19.55–19.90 → 17.54–18.22 ms
  with focus held end to end. A native rules-only match pair is consistent with a smaller reduction
  but its control run lost focus, so it is not a controlled result.
- Investigate the reproduced hybrid stall and the blocked-waypoint movement loop recorded in
  `model-concurrency.md`.

Raw evidence: `playtests/large-map-routing.log` (open theaters),
`playtests/large-map-routing-developed.log` (developed theaters) and
`playtests/large-map-routing-controls.log` (idle/armed/unarmed controls) for the pre-fix
measurements; `playtests/large-map-routing-before*.log` and
`playtests/large-map-routing-after*.log` for the pathfinding-fix comparison;
`playtests/large-map-routing-controls-after-targeting.log` and
`playtests/large-map-routing-controls-final.log` for the targeting-fix control;
`playtests/targeting-refactor-matches-before.log` and
`playtests/targeting-refactor-matches-after.log` for the deterministic match comparison;
`playtests/targeting-refactor-native.log` for the extracted native `_Process` A/B lines; and
`playtests/astar-before*.log`, `playtests/astar-after*.log` and
`playtests/astar-matches.log` for the A* inner-loop comparison; and `playtests/buf-after*.log`,
`playtests/buf-native-*.log` and `playtests/astar-buffer-matches.log` for the reusable-buffer
change. Each benchmark run exited cleanly. No art,
saved user state or distribution package changed during this work.
