# Render performance sample

Current Mac / Apple M3 Pro, OpenGL compatibility through Metal; 3840×2160 window, 3456×2160 rendered content. Command: `Godot --path . -- --camera-render-audit --native-resolution --render-performance`.

The fixture starts 64 drones, 24 ground units and two cores (90 survive the sample), above the normal per-team unit cap. Thirty warm-up frames precede 180 measured frames. Each iteration executes local rules, 1/60 second of simulation, economy UI refresh, redraw and awaits FramePostDraw. No model calls. Median wall-frame latency 18.07ms, P95 20.75ms, maximum 31.98ms. This includes frame scheduling/vsync and is not isolated GPU time or a stable-60-FPS guarantee. It is a short stress sample, not sustained combat/model performance or Windows evidence.

Evidence: `playtests/native-performance.log`. Native resolution assertions passed for normal/zoom/reset captures.

A window comparison was attempted, but macOS changed the window from 1280×800 to fullscreen during the sample, even on a windowed-start retry. The output records the mismatch (`playtests/window-performance-inconclusive.log`); do not use these samples to claim low-versus-high-resolution cost. A future comparison must enforce a settled mode and validate dimensions throughout measurement.

## Settled-mode comparison

Waiting for the startup fullscreen transition before setting the requested mode resolves the mixed-size sample in this environment. The benchmark now checks window size and mode on every sampled frame and rejects changes. Same-build, sequential 180-frame samples:

| Content resolution | Median wall-frame ms | P95 ms | Maximum ms |
|---|---:|---:|---:|
| 1280×800 window | 17.26 | 20.66 | 24.26 |
| 3456×2160 in 3840×2160 fullscreen | 21.70 | 25.12 | 25.41 |

Both retained 90 live objects and made zero model calls. The observed median difference is 4.44ms; single short runs are sensitive to system load/vsync and do not isolate GPU cost. Native rendering remains the default per user preference. These results leave a 60fps stress target unmet and justify profiling rather than silently reducing resolution. Evidence: `playtests/window-performance-stable.log`, `playtests/native-performance-stable.log`. The earlier inconclusive window samples remain excluded.

## CPU phase instrumentation

A same-fixture native run separately measured local rules + simulation and economy UI update + redraw request. Median / P95: simulation 0.685 / 2.015ms, UI 0.062 / 0.076ms. Whole wall-frame median 18.30ms, P95 21.37ms, max 33.35ms. The 90-object fixture and resolution remained stable. Evidence: `playtests/render-cpu-phases.log`.

This narrows the next profiling target to drawing/render submission/frame scheduling; it does not prove a GPU bottleneck. The measured CPU phases exclude the subsequent _Draw callback and cannot be subtracted as independently sorted percentiles to obtain exact GPU costs. No gameplay logic or rendering quality was reduced on the strength of this short sample. Build passed.


## Main drawing callback measurement

The audit now enables a benchmark-only timer around `Main._Draw` and requires exactly one callback between each redraw request and measured post-draw event. Normal gameplay does not read the clock. The same 90-object native fixture produced 180 samples: drawing submission median 3.259 ms, P95 4.027 ms, maximum 5.105 ms; simulation median 0.674 ms / P95 2.119 ms; UI preparation median 0.066 ms / P95 0.095 ms. Whole frame median 19.16 ms, P95 24.92 ms, maximum 32.65 ms.

This measures C# drawing command submission, not GPU execution or child Control drawing. Independently sorted percentiles cannot be subtracted to estimate the remaining phases. Native content stayed 3456×2160 throughout normal, zoom, and reset captures. Evidence: `playtests/draw-submission.log`; build succeeded with zero warnings or errors. The measurement narrows further profiling without changing default resolution or visual quality. Stable 60 fps is still unproven.


## Minimap terrain command consolidation

Minimap terrain now merges horizontally adjacent cells of the same visibility state into rectangles, recomputing each frame so scouting updates remain immediate. Unit, resource, and camera markers retain their existing rendering. This reduces terrain draw commands from 480 to the number of contiguous row runs (20–480 depending on visibility), without changing resolution. Native normal/zoom/reset audits and build passed; the base capture was visually inspected for map terrain and markers.

The subsequent native sample recorded submission median 3.450 ms / P95 5.033 ms and whole-frame median 20.63 ms / P95 28.93 ms. These are slower than the prior run, so **no measured frame-rate improvement is established** by this change. System load and frame scheduling remain uncontrolled. Evidence: `playtests/minimap-runs.log`. Retain this simple command reduction, but do not treat it as resolving the frame-rate target.

### Current-content fog batching comparison

With current naval/service/pathfinding code, the original 90-object (64 drones + 24 ground + 2 cores) native fixture produced median/P95 wall frames of 18.48/20.93 ms, main drawing callback 3.135/3.378 ms, and simulation 0.697/2.140 ms. Adjacent horizontal fog cells of identical visibility/exploration are now submitted as one parallelogram rather than individual diamonds. Visible cells remain uncovered and explored/unexplored runs retain distinct opacity. This removes per-cell internal overlap seams; it is not a pixel-identical rendering change.

Same-fixture follow-up: wall frames 14.98/17.64 ms median/P95 (max 30.07), draw callback 2.293/2.469 ms, simulation 0.666/1.858 ms. Both used 3456×2160 content in a 3840×2160 window, 180 measured frames and zero model calls, with normal/zoom/reset resolution assertions passing. The post-change base screenshot was inspected. Evidence: `playtests/current-native-performance.log`, `fog-runs-native-performance.log`, `fog-runs-native-base.png`. Build passed. These short samples show a useful reduction in CPU drawing work; wall-frame changes include system scheduling and are not an isolated GPU measurement. P95 still exceeds the 16.67 ms budget, so stable 60 fps remains unproven. Distribution archives predate this change.

### Reused small geometry buffers

Diamond drawing now reuses its four-vertex array; Wisp/Hornet rotor centers use a shared immutable offset array instead of allocating each draw. The native pre/post base captures are pixel-identical at 3456×2160 (Pillow read-only pixel comparison against `fog-runs-native-base.png`). Build and native normal/zoom/reset checks passed. Same-fixture sample: draw callback median/P95 2.271/2.458 ms, wall frames 14.67/18.04 ms, max 31.06 (`playtests/reused-geometry-native-performance.log`). Compared with the immediately preceding fog-batched run, these timings are essentially unchanged/noisy, including a worse wall-frame P95. Keep this as removal of avoidable allocations, not evidence of another FPS gain. Stable 60 fps remains unproven; archives predate these rendering changes.

### Complete frame-interval accounting

The dense native audit now times successive `FramePostDraw` callbacks instead of only the
measured update, so fixture restore, reporting, collection and scheduling are inside the
interval; fixture restore/report frames are reported separately from ordinary gameplay frames,
and every ordinary interval above 33.3 ms is listed with its frame index. A focused five-minute
native 4K run of 18,000 frames recorded no ordinary interval above 33.3 ms (median 16.66 / P95
18.53 / max 33.31 ms); an earlier identical run that lost window focus recorded a 1196.51 ms
stall and a shift to a ~12 ms pacing regime, which the new environment line attributes to the
window/OS state rather than game load. See `playtests/dense-endurance.md`. Large-theater
pathfinding is measured separately in `playtests/large-map-routing.md`; this interval work does
not close the stable-60-fps or model-concurrency gates.

### Per-frame allocation by drawing phase

The dense workload's main thread allocates about 136 KB per frame, which produces roughly one
generation-0 collection per second. `--profile-allocations` splits that by phase and
`--profile-unit-draw` splits the unit loop by unit kind, and a `--alloc-probe` micro-measurement
settles which temporaries actually allocate. Measured on the native dense fixture, focused at
60 Hz, 3840 × 2160, 1800 frames:

| Phase | KB per frame before | after |
|---|---:|---:|
| `_Process`: simulation and AI | 37.7 | 37.7 |
| `_Process`: UI updates | 35.6 | 35.9 |
| `_Draw`: total | 73.5 | **32.4** |
| `_Draw`: unit loop | 60.4 | **28.7** |
| `_Draw`: fog and minimap | 1.6 | 1.6 |
| **ordinary frame, total** | **136.3** | **106.0** |
| generation-0 collections per 1800 frames | 28 | 22 |

The probe found that `new Color("172b33")` and `new Color(r,g,b)` allocate **0 bytes**, while a
six-element `Vector2` array costs **72 bytes** — so hex-parsed colours, of which the drawing code
uses 167, were never the problem, and the inline vertex arrays were. Per-kind profiling then put
almost all of the unit-loop allocation on one kind:

| Kind | Bytes per instance before | after | KB per frame before | after |
|---|---:|---:|---:|---:|
| Tank | 2267 | **360** | 33.7 | **5.4** |
| Tidebreaker | 672 | 384 | 7.9 | 4.5 |
| Kestrel | 256 | 256 | 7.5 | 7.5 |
| Sentinel | 328 | 328 | 4.0 | 4.0 |
| Hornet | 112 | 112 | 2.3 | 2.3 |
| Shipyard | 1536 | 1536 | 1.5 | 1.5 |

Two changes were kept, both allocation-only: `DrawProjectedQuad` reuses its vertex and colour
arrays instead of allocating two per call (a tank draws about fourteen projected faces per frame),
and the tank's rail, deck and barrel polygons reuse instance vertex arrays instead of inline
array literals.

**Pixel identity is the bar for a drawing change, and it was checked.** Two runs of the same build
produced byte-identical captures. Against the pre-change build, the three native captures
(`camera-render-base`, `-zoom`, `-reset`, 3840 × 2160) are pixel-identical with these two changes.
A third change — caching each hull face's `Geometry2D.TriangulatePolygon` result, worth another
360 bytes per tank — was implemented and measured, then reverted: it left 289 pixels different in
the zoom capture and 69 in the reset capture, because an oblique face can triangulate differently
per projection. The project's precedent is pixel-identical drawing changes, so only 1.2 KB per tank
of the 1.9 KB available was taken.

The same focused run also closed the collection-attribution gap in
`playtests/dense-endurance.md`: at 60 Hz, 22 of 1791 ordinary intervals contained a generation-0
collection, their worst interval was 21.75 ms, and no ordinary interval reached 33.3 ms. Garbage
collection remains a bounded ~1 ms-scale cost, not the frame tail.

Evidence: `playtests/draw-alloc-final.log`, `playtests/draw-alloc-pixel.log` and
`playtests/dense-endurance.md`.

### Per-frame allocation in the UI phase

The same profiling splits the UI update phase, which held the next largest share. `UpdateEconomyUI`
was 34.9 KB of the 35.6 KB:

| Part of `UpdateEconomyUI` | KB per frame before | after |
|---|---:|---:|
| layout, sidebar selection and header text | 3.3 | 3.3 |
| train catalog buttons (11) | 18.8 | 12.0 |
| build catalog buttons (10) | 12.1 | **1.8** |
| details, queue, network and feed text | 0.7 | 0.7 |
| **whole UI phase** | **35.6** | **18.5** |

Every frame rebuilt all 21 catalog buttons — button text, accessibility name, compact status label,
modulate colours and a tooltip string, plus six constant paragraphs appended to some tooltips —
although their text only changes when the underlying status changes. The catalog now caches the
last applied status per button kind and skips the rebuild while it is unchanged. The build loop's
per-button `Where(...).OrderBy(...).FirstOrDefault()` query over every unit became one pass that
picks the least-constructed unit per kind, the train loop's `Queue.FirstOrDefault()` became an
index read, and a pause toggle forces one full refresh because the unavailable styling depends on
suspension as well as on the text — a gap the first version of this change had.

Verification: two runs of the same build are pixel-identical, and all three native captures with
this change are pixel-identical to the previous build, so no label, colour or tooltip moved.

Across this work an ordinary frame's main-thread allocation fell from **136.3 KB to 81.4 KB**
(drawing 73.5 → 32.4, UI 35.6 → 18.5, simulation and AI 37.7 unchanged) and generation-0
collections fell from 28 to 20 per 1800 frames. In the focused runs no ordinary interval reached
33.3 ms; the 20 collection intervals had a worst interval of 16.79 ms, so collection remains a
sub-millisecond-scale cost rather than the frame tail. The remaining shares are simulation and AI
37.7 KB, drawing 32.4 KB (28.7 of it the unit loop) and UI 18.5 KB.

Evidence: `playtests/alloc-ui-before.log`, `playtests/alloc-ui-after.log` and
`playtests/draw-alloc-final.log`.

## Terrain relief and ground-detail cost

Command: `Godot --path . -- --camera-render-audit --native-resolution --render-performance
--profile-allocations` (dense swarm fixture: 64 drones, 24 ground units, two cores, quiet audio,
focused window, 3456×2160 content, 180 measured frames). The terrain pass now draws, per frame:
roads as a bed plus two ruts per segment, viewport-culled patch decals (cap 280) and, only at
1.2× or closer, fine speckle (cap 900), a cast shadow for every merged plateau run, and plateau
bodies interleaved with the units.

Measured with the change in place: ordinary frame interval **median 16.67 ms / P95 16.82 ms /
maximum 17.15 ms** with **zero** ordinary intervals above 33.3 ms; `Main._Draw` callback
**median 4.151 ms / P95 4.615 ms / maximum 6.511 ms**; mean per-frame allocation on the main
thread 41.4 KB; one generation-0 collection in 180 ordinary frames. Draw phase means inside the
unit pass were water 0.000, units 1.555, effects/fog 0.457, labels 0.034 ms.

The previous measurement of the same fixture in this document recorded a draw callback of
2.271/2.458 ms median/P95 before the terrain layer existed, so the layer costs roughly 1.9 ms of
CPU submission at 4K. The frame interval is unchanged because this sample is vsync-bound at 60 Hz
(P95 16.82 ms), and the callback remains far below the 16.67 ms budget. This is one short native
sample on one map and one machine: it is not a promise of headroom on larger maps, in hybrid
matches, or on other hardware. All ten maps were captured at the opening, developed-base and
overview zooms in the same native session (`EXPANDED_MAP_RENDER_OK 10 maps`), with 44 merged
plateau runs and 6–76 shoreline runs per map.

Evidence: `playtests/terrain-perf.log` for the timing sample and `playtests/terrain-occlusion.log`
for the ordering fixture. Running the audits with `--capture-dir` writes the ten-map captures and the
two occlusion frames under `.build-cache/`; those images are regenerated rather than committed.

## Cell-height terrain cost

Same dense native fixture as above (`--camera-render-audit --native-resolution --render-performance`,
focused 4K, 180 samples), re-measured after terrain gained a per-cell height field and scree ramps. The
fixture map now submits 6 merged plateau runs (2 of them raised to level 2) and 4 scree cells instead of
the previous flat runs: `Main._Draw` callback median **4.193 ms** / P95 **4.900 ms** / maximum 8.998 ms,
against 4.151 / 4.615 / 6.511 ms before the change. Ordinary frame interval median **16.68 ms**, P95
**16.86 ms**, maximum **17.10 ms**, with **zero** intervals above 33.3 ms — the sample remains vsync-bound,
so the extra ~0.04 ms of median submission is not visible in frame pacing. Evidence:
`playtests/height-perf.log`.

## Pathfinding at the unit cap

`--routing-benchmark --routing-units=64` (the game's per-team mobile cap) measures whole-army long-range
re-orders on every large theater. A single path costs 0.15–0.53 ms median and expands about **1621 cells
for a 103-cell route** on the largest map — the Manhattan heuristic ties across open ground — so issuing
sixty-four of them inside one tick used to cost **33.7 ms, 101% of a 30 Hz step**.

Two changes came out of that measurement. The flat search reuses one priority queue instead of allocating
one per path, which cut allocation from 14 KB to 2.3 KB per order with the heap implementation and
insertion order unchanged, so routes are identical. And whole-army orders are now served from a per-tick
budget of eight path computations: the order itself costs 1.0–2.7 ms, drains over eight ticks, and the
**worst single tick is 5.9–11.6 ms** cold and 4.3–7.5 ms sustained (one 17.6 ms outlier), so the worst step
seen anywhere is **17.6 ms — 53% of the budget** instead of 101%. A faithful hierarchical search was also
implemented and measured; it is **worse** on these open maps (22.8–48.4 ms per burst) and stays off by
default. See `docs/NEXT_STEP_PLAN.md` workstream D, with evidence in
`playtests/routing-flat-at-cap.log`, `playtests/routing-hierarchical-at-cap.log` and
`playtests/routing-burst-smoothed-at-cap.log`.

## Eight-way movement with straightened routes (opt-in)

Movement was four-way: the search could only step along the axes, so a plan came back as a staircase of right
angles even across open ground and the route a player saw drawn was a grid. Diagonal steps now cost sqrt(2), the
heuristic is the octile distance rather than Manhattan, and a diagonal is only offered when both orthogonal
neighbours can be entered, so nothing slips between two blocked tiles or cuts a cliff corner. Every route is then
straightened - each waypoint the furthest reachable one can see is dropped - which leaves a handful of long
segments crossing exactly the same safe cells. The hierarchical planner's local search changed from a
breadth-first search to a Dijkstra for the same reason, and its validation and the routing benchmark now accept
a diagonal step under the same corner rule.

Following the shorter line would hand every unit free distance: a staircase is longer than the straight line
between its ends, so the same speed arrives early. The movement step therefore scales by the segment's
Euclidean-over-Manhattan ratio, which makes the travel time of each segment equal to the grid route it replaced -
an axis leg is unchanged, a 45-degree leg is walked at 1/sqrt(2). Airborne movement is straight-line already and
is not scaled.

**That equalises time, not ground, and the match still changes.** A straight line crosses different cells than the
staircase did, so vision, blocking and interception all differ along the way. Measured with the switch on, the
39-match suite fails two of its own thresholds: the scripted-player Standard median is 1242s against a 420-780
band and the spawn-slot 0 win share is 75% against 35-65%. So the switch ships off, the settings dialog carries it
("Eight-way movement"), `--eight-way-movement` forces it for an audit run and `--grid-movement` forces the
classic behaviour.

An earlier measurement in this file claimed the suite was identical match for match with eight-way on. **It was
wrong, and how it was wrong is worth keeping.** `--playtest-suite` returns from `_Ready` before the movement flags
were parsed, so `--eight-way-movement --playtest-suite` ran four-way and was compared against a four-way baseline:
39 identical matches from two runs of the same mode. The flags are now read before any audit's early return. The
lesson is the one this file keeps repeating - a measurement has to be shown to be *of the thing it claims*; a
green result from the wrong configuration is worse than no result.

Straightening is a description change rather than a route change, so the checks that used a waypoint count as a
stand-in for distance were rewritten to measure travelled distance (`Simulation.PathLength`) or to verify the
contract a straightened route actually makes (`Simulation.PathStepClear`, which samples every cell a segment
crosses for terrain, height and the corner rule). Five were measuring the description: the hierarchical route
comparison, the expanded-map and large-map approach distances, the sea crossing and the fleet reachability. One
was a real four-way assumption: the queue test's wall was only a barrier while movement was four-way, so its
target is now enclosed outright.

In eight-way mode the routing benchmark improves, because the Manhattan heuristic it blamed for tying across open
ground is gone. At the 64-unit cap (`--routing-benchmark --routing-units=64 --eight-way-movement`):

| Measure | Four-way | Eight-way |
|---|---:|---:|
| Cells expanded for one long route | ~1621 for a 103-cell route | 161-1256, most maps 800-1000 |
| Order cost, worst single path | 0.15-0.53 ms median | 0.31-0.83 ms for the whole order |
| Worst drain tick | 5.9-11.6 ms cold, one 17.6 ms outlier | 2.4-12.3 ms |
| Route description | one waypoint per tile (103) | 2-6 segments per route |

`PathShapeTests` checks both contracts: with grid movement selected a route steps one tile along the axes, and with
the switch on an open ten-tile diagonal comes back as two waypoints, a blocked corner is not cut, a wall gap is
kept, and the straightened route measures close to the straight line. `--self-test` is TESTS_OK 2455 in both modes.

## The drawn order route no longer turns square corners

A plan is drawn through the centres of the tiles the unit will walk, so every turn between two legs was a right
angle and a route read as a rectangle even though its long runs were already straight. Each interior corner is now
replaced by a short quadratic fillet (at most fourteen pixels, and never more than 45% of the shorter adjacent
leg), so the unit still walks through the corner and the line only cuts across the last fraction of a tile. The
line is also two pixels wide at a slightly higher alpha, because at 1 px and 45% it was hard to read against dark
terrain at normal zoom. This is a drawing change only: the route, the simulation and the balance are untouched,
and it is what a player sees by default.

The harness gained a second queued leg so the capture shows a corner at all - the first version ordered a single
leg whose route left the frame, which is why the rounding could not be seen in the picture that was supposed to
show it.

## Current isolated coastal match (30f19e2)

A full native 4K Tempest Coast match on Apple M3 Pro completed with 53 peak mobile units and four naval units. Median frame interval was 16.66 ms and P95 17.08 ms; raw maximum 1659.64 ms includes synchronous audit screenshots. All four intervals above 33 ms are recorded and discussed in [the run report](playtests/m4/native-coast-performance.md). This is local-rules battle evidence, not full-cap or model-concurrent certification, and it predates the final exported candidate.

## Per-unit draw submission: measured, and batching the soldier rejected

The twenty-minute six-way run fails its frame target, and the retained data attributes it to one phase: the unit
pass. `Main._Draw` submission runs 24.5-31.6 ms across that run and the unit pass is 15.8-22.4 ms of it, five to
ten times any other phase, while the engine's own render CPU stays at 3.5-4.2 ms. The cost is therefore C#
command construction, not the GPU.

`--unit-draw-benchmark` freezes 384 mixed mobile units on screen (96 each of rifle, rocket, tank and artillery,
a third of them moving) with the simulation paused and the camera fixed, and reports the draw callback, the
engine's draw-call count and the per-unit cost of each kind. Three rounds on the current Mac, 3840x2160:

| Kind | us per unit drawn | share of the unit pass |
|---|---:|---:|
| Rocket team | 20.8 | 28% |
| Rifle squad | 20.7 | 27% |
| Tank | 10.4 | 14% |
| Artillery | 9.4 | 12% |
| Command core | 28.8 | (two of them) |

The cost is almost exactly 0.9 us per renderer command: a rifle squad submits twenty-one antialiased line
strokes, a tank two textures and six strokes. This contradicts the earlier note in the long-run review that
pointed at tank drawing first - a tank costs half what a soldier costs, and rifle and rocket together are over
half the pass. The counts are also flat across the 10, 60, 180 and 1200-second runs, so per-unit submission does
not grow with match length; the growth that run reported has another cause and needs a fresh measurement.

**The obvious fix was tried and measured slower.** Folding the armour plates and every stroke into one
`CanvasItemAddTriangleArray` per soldier cuts the renderer commands per unit from about twenty-three to three
and the engine's draw calls from 2043 to 1656, and it is still slower:

| Variant | draw callback mean | Rifle squad | Rocket team | draw calls |
|---|---:|---:|---:|---:|
| Baseline, one `DrawLine` per stroke | **7.15-7.40 ms** | **20.7 us** | **20.8 us** | 2043 |
| One triangle array, feathered edges | 8.00-8.76 ms | 22.8 us | 23.6 us | 1656 |
| One triangle array, no feather | 7.31-9.23 ms | 22.0 us | 22.4 us | 1656 |

The renderer marshals the arrays at their full length, so a hand-built submission pays per vertex what the
built-in antialiased line does not; removing the per-unit slice allocation and trimming the buffers to their
exact length did not close the gap. The change is reverted and only the benchmark is kept, on the same principle
as the hierarchical pathfinder and the minimap command consolidation: a measured negative result is worth
retaining, and a tool that makes the next attempt comparable is worth more than an unverified "fewer commands".

What the measurement leaves as the next lever is fewer strokes rather than cheaper ones: a zoom gate on the
sub-pixel detail strokes, the same way terrain speckle is gated at 1.2x, which removes commands without adding
vertices. The harvester renderer is the other outlier at 36-67 us per unit, two to four times a soldier.

## Zoom-gated soldier detail, and what it is worth

Fewer strokes rather than cheaper ones is the lever the batching result left, so the rifle squad and the rocket
team now drop their fine strokes below `battleZoom` 1.0: the recessed faceplate, the chest seam, the two knee
lights and the faction weapon furniture. The gate is the same idea as terrain speckle at 1.2x, set lower
because these strokes carry silhouette information rather than texture noise, and it is opt-out at every zoom at
or above the gate - the drawing is the original code path, command for command, not a redrawn approximation.

Measured on `--unit-draw-benchmark --unit-draw-zoom=0.6`, two runs per side, back to back so system load cannot
drift between them:

| Zoom 0.6 | Draw callback (median) | Rifle squad | Rocket team |
|---|---:|---:|---:|
| Before | 7.97 ms | 22.7 us | 23.0 us |
| After | **7.31 ms** | **20.5 us** | **20.8 us** |

That is 8.3% of the draw callback and about 10% per soldier. The picture is provably untouched where it should
be: at zoom 1.0 the before and after captures are **identical to the pixel** - zero differing pixels over
8.29 million, against a run-to-run noise floor also measured at zero - and the catalog glyph keeps full detail
because it draws through the same entry point with the default zoom.

The honest limit is where this pays. The twenty-minute six-way run opens at roughly `battleZoom` 1.24 on a large
map at 4K, which is above the gate, so this change does not move that run's numbers; it pays when the player
zooms out to watch a large battle, which is the view where the unit pass is largest. Raising the gate to cover
the opening zoom would trade the default view's detail for the same 8% and is not done here. Zoomed out, the
removed strokes are not perceptible: the 0.20% of pixels that differ at zoom 0.6 are interior specks on
soldiers that are twenty pixels tall on screen.

## Canvas label coverage

The canvas-text check measures whatever world labels the drawn frame submits, and it says how many and which
ones, because a frame can legitimately submit very few. It now measures three - a building caption, an ore amount
and the relay caption - after the audit was given a capture order: the relay line is a different canvas colour
and is only submitted while a selected unit is capturing or the relay is contested, so waiting for one would have
left that colour unmeasured. What is still outside the check is named in `docs/ART_DIRECTION.md`: labels that
need a storm, a blackout or a Resonance focus to appear.

## Unit id index and one structure-cell snapshot per tick

Two scans that were invisible at the 64-unit cap grew into the bulk of the simulation phase in a six-owner
match. `Simulation.Get` was a `FirstOrDefault` over every unit, and `TickUnit` calls it once per unit per
tick to resolve its target (a unit with no target scanned the whole list): 147k predicate calls a tick at 384
units. And every ground step's `CanMoveTo` asked `Walkable`, which scanned every unit for a blocking structure
and tested its footprint - two or three times per moving unit, up to seven more inside `TrafficStep` - while
the planner's straightening pass and the crowding pass each rebuilt their own structure-cell set on top.

The roster now carries an id index (`UnitRoster`, the only way the live list is mutated), so `Get` is a
dictionary lookup with the same alive contract. Structure cells are collected once per tick into a shared set
(`CurrentStructureCells`) that movement, route straightening, the planner's blocked stamps and crowd separation
all read. Its validity is exact rather than assumed: the set exists only while `Tick` runs, so commands and
tests that write health or the roster between ticks still see live units; inside a tick it is dropped by every
roster change (the roster's version counter) and by every structure death (`ApplyDamage`, salvage, cancelled
construction, elimination). Structures never move, change kind or revive, so nothing else can change the set.
Diagnostics builds rebuild the set from live units after the unit phase and after volley resolution on every
tick and throw on any difference, so a future way for a structure to appear or die that forgets to invalidate
fails the self-test instead of desynchronising a replay.

Measured with `--participant-stress-audit` (six owners, 192 and 384 protected mobile units advancing on the
relay, 1800 measured ticks, headless Debug assemblies, Apple M3 Pro), baseline and branch alternating, two
rounds each:

| Run | Mobile units | Mean simulation ms per tick | P95 ms | P99 ms | Ticks over 33.3 ms | Allocated over the run |
|---|---:|---:|---:|---:|---:|---:|
| main, round 1 | 192 | 5.33 | 8.36 | 10.34 | 0% | 596 MB |
| branch, round 1 | 192 | **2.69** | 5.33 | 6.21 | 0% | 410 MB |
| main, round 2 | 192 | 5.20 | 8.43 | 9.79 | 0% | 596 MB |
| branch, round 2 | 192 | **2.70** | 5.36 | 6.62 | 0% | 410 MB |
| main, round 1 | 384 | 23.86 | 57.91 | 101.67 | 22.7% | 1091 MB |
| branch, round 1 | 384 | **11.41** | 27.19 | 47.69 | 2.6% | 727 MB |
| main, round 2 | 384 | 14.13 | 20.20 | 26.19 | 0.2% | 1091 MB |
| branch, round 2 | 384 | **6.70** | 11.57 | 13.45 | 0% | 727 MB |

The first round at 384 units ran markedly slower on both builds than the second, so the two rounds are not
pooled; within each round the branch halves the mean simulation step (192 units: 5.3 to 2.7 ms; 384 units:
14.1 to 6.7 ms in the cleaner round) and cuts allocation by a third. Hybrid-AI time is reported separately by
the audit and is unchanged within noise. The **world hash is identical** between builds at both sizes, and
`--skirmish-benchmark --focus-maps` prints the same 38 sample and result lines byte for byte - final unit
positions, health, orders and routes included - so the change is a pure cost reduction with no rule or replay
effect. `--self-test` passes (TESTS_OK 6163) with the snapshot verification active.

This is a headless CPU sample of the simulation phase alone; it says nothing about drawing, which the
twenty-minute six-way run above attributes most of its frame to. The 384-unit path-budget saturation recorded
in `playtests/participant-native-long-run-review.md` is untouched. Evidence:
`playtests/unit-index-structure-cells.log`.

## Hot-path allocations, cached sight and structure culling

Three further cost reductions, each checked for exactness the same way as the index above: `--self-test`
passes (TESTS_OK 6169), `--skirmish-benchmark --focus-maps` prints the same 38 sample and result lines byte for
byte as main, and the six-owner stress audit's world hashes are unchanged at both sizes.

**Per-tick LINQ.** The unit pass, crowd separation, local counterattacks and the economy pass each took a
`Where(...).ToArray()` snapshot of the units every tick, the counterattack, drone-service and office-garrison
passes sorted a filtered copy of the units for every alerted unit, service bay or garrisoned soldier, and
`Supply`, `Demand`, `Efficiency`, `Has` and `MobileCount` - called for every structure shot and every bay - were
LINQ chains. These are now reused buffers and single passes that pick the same element by the same keys
(current target first, then nearest, then lowest id, and so on). Ids are unique, so the `Sort` by id that
replaces the stable `OrderBy` orders identically.

**Cached sight.** `RefreshVision` traced a ray to every cell in every unit's sight radius four times a second.
What a unit sees depends only on its exact position, its radius, whether it flies and the rock layout, so each
unit now keeps the cell list from its last refresh with that key. `Simulation.Rocks` became a `CellSet` that
counts its mutations, which is what makes the cache exact rather than assumed. A unit that has just moved is
evaluated the old way and not cached, so a marching column pays nothing extra; it is cached on the first
refresh it stands still for, which covers structures and parked armies.

Measured on a fixture where it can pay: `--participant-stress-audit` with `--stress-idle` leaves the six armies
standing where they spawn, and `--stress-no-sight-cache` is the paired control in the same build (two
alternating rounds each, quiet machine, hashes identical between the pair):

| Sight cache | Mobile units | Mean simulation ms | P95 ms | P99 ms |
|---|---:|---:|---:|---:|
| off | 192 | 1.61 - 1.62 | 2.59 - 2.62 | 2.93 - 3.07 |
| on | 192 | **1.53 - 1.54** | **1.99 - 2.00** | 2.49 - 2.58 |
| off | 384 | 4.17 - 4.23 | 5.67 - 5.73 | 6.08 - 6.69 |
| on | 384 | **4.12 - 4.15** | **4.85 - 4.87** | 6.70 - 6.77 |

The mean moves little because the refresh runs on one tick in eight; the P95, which is where that tick lands,
drops by a quarter at 192 units and by a seventh at 384. A modest, exact saving, no more.

**Structure culling.** Mobile units were already skipped off screen; every structure was drawn wherever the
camera was. A structure now registers its label obstacle as before and is drawn only when its sprite bounds,
grown by a margin for the shadow, selection ring and charge arcs, intersect the viewport. Native 4K captures are
**byte-identical** before and after: the three `--camera-render-audit --native-resolution` frames and all 138
`--expanded-map-render` frames (46 maps at opening, developed-base and overview zoom, where the opening view has
the far bases off screen). No draw-time sample is claimed for it: the dense fixture is a compact map with every
structure on screen, so it would show nothing, and the twenty-minute six-way run has not been repeated.

Measured with `--participant-stress-audit` after these three changes, quiet machine, two rounds (the index
section's figures are the same fixture before them):

| Run | Mobile units | Mean simulation ms per tick | P95 ms | Allocated over the run |
|---|---:|---:|---:|---:|
| main | 192 | 5.20 - 5.33 | 8.4 | 596 MB |
| id index and structure snapshot | 192 | 2.69 - 2.70 | 5.3 | 410 MB |
| plus these three | 192 | **2.21 - 2.47** | 4.1 - 5.3 | **390 MB** |
| main | 384 | 14.13 - 23.86 | 20 - 58 | 1091 MB |
| id index and structure snapshot | 384 | 6.70 - 11.41 | 11.6 - 27 | 727 MB |
| plus these three | 384 | 7.83 - 8.74 | 21 - 27 | **699 MB** |

At 192 units the mean step falls a further 10-15% and allocation 5%. At 384 units the two rounds sit inside the
spread the earlier rounds already showed (this fixture keeps every unit moving, so the sight cache rarely hits,
and its 384-unit rounds vary by a factor of two between runs on the same build), so **no gain is claimed there
beyond the allocation drop**; the point of these changes is the per-tick allocation and the refresh spike in a
match where most units stand still, which this fixture does not model.

## Path budget that grows with the queue (revision 32)

The fixed eight path computations per tick were measured too small for a six-way match
(`playtests/participant-native-long-run-review.md`): at 384 units the queue stayed saturated and a deferred
request waited about 1.5 s at the 95th percentile. Under revision 32 (`RuleCapabilities.ScaledRepathBudget`,
also on for a quick skirmish with current controls) the tick's budget is eight plus one for every sixteen
requests waiting, capped at twenty-four. The count of waiting requests is world state - saved, restored and
reproduced by replays - so the budget is deterministic; archived worlds keep the fixed eight, and
`PathBurstTests` checks both. This is a rule change, not a pure optimisation: a replay recorded under revision
31 reproduces under 31, but a new match plays differently where a large group re-plans.

`--participant-stress-audit` with `--stress-rules` set to a revision runs the same fixture under that revision and now
reports the deferred-request wait distribution; two alternating rounds each, quiet machine:

| Revision | Mobile units | Mean simulation ms | Ticks over 33.3 ms | Path computations | Wait P50 | Wait P95 | Wait max |
|---|---:|---:|---:|---:|---:|---:|---:|
| 31 | 192 | 1.96 - 2.01 | 0% | 1242 | 0.43 s | 0.80 s | 0.80 s |
| 32 | 192 | 1.96 | 0% | 1012 | **0.23 s** | **0.50 s** | 0.50 s |
| 31 | 384 | 5.45 - 5.63 | 0% | 1416 | 0.77 s | 1.47 s | 1.57 s |
| 32 | 384 | 5.38 - 5.43 | 0% | 1878 | **0.30 s** | **0.73 s** | 0.77 s |

The wait halves at both sizes and the tick cost does not move: the extra searches are paid in ticks that had
room, and no tick crossed 33.3 ms in any round. Hashes are identical between rounds of the same revision and
differ between revisions, as a rule change must. This fixture issues a steady stream of advance orders; a
natural match's queue is lighter, so the gain there is smaller and the frame target of the twenty-minute run
is not addressed by this. Evidence: `playtests/simulation-hot-paths.log`.

## The twenty-minute six-way native run, repeated

`--participant-native-stress=1200` (384 protected ground units, six owners, 3840×2160 fullscreen, VSync, rules
only) was run back to back on the build before any of this work (`4ab811d`) and on the current one
(`9fe9546` plus the audit switches), on the same machine, the same afternoon. Both runs lost window focus
almost at once (focused 0.06% of the time in each), so they are comparable with each other but not with the
focused 94% run in `playtests/participant-native-long-run-review.md`, which was also on other hardware. World
hashes differ between the two because the fixture runs in real time (the tick counts differ) and the new build
plays under revision 32.

| Build | Frames in 1205 s | Mean frame ms | P95 ms | P99 ms | Frames over 33.3 ms | Simulation step ms | Unit phase ms | Crowding ms | Route wait P95 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| before, 4ab811d | 28,258 | 42.47 | 58.49 | 62.38 | 87.9% | 15.13 | 11.71 | 2.65 | 1.47 s |
| after, 9fe9546 | 49,659 | **24.17** | **30.47** | 44.50 | **3.6%** | **6.21** | **2.75** | 2.85 | **0.73 s** |

The frame time halves and the 30 FPS target (P95 under 33.3 ms) that the earlier review recorded as failed is
**met in this unfocused sample**, with 3.6% of frames over the line against 87.9%. The whole of the gain is in the
simulation step, almost all of it in the unit phase - the target lookup and the structure scan the index and
snapshot sections describe - while per-unit draw submission is unchanged (tank 9.1 to 7.5 µs, soldier 6.2 µs
either way) and crowd separation is now the largest remaining simulation phase at 2.85 ms. Two sample limits
stand: the run was unfocused, so a focused repeat (`TODO.md` PERF-01) is still owed before the gate is called
passed, and the maximum frame (189 ms) is unchanged, so the worst single frame has another cause. Raw results:
`playtests/native-long-run-2026-10-19-before.json` and `playtests/native-long-run-2026-10-19-after.json`; summary in
`playtests/simulation-hot-paths.log`.

### Second ground run and the mixed sea/land/air fixture

Two more twenty-minute runs on the same build, the same evening, with a script re-activating the window every
three seconds. The audit's own focus sampling still recorded the window as focused for under 1% of frames in
both (the desktop session that drives these runs takes focus back), so **a focused sample remains owed** and the
rows below are unfocused like the pair above; what they add is a repeat of the ground fixture and the first
measurement of the mixed fixture (`--stress-map=27 --stress-mixed`: 96 air, 48 sea and 240 ground units).

| Fixture | Frames in 1205 s | Mean frame ms | P95 ms | P99 ms | Max ms | Frames over 33.3 ms | Simulation step ms | Crowding ms | Unit phase ms |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| ground, 384 units (repeat) | 51,803 | 23.17 | **27.37** | 38.07 | 156.6 | **1.6%** | 6.01 | 2.75 | 2.67 |
| mixed map 27, 384 units | 36,248 | 33.11 | **39.35** | 82.98 | 404.2 | **25.2%** | 9.69 | 4.85 | 3.15 |

The ground repeat lands where the first run did (P95 27.4 against 30.5 ms, under the 33.3 ms line). The mixed
fixture does not: a quarter of its frames exceed 33.3 ms, its simulation step is 9.7 ms, and crowd separation
(4.85 ms, nearly double the ground figure - ships and aircraft add their own passes), world systems (1.66 ms)
and the computer director (1.20 ms) are the phases that grew. Per-unit draw submission is unchanged at 6-7 µs
for every mobile kind, so the mixed shortfall is simulation cost, with crowding the first thing to measure
next. Raw results: `playtests/native-long-run-2026-10-19-ground-2.json` and `playtests/native-long-run-2026-10-19-mixed.json`.

## Crowd separation: one sorted neighbourhood per bucket

The mixed run above left crowd separation as the largest simulation phase, so `--participant-stress-audit`
gained the native audit's mixed fixture (`--stress-map=27` with `--stress-mixed`: 96 air, 48 sea, 240 ground
units advancing on land and water nearest the relay) and a split of the crowding phase into neighbour gathering
and the pair loop. It reproduces the native breakdown: 4.7 ms of crowding per step, half of it gathering.

The separation pass visits units in id order and, for each, every unit within two buckets of its current
position, in id order; it gathered those twenty-five buckets into a list and sorted it again for every unit.
Every unit standing in the same bucket sees the same twenty-five buckets, so the gathered, sorted list is now
kept per bucket key until the buckets are rebuilt, the pair loop starts at the first higher id by binary search
instead of skipping lower ids one by one, and the three later passes - which only ever move pairs of solid
vehicles - build their buckets from solid vehicles alone, which drops only pairs those passes skipped. The
visiting order and every pair considered are unchanged, and the world hash is identical (two rounds each,
`--stress-rules=32`, quiet machine):

| Crowding pass | Mobile units | Mean simulation ms | P95 ms | Crowding ms | of which gather | of which pairs |
|---|---:|---:|---:|---:|---:|---:|
| before | 240 ground + 96 air + 48 sea (capacity 32) | 2.71 - 2.72 | 2.89 - 2.90 | 1.33 | 0.64 | 0.64 |
| after | same | **2.26 - 2.28** | 2.40 - 2.42 | **0.86 - 0.89** | 0.26 | 0.54 - 0.57 |
| before | 384 (capacity 64) | 9.41 - 9.47 | 10.59 - 10.64 | 4.72 - 4.75 | 2.25 - 2.29 | 2.36 |
| after | same | **7.41 - 7.50** | 8.53 - 8.69 | **2.64 - 2.77** | 0.79 | 1.74 - 1.87 |

Crowding costs 44% less at 384 units and the whole step 21% less. The pair loop is now the larger half; a
tighter gather radius would shrink it further but is not provably exact (units drift inside a pass while the
buckets stand), so it is left alone. The mixed fixture also allocates about four times what the ground one does
(2.8 GB against 0.7 GB over 1920 ticks), which this change does not touch and which is the next thing to profile.

The mixed twenty-minute native run was then repeated with this change (same conditions as the first, still
unfocused): mean frame **33.11 to 29.63 ms**, P95 **39.35 to 34.46 ms**, frames over 33.3 ms **25.2% to 7.9%**,
simulation step 9.69 to 7.67 ms with crowding 4.85 to 2.84 ms; the ground fixture's hashes at both sizes are
unchanged under revision 32, `--self-test` is TESTS_OK 6169 and the focus-map skirmish output is still
byte-identical to main. The mixed fixture now misses the 33.3 ms line by about a millisecond at the 95th
percentile; the unit phase (3.15 ms), world systems (1.65 ms) and the fixture's four-fold allocation rate are
what is left. Raw result: `playtests/native-long-run-2026-10-19-mixed-2.json`.

## The computer director's site scan

With crowding halved, the per-phase allocation report that `MeasureStepPhase` now emits (`alloc:<phase>`, in
kilobytes) pointed at the next cost in the mixed fixture: it allocated four times what the ground fixture did,
almost all of it in the director's construction scan, which also ran 17.9 ms per call - a spike every few
ticks that set the fixture's worst tick (112 ms) and its P99. The scan walks every cell inside the owner's
construction areas in distance order and asks `Build` at each until one succeeds. Each ask repeated the
owner-level requirement (credits, prerequisite, core: a pass over the units) and then, for the footprint test,
re-enumerated the footprint for every unit, and for the spacing test scanned every unit again.

Three exact changes. The owner requirement is established once per scan - it cannot change until a build
succeeds, which ends the scan - and when it is unmet (only a Sentinel reaches the scan that way) the scan stops
at the first legal site, since that reservation was its only remaining effect. The footprint is listed once per
site. And for the duration of the scan the live units are indexed by four-cell bucket with their roster index
and standing ground units by exact cell; every separation threshold is below four cells, so the nine buckets
around a site hold every unit that can block it, and the earliest roster index among them is the unit the
roster scan would have found, which keeps the player-facing message identical. The index exists only inside
the scan, during which nothing moves, spawns or dies; the player's placement preview still scans the roster.

| Mixed fixture, 384 units | Mean simulation ms | P99 ms | Max ms | Director ms per tick | Construction scan ms per call | Allocated over the run |
|---|---:|---:|---:|---:|---:|---:|
| after the crowding change | 7.41 | 11.25 | 181.7 | 1.29 | 17.93 | 2835 MB |
| plus owner requirement once per scan | 6.98 | 11.12 | 111.8 | 0.82 | 11.10 | 810 MB |
| plus the placement index | **6.17** | **11.05** | **26.8** | **0.16** | **1.48** | 811 MB |

World hashes are identical at both sizes through all three rows. The ground fixture under revision 32 now
runs 4.6 ms per step (from 5.4 before the crowding change).

The mixed twenty-minute native run after the director change (unfocused, as before): mean frame 29.63 to
29.15 ms, P95 34.46 to 34.50 ms, 7.9% of frames over 33.3 ms either way, worst frame 389 to 171 ms, simulation
step 7.67 to 7.13 ms. The frame P95 did not move because the simulation is no longer what fills the frame:
the once-a-second trace puts process (simulation and UI) at a median 8.5 ms, draw submission at 12.6 ms (units
5.7, effects and fog 3.1, terrain 2.0, economy panel 1.0, minimap 1.1) and the engine's render CPU at 2.0 ms,
with vsync on top. What is left of the mixed shortfall is drawing. `--self-test` TESTS_OK 6169, focus-map
skirmish output byte-identical to main, ground hashes under revision 32 unchanged. Raw result:
`playtests/native-long-run-2026-10-19-mixed-3.json`.

## Where the mixed frame goes, and the contact shadow

With the simulation at 7 ms the mixed frame is drawing-bound, so the native stress audit now splits the
effects phase and the unit pass by group (`FrameMetrics.effectDrawTotals`, reported as
`effectDrawingIncludingWarmup`). Ninety-second mixed samples at 4K, unfocused, per frame:

| Group | ms per frame | What it is |
|---|---:|---|
| unit pass: plateau bodies flushed between units | 2.53 | map 27 has 9,681 merged plateau runs and the whole map is on screen at the fixture's zoom |
| unit pass: contact shadows | **2.20 → 0.26** | one diamond per unit, two per structure; primitive accepted (see below) |
| weapon feedback | 1.61 | every live tracer; the fixture keeps 384 protected units firing |
| fog and minimap | 0.85 | 384 minimap markers each frame |
| sites and powers | 0.45 | |
| unit pass: bodies | 0.35 | the drawn units themselves |
| everything else in the unit pass and effects | < 0.3 | |

The per-kind figures earlier in this file (a tank at 7-9 µs) were measured from before the shadow to after
the body, so most of what they counted was the shadow: one `DrawColoredPolygon` per unit at about 5.7 µs.
Two cheaper submissions were measured. An explicit triangle array with the two triangles Godot's ear clipping
returns for a diamond (3-0-1 and 1-2-3, the same for every non-degenerate size and position) goes through the
polygon command `DrawColoredPolygon` ends in and costs exactly the same, so the cost is the polygon command
itself, not the triangulation. A four-point primitive (`DrawPrimitive`) costs 0.7 µs, but it rasterises the
quad's shared edge differently: 179 of 1,024,000 pixels along shadow diagonals differ in one expanded-map
capture (the three camera frames and the other 137 expanded frames differ in the same way, by edge pixels
only). That is a departure from the pixel-identical bar every other drawing change in this file met, and it
was **accepted as such on 2026-10-19**: the diamond is now a primitive, and the before/after captures are kept
as the record of what changed rather than as proof that nothing did. The plateau flush is terrain cost that
happens to be interleaved with units; the next exact step there would be caching the projected run vertices
while the camera is still.

### Mixed run with primitive shadows, and the first mostly focused sample

The mixed twenty-minute run was repeated with the primitive shadow, and for the first time the window kept
focus for most of it (88% of frames; the audit's own sampling):

| Mixed, 384 units | Frames in 1205 s | Mean frame ms | P95 ms | P99 ms | Frames over 33.3 ms | Unit pass ms | Shadows ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| polygon shadows, unfocused | 41,170 | 29.15 | 34.50 | 47.68 | 7.9% | 5.4 | 2.2 |
| primitive shadows, 88% focused | 46,989 | **25.54** | 36.38 | 55.83 | 7.8% | **3.7** | **0.27** |
| of which focused frames | 41,355 | | 36.70 | 55.75 | 8.1% | | |
| of which unfocused frames | 5,620 | | 33.83 | 51.37 | 5.7% | | |

The mean frame improves by the shadow saving, but the focused tail is wider than the unfocused one: with the
window in front the fixture draws 14% more frames and its 95th percentile sits at 36.7 ms, so **the mixed
fixture does not meet the 30 FPS gate under focus** either. Its unfocused frames in the same run (33.8 ms)
match the earlier unfocused runs. Simulation is 7.5 ms per step; of the 12 ms of drawing, the plateau flush
(2.65 ms, 9,681 runs) and tracers (1.7 ms) are the next largest groups. Raw result:
`playtests/native-long-run-2026-10-19-mixed-4.json`.

### Ground run with primitive shadows, 70% focused

The ground fixture (384 units, the twenty-minute run the earlier review failed at P95 66.6 ms) was repeated
on the same build with the window focused for 70% of its frames:

| Ground, 384 units | Frames in 1205 s | Mean frame ms | P95 ms | P99 ms | Frames over 33.3 ms | Simulation step ms | Unit pass ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| before all of this work, unfocused (4ab811d) | 28,258 | 42.47 | 58.49 | 62.38 | 87.9% | 15.13 | - |
| primitive shadows, 70% focused (c229f02) | 76,718 | **15.64** | **19.99** | 25.21 | **0.1%** | 5.60 | 1.15 |
| of which focused frames | 53,365 | | 20.43 | 25.53 | 0.12% | | |
| of which unfocused frames | 23,317 | | 18.63 | 23.21 | 0.09% | | |

Focused or not, the ground fixture now sits well inside the 33.3 ms line: P95 20.4 ms on its focused frames
against the 66.6 ms the review recorded (on other hardware) and 58.5 ms on this machine before the work. Two
frames of about 1.2 s (one in each focus state) are the run's maximum and are the only frames over 100 ms;
they coincide with the window transitions the audit logs and are not a per-frame cost. Raw result:
`playtests/native-long-run-2026-10-19-ground-3.json`. The mixed fixture remains the open case (P95 36.7 ms
focused), with the plateau flush and tracers as the next drawing costs and crowding and the unit phase as the
next simulation costs.

## Plateau bodies: project the runs once per world

The textured plateau body of an atlas map is static. Its projected corners (`Project` is camera-free; the
camera is the canvas transform), its surface heights, its texture coordinates and the silhouette bounds the
cull test uses depend only on the map, the elevation field and the coast smoothing, yet all of it was
recomputed for every run on every frame: 9,681 runs on map 27, 2.5 ms a frame interleaved with the unit pass.
They are now computed once per world by the same expressions (`EnsureMesaScreen`, keyed on the world, the run
array and whether the coast vertices are prepared) and the batch takes the prepared corners and texture
coordinates, so the submitted vertices are the same values. Ninety-second mixed sample, 100% focused:
plateau flush 2.5 to 1.1 ms a frame, unit pass 3.5 to 2.2 ms; the remaining 1.1 ms is the per-run cull test
and the batch copy for nine thousand runs. The twenty-minute run and the capture comparison are recorded
below.

## The director spike: six owners in one tick, and the shipyard probe

The twenty-minute mixed run with the plateau cache (100% focused) still measured P95 40.1 ms, and the
once-a-second trace said why: draw submission was steady at 9-12 ms, but the process callback reached
135-334 ms for minutes at a time. Grouping the callback (`process*` in `effectDrawingIncludingWarmup`) put all
of it in the simulation, and the step phases put it in the computer director: `computerDirector` reached
294 ms in one tick while no sub-phase of a single owner's turn exceeded 27 ms. All six computer owners share
the same director interval from the same start, so their turns land in the same tick, and the tick costs six
turns at once. Timing each planning step inside a turn found the cost: `PlannedShipyard` probed every
candidate site in the owner's construction areas with the un-indexed site check on every turn, 14 ms per owner
on a coastal map. It now runs inside the same placement index as the construction scan, and `Shoreline` no
longer allocates a direction array per call. Hashes are identical (headless mixed fixture at both sizes).

Five-minute mixed samples, 4K, process callback from the once-a-second trace:

| | Simulation step max | Director tick max | Shipyard probe per owner | Trace frames with process over 80 ms | Frame P95 |
|---|---:|---:|---:|---:|---:|
| before | 150-174 ms | 144-166 ms | 14.1 ms | 43 of 296 | 27.7-28.8 ms |
| after | **26.9 ms** | **21.1 ms** | **0.7 ms** | **0** | 27.7 ms |

The six synchronised turns still cost up to 21 ms in one tick; staggering them by owner would spread that,
but it changes when each computer acts and so belongs behind a rule revision, which this does not do. A
caveat on the allocation report: the first phase measured inside a tick absorbs whatever the frame allocated
between ticks (drawing and interface), so `alloc:hybridStandby` is a frame figure, not that phase's own.

### Mixed run after the plateau cache and the shipyard probe

| Mixed, 384 units | Frames in 1205 s | Mean frame ms | P95 ms | P99 ms | Max ms | Frames over 33.3 ms | Simulation step mean / max | Director tick max |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| primitive shadows, 88% focused | 46,989 | 25.54 | 36.38 | 55.83 | 420.9 | 7.8% | 7.5 / - | - |
| plateau cache, 100% focused | 45,927 | 26.13 | 40.10 | 60.88 | 361.6 | 11.1% | 8.0 / 305 | 294 |
| plus the shipyard probe, unfocused | 56,900 | **21.09** | **28.38** | 33.99 | 96.9 | **1.2%** | 6.7 / **32.6** | **23.0** |

With the director spike gone the mixed fixture meets the 30 FPS line in this sample: P95 28.4 ms, 1.2% of
frames over 33.3 ms, worst frame 97 ms (from 362-421). This run lost focus throughout, like the early ones,
so a focused mixed repeat is still owed before the gate is called met under focus; its focused predecessors
drew 14% more frames with a wider tail. `--self-test` TESTS_OK 6169, focus-map skirmish output
byte-identical to main, ground hashes under revision 32 unchanged, the 141 native captures byte-identical
across the plateau cache. Raw result: `playtests/native-long-run-2026-10-19-mixed-5.json`.

A repeat of the same run (`playtests/native-long-run-2026-10-19-mixed-6.json`, also unfocused) measured mean
20.77 ms, P95 27.97 ms, P99 33.21 ms, 1.0% of frames over 33.3 ms and a worst frame of 100 ms, so the
previous row is reproducible. Both repeats lost focus for the whole run; the focused mixed sample is still
owed, and on the evidence of the earlier focused runs (14% more frames, a wider tail) it should be expected to
land a few milliseconds above these figures.

A third run, with a script re-activating the Godot window every two seconds, measured mean 21.23 ms, P95
28.49 ms and 1.2% of frames over 33.3 ms, again at 0% focus: another application on this desktop (System
Events names `ScreenAstrologer` as the frontmost process) takes focus back within a second of Godot being
brought to the front, so the focused mixed sample cannot be taken by this automated session and has to be run
by hand with that application quit. That run also recorded one 300 ms simulation step and an 887 ms frame,
single events that the two previous repeats (maximum 97-100 ms) did not show; they are noted, not explained.

## Per-unit allocation in the simulation step

The mixed fixture allocated 813 MB over its 1,920 ticks at 384 units, against 75 MB for the ground fixture.
`MeasureStepPhase` attributes to a phase everything allocated since the previous measurement, so the
`alloc:hybridShellEvasion` line (451 MB) was really the rest of the per-unit AI loop. Temporary probes between
the loop's steps found two causes:

- **Closures allocated on entry.** `TickInterceptorStandingOrder`, `TickMissileStandingOrder`,
  `TickNavalStandingOrder`, `TickScoutStandingOrder`, `TickRepairStandingOrder`, `NearbyAirFocusTarget`,
  `TickOfficeAttack` and `TickUnitMovement` each captured their unit (or a local) in a lambda. C# allocates
  that capture when the method is entered, so every unit paid for it on every tick even when the method
  returned at its first check because the unit was the wrong kind. The capturing part of each is now a
  separate method called after the cheap checks, or the lambda became a loop (`HostileShellWithin`,
  `OfficeByPlot`, `TouchingFriendlyHull`, `TouchingSettledFormationMate`, `ParkedFriendBesideGoal`).
- **Allocating queries for a rare case.** `TryEvadeShell` built the array of visible hostile shells for every
  unit on every tick to learn that none was landing on it; `BattleObservation.HasIncomingThreat` and
  `HasTargetInRange` boxed an enumerator per call. Each is now a loop with the same predicate order and
  short-circuit, and the array is only built when a shell is actually landing within 0.85.

The timer itself was also concatenating its `alloc:` label on every call (about 70 bytes, charged to the next
phase); the label is now cached. That only affects diagnostic builds.

| Mixed fixture, rules 32 | Allocated, 32 per owner | Allocated, 64 per owner | of which timer labels (diagnostic only) |
|---|---:|---:|---:|
| before | 416 MB | 813 MB | ~95 MB |
| after | **189 MB** | **274 MB** | 0 |

The world hashes of both fixtures at both sizes are unchanged (ground 5922947316896194814 /
12396724373393288700, mixed 2308118935302098047 / 1010934400132246509), the six-map replay benchmark matches,
and `--self-test` is TESTS_OK 6365. What remains is per tick rather than per unit: the director's site
enumeration (88 KB a call), world economy (25 KB a tick) and crowding (21 KB a tick).

`--stress-body-spacing` runs `--participant-stress-audit` with the soft body spacing new matches use (see
`docs/development/MOVEMENT_AND_COMBAT_POLISH.md`); on the 384-unit mixed fixture it costs 0.24 ms of crowding
and 0.35 ms of the whole step (6.27 to 6.62 ms, two rounds each).

## 2D MSAA, measured and left off

`rendering/anti_aliasing/quality/msaa_2d` was measured on the mixed 384-unit native fixture at 4K
(`--participant-native-stress=90 --stress-map=27 --stress-mixed`, alternating off/2x/off/2x, every sample 100%
focused): mean 21.21 / 21.40 / 21.38 / 21.25 ms, P95 28.09 / 28.74 / 28.49 / 28.41 ms. On this M3 Pro (Metal,
Mobile renderer) 2x costs nothing measurable, and all four focused 90-second samples sit inside the 30 FPS gate.
It also changes little: units, buildings and terrain modules are pre-rendered sprites and the drawn lines
already request antialiasing, so only a few polygon edges (health bars, plateau and shadow edges) soften. With
that small a benefit and no Windows Compatibility-renderer measurement, the setting stays off.

The same samples include the heavier tracer halo (MOVEMENT_AND_COMBAT_POLISH.md): weapon feedback 1.61 to
1.74 ms a frame at 384 units.

## Focused mixed sample, and a director stagger that was rejected

Five-minute mixed sample with this session's changes, the window focused for 100% of frames
(`--participant-native-stress=300 --stress-map=27 --stress-mixed`, 4K, 60 Hz): 13,637 frames, mean 22.0 ms,
P95 29.1 ms, P99 32.4 ms, worst frame 50.1 ms, 0.71% of frames over 33.3 ms; simulation step mean 7.0 ms, worst
28.2 ms; worst director tick 20.9 ms. This is the first fully focused mixed sample and it is inside the 30 FPS
gate, but it is five minutes, not the twenty-minute run that is still owed. Raw result:
`playtests/native-mixed-300-2026-11-03.json`.

The director tick is still the largest single spike: all computer owners start their clocks at zero, so in a
six-way match their turns share a tick. Starting owner *k* at *k*/*owners* of its interval was tried and cut the
worst director tick to 5.0 ms and the worst step to 13.3 ms, but it was reverted: delaying the first decision
changed the openings, and owners 2 and 3 of a four-way match earned 25-40% more over the first two minutes
(2,560 / 2,240 to 3,200 / 3,040) while owner 0 did not move. A spread tied to seat number is a balance change,
so any stagger has to come with a fairness measurement behind a rule revision.

## The second shipyard probe: the technology reserve's whole-map scan

The 2026-11-05 preview matches (`--preview-maps-audit`, ten featured atlas battlefields with every seat run by
the rules computer) were correct but slow on the river and island maps: Five Rivers Republic averaged 57 ms a
step and Crown of Islands 3v3 61 ms, headless, against a 33 ms step budget. `--preview-profile` put almost all
of it in `computerDirector` (47-78 ms a step on average, 200-234 ms in minutes three and four), split between
the expansion and recruitment phases; finer markers placed both halves on `ComputerTechnologyReserve`, which
both phases call. While an owner has no shipyard and its navy is due, that function asked whether any cell of
the map could take one by calling the site check on every cell: 76,800 probes on a 320 x 240 atlas per owner
per director turn, and with no shore inside the owner's construction reach (most of the opening on these maps)
it never stopped early. This is the same question `PlannedShipyard` already answered cheaply (see the previous
section); the reserve kept its own copy.

It now asks `ShipyardSiteAvailable`: the candidates from `ComputerBuildCandidates`, which are bounded by the
same build-area predicate `InBuildArea` applies inside the site check, under the placement index. Site rules
only, as before (funds and technology are not part of the answer), so the result is unchanged; the world hashes
after six minutes match exactly (`6537dab38bd09c77` on Crown of Islands 3v3, `00d87cfce0782a99` on Five Rivers).

| Six minutes, headless, alone | Step mean before | Step mean after | Director before | Director after | Minute 4 before / after |
|---|---:|---:|---:|---:|---:|
| Crown of Islands 3v3 | 40.9 ms | **4.8 ms** | 40.3 ms | **0.2 ms** | 74.2 / 8.3 ms |
| Five Rivers Republic, five-way | 36.4 ms | **3.4 ms** | 36 ms | **0.2 ms** | 67.5 / 5.1 ms |

The other large maps carried the same cost at a smaller scale (Ironwood Frontier and Boreal Federation measured
23-26 ms a step in the parallel run before the fix). Duel maps were never affected: their owners build a
shipyard early, which ends the probe.

With the director fixed, the next cost on the six-way maps was the computer units' own reactions
(`hybridUnitReactions`, 7.7 ms a step on Boreal Federation and over 40 ms a step on average through minute
seven). Markers around each standing order inside that loop found two more whole-map scans:

- **Missile batteries.** `TryPositionMissile` looked for a better firing position by visiting every cell of
  the map and keeping those within four cells of the carrier, every three seconds per carrier (3.6 ms a step).
  It now visits only the box around the carrier, in the same x-then-y order, so the stable sort returns the
  same candidates in the same order.
- **Computer navy patrol.** `TryPatrolComputerNavy` tried a sea route to each unexplored coast cell, nearest
  first, until one succeeded. Coast in another lake or sea cannot be reached, and each of those failed searches
  flooded the ship's whole water body (2.2 ms a step). `MarkShipWaters` marks the four-connected water around
  the ship once; with no traffic and nothing excluded a sea route can end on exactly those cells (a diagonal is
  offered only when both orthogonal neighbours can be entered), so only the searches that must fail are
  skipped and the chosen target is the same.

The rule suite compares both new probes with what they replaced on Crown of Islands and Five Rivers Republic:
the shipyard probe against the whole-map scan for every owner, and the marked waters against an actual sea route
for samples from every water body with ships in three of them (`DirectorProbeTests`).

| Boreal Federation, eight minutes, headless, alone | `hybridAi` per step | Step mean | World hash |
|---|---:|---:|---|
| director fixed | 10.15 ms | 19.9 ms | `fcded3588cd58ad8` |
| plus missile box and marked ship waters | **2.51 ms** | **11.1 ms** | `fcded3588cd58ad8` |

## The cost of material impacts (0.10.0 preview)

The material layer (`ImpactMaterials.cs`: dust, splashes, fragments, chunks, shell fireballs, scorch marks)
keeps each shot in the visual cache for up to 0.45 s after its flash (0.95 s for a landing shell). The first
focused five-minute mixed sample after it landed (`--participant-native-stress=300 --stress-map=27 --stress-mixed`,
4K, 60 Hz) regressed from the 2026-11-03 baseline: mean 29.2 ms, P95 39.0 ms, 19.5% of frames over 33.3 ms,
`weaponFeedback` 4.27 ms against 1.72 ms. About 170 shots linger at once in that fixture, and every one of
them still ran the full muzzle, trail and beam path each frame although nothing of it was visible at that age.

Three changes brought it back inside the gate: a shot past its flash draws only its material layer; the layer
is culled off screen and every puff, fragment group and chunk group spends the frame's secondary particle
budget (dense fighting thins the dust, not the frame rate; the shared flash and projectile are never budgeted);
particles under two pixels are drawn as quads. Scorch-mark rims are jittered once when the mark is made.

| Focused five-minute mixed sample | Frames | Mean ms | P95 ms | P99 ms | Max ms | Over 33.3 ms | `weaponFeedback` ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| 2026-11-03 baseline | 13,637 | 22.0 | 29.1 | 32.4 | 50.1 | 0.71% | 1.72 |
| material layer, first cut | 10,260 | 29.2 | 39.0 | 48.7 | 73.8 | 19.5% | 4.27 |
| lingering shots draw only their material | 12,402 | 24.2 | 31.8 | 41.3 | 71.4 | 2.8% | 2.65 |
| culled, budgeted, quads | 13,379 | **22.4** | **29.7** | 37.7 | 69.1 | **1.6%** | **2.19** |

The fixture hash is unchanged in every row. The remaining half-millisecond is what the new impacts cost; the
tail (P99, maximum) is wider than the baseline and is worth watching in the hand-played sessions. Raw result:
`playtests/native-mixed-300-2026-11-05.json`.

## Shaped footprints and graphics quality (0.11.0 preview)

0.11.0 gives new matches shaped footprints with lanes between structures and footprint-true Blender building art
(`tools/render_faction_buildings.py`), turns on mipmaps for every faction sprite, lifts the painted headquarters
and superweapon art from a 512 px to a 1024 px import limit, and adds a Graphics quality setting
(`Scripts/Presentation/Rendering/GraphicsQuality.cs`). High enables 4x 2D MSAA on the Metal renderer and doubles
the secondary particle budget; command-line runs default to Standard so pixel baselines stay put.
`--graphics-high` selects High graphics quality for a command-line measurement or capture.
`--expanded-modern` captures the ten featured battlefields as quick skirmishes with shaped footprints after four minutes.
That last capture is how the base layouts were reviewed.

Same focused five-minute mixed sample as above (`--participant-native-stress=300 --stress-map=27 --stress-mixed`,
4K, 60 Hz, 384 mobile units):

| Focused five-minute mixed sample | Frames | Mean ms | P95 ms | P99 ms | Max ms | Over 33.3 ms |
|---|---:|---:|---:|---:|---:|---:|
| 0.10.0 (2026-11-05) | 13,379 | 22.4 | 29.7 | 37.7 | 69.1 | 1.6% |
| 0.11.0 Standard | 13,103 | 22.9 | 30.1 | 38.4 | 74.3 | 1.8% |
| 0.11.0 High (4x MSAA, double particle budget) | 12,863 | 23.3 | 30.4 | 39.9 | 67.8 | 1.9% |

The fixture now builds its world with shaped footprints, so its hash differs from 0.10.0; Standard and High give
the same hash (15012583954248581475), confirming that the quality setting is presentation only. High costs about
0.4 ms of mean frame time in the heaviest fixture and stays inside the 30 FPS gate; Standard against 0.10.0 is within
run-to-run spread. Raw results: `playtests/native-mixed-300-2026-11-07-standard.json` and
`playtests/native-mixed-300-2026-11-07-high.json`. Older and Intel Macs are not measured; Standard is their default.

## 384 px, 32-heading units and footprint-true structures (0.12.0 preview)

0.12.0 re-renders every unit atlas at 384 px per frame (infantry bodies 256 px, infantry animation 192 px) with 32
headings, and adds footprint-true Blender art for the core, defences and superweapons (the turret head is a
32-heading atlas). The unit atlases are about 349 megapixels against 73 before, so they import VRAM-compressed
(`compress/mode=2`, high quality: BPTC in the editor on Apple silicon, ASTC 4x4 in the arm64 export, one byte per
pixel). The runtime cannot read ASTC pixels on the CPU, so alpha picking and catalog crops read the one-bit masks
from `tools/build_pick_masks.py` (1.2 MiB for 64 atlases). The local export is arm64 only, which keeps one compressed
copy of each texture: the archive is 269 MB (0.11.0 universal: 295 MB) and the installed app 769 MB.

Same focused five-minute mixed sample (`--participant-native-stress=300 --stress-map=27 --stress-mixed`, 4K, 60 Hz,
384 mobile units, window focused 100% of the run):

| Focused five-minute mixed sample | Frames | Mean ms | P95 ms | P99 ms | Max ms | Over 33.3 ms | Texture memory | Peak resident |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 0.11.0 Standard | 13,103 | 22.9 | 30.1 | 38.4 | 74.3 | 1.8% | 558 MB | 754 MB |
| 0.12.0 Standard | 12,877 | 23.3 | 30.9 | 40.5 | 63.8 | 2.2% | 683 MB | 698 MB |

Texture memory rises by 125 MB (22%) for eight times the unit pixels; mean frame time by 0.4 ms, inside the 30 FPS
gate. The fixture hash differs from 0.11.0 because participant worlds now carry rule revision 34 (stopped vehicles
keep 2.1 cells); an earlier 0.12.0 run before that change reproduced the 0.11.0 hash exactly, confirming that the art
change alone leaves the simulation untouched. A first 0.12.0 sample with the window focused only 87% of the time
(23.2 ms mean, P99 42.6 ms) is not used. Raw result: `playtests/native-mixed-300-2026-11-07-0.12-standard.json`.
High quality, older Macs and Intel were not measured for this preview (the build does not run on Intel).
