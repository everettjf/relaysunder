# Next-step plan

Status: **workstreams A (terrain presentation), B (input) and C (map pack) are implemented and
verified.** Terrain phases T1 (ground detail) and T2 (obstacle volume and grounding) are complete;
T3 (terrain with tactical meaning) remains a deliberate simulation-change milestone. The
workstreams are **A. terrain presentation**, **B. input scheme aligned with Red Alert 2** and
**C. map pack**.

## Workstream A — Terrain presentation

### What the battlefield was before this pass (verified in source)

- **Simulation terrain is a flat cell grid with three states**: land (walkable), rock (impassable,
  and it blocks weapon lines through `ClearShot`), water (naval only). `Simulation.Terrain()` is the
  only terrain query. There is no elevation, no terrain type, no ramp, no cover class and no
  movement modifier. **This is still true after T1 and T2**: both phases are presentation-only.
- **Rendering was one textured quad plus a palette tint.** `DrawBattleTerrain` draws the map as one
  polygon with `Assets/Terrain/earth-v1.png` (1254 x 1254, tiled at 1/8) and a darkened off-map quad,
  with per-map `GroundA` / `GroundB`, six macro-variation bands and a merged shoreline band. T1 added
  roads, per-style decals and zoom-gated speckle on top of that quad; T2 added plateau bodies and
  contact shadows around the units.
- **Obstacles used to be flat paint.** Rocks were a single unshaded polygon per cell; they are now
  merged, raised plateaus with shaded side steps, a lit rim and a cast shadow, submitted in depth
  order with the units.
- **Height is still only a 2D trick.** The projection is dimetric (`(x-y)*21, (x+y)*12`) and unit and
  building art offsets a screen-space Y value (`P(x, y, height)`); the world model has no Z.

## Target

Make the battlefield read as terrain instead of a plane, while keeping gameplay semantics unchanged
in T1 and T2:

1. the ground has local identity — rock, ash, coastal sand, gravel, roads — instead of one texture;
2. obstacles have volume — lit tops, shaded sides, cast shadows;
3. units and buildings are grounded by a consistent light direction and contact shadows;
4. tactical ground is readable at a glance (choke points, ridges, shoreline);
5. cost stays inside the frame budget. The dense native fixture now measures an ordinary frame
   interval of 16.67 ms median / 16.82 ms P95 / 17.15 ms maximum with zero frames over 33.3 ms, and a
   `Main._Draw` callback of 4.15 ms median / 4.62 ms P95 (4K content, focused, 180 samples). The
   extra ~1.9 ms over the previous callback measurement is the terrain layer; the frame interval is
   unchanged because the sample is vsync-bound. See `docs/RENDER_PERFORMANCE.md`.

### Already done before this pass (map-pack)

- **Per-map palette.** Every map has a `TerrainStyle` (ashen, basin, coast, snow, desert, oil,
  volcanic) and its own `GroundA` / `GroundB`; six macro bands break up the flat sheet; shorelines are
  merged into rectangles and drawn in a style colour. Measured cost: 0 polygons on landlocked maps,
  1 on Tidal Reach and Tempest Coast, 8 on Glacier Strait, 76 on the Ashfall Atoll ring.
- **Ten maps** with mirrored-by-construction layouts, verified by the full suite (1044 rule checks at the
  time of writing, 949 when this phase landed), 20 guided-training
  cases, 20 completed scripted matches and native 10-map captures.
- **Opening view fixed.** The match centres on the player's own core on every map and opens at a zoom
  that shows about fifty tiles across. Home restores that view; the wheel and + / - still zoom out to
  the full map.

### What is left

- **T1 (ground detail) — done.** Dirt roads, per-style surface decals and zoom-gated speckle are live;
  see "Phase T1 (landed)" below.
- **T2 (obstacle volume and grounding) — done.** Rock plateaus with lit tops, shaded side steps, cast
  shadows and depth-interleaved draw order, plus per-unit contact shadows; see "Phase T2 (landed)".
- **T3** — terrain with tactical meaning, which is a simulation change and needs balance evidence.

## Phase T1 (landed) — Ground detail (art only, no simulation change)

- **Dirt roads.** Each core is linked to the relay and to its nearest deposits/refinery by a trail
  found with a land-only breadth-first search (`BuildRoads`, `TraceRoad`), simplified to its turning
  points and drawn as a dark bed with two lighter ruts. The search ignores buildings entirely, so a
  road never depends on where a structure happens to stand. On the ten shipped maps this produces
  176 road segments; the audit asserts every point and every segment stays on land.
- **Per-style decals.** A deterministic tile hash places gravel/ripple patches, elongated marks and
  bitumen or ash stains; the colour is derived from the map's own ground colour, with snow and oil
  reading as their own materials. No random source is touched, so layout is stable across frames,
  saves and rebuilds.
- **Zoom-gated speckle.** Fine sub-tile marks only draw at 1.2× or closer, so a zoomed-out view cannot
  shimmer. Patches (280 cap) draw at every zoom; speckle (900 cap) is gated.
- Budget: 0–280 patch polygons plus roads and the plateau/shadow layers per frame, all culled
  against the viewport. Cost measured with the native render audit (see `docs/RENDER_PERFORMANCE.md`).
- Verify: 949 self-tests unchanged (no simulation change); `--terrain-audit` checks the decal cap,
  decal placement and every road cell on all ten maps; `--ui-layout-audit` prints
  `TERRAIN_GEOMETRY_OK`; native captures at three zoom levels on all ten maps for review.

## Phase T2 (landed) — Obstacle volume and grounding (art only)

- **Rocks are plateaus.** Each rock mass is merged into vertical runs once per map and drawn as a
  ground footprint, a middle step and a raised top face 12 px high, with a lit rim on the two edges
  facing the light, a darker edge on the other two and a two-pass cast shadow on the ground. The
  merged run set covers the rock set exactly, which the geometry audit asserts cell by cell.
- **Depth-interleaved draw order.** Plateau bodies are submitted *inside* the unit pass: before each
  unit, every plateau whose depth key is shallower than that unit is drawn. A structure standing
  behind a plateau is therefore partly hidden by its raised top edge, while a unit standing in front
  of the same plateau keeps drawing over it. This replaced a "redraw the plateau over the units"
  approach that could not hide the structure without also painting over the unit in front.
- **Contact shadows.** One soft, size-aware contact shadow per unit and building, drawn under the
  body from the unit's own cell (never from the sprite offset), with a wider, fainter second pass for
  buildings.
- **Water** already had a shallow-to-deep vertex gradient and an animated foam line from the shoreline
  pass; T2 needed no further water work.
- Verify: `--terrain-audit` renders one fixture twice — a structure behind a one-tile plateau and a
  soldier in front of it — and compares real pixels: the structure behind must lose some of its body
  to the plateau's top edge and keep the rest, and the soldier in front must be pixel-identical.
  Log: `TERRAIN_OCCLUSION_OK behind=…/… front=0`. `--ui-layout-audit` prints `TERRAIN_GEOMETRY_OK`.

## Phase T2.5 (landed) — Cell height and scree ramps (presentation only; map-authored elevation became a
rule in T3, below)

- **Per-cell ground height.** A height field is derived once per map from the rock set: a rock cell with
  at least two rock neighbours stands at level 2, everything else in a rock mass at level 1, land and
  water at 0. The shipped maps build obstacles as one- and two-cell walls and ridges, so a stricter
  "surrounded on all four sides" rule would never fire; this one gives a long ridge a raised spine and a
  lone outcrop a flat cap. Measured over the ten maps: 96 merged plateau runs (60 rim cells at level 1,
  250 interior cells at level 2), where the uniform raise previously produced 44 flat runs.
- **Cliff depth follows height.** The three-step shaded wall now spans one or two levels, so a raised
  spine reads as a taller cliff than the rim beside it, and the cast shadow is drawn from the top face
  at its own height.
- **Scree ramps.** Walkable land at the foot of a cliff whose rock run is at least three cells long gets
  a sloped face: the cell footprint with the corners that touch the cliff raised to the rim height. 56
  such cells exist across the ten maps. They are ground paint drawn under the plateau bodies, and they
  are on **land**, which the simulation already treats as walkable — so nothing claims a unit can climb
  a rock cell it still cannot enter.
- **No simulation change.** `Simulation` is untouched: no rule, path, cost, sight radius or balance
  value reads the height field. 949 self-tests and the byte-identical scripted matches are the gate, and
  a new audit asserts the field is a pure function of the rock set (every rock cell carries level 1 or 2,
  each merged run carries the height of the level it was merged from, every ramp is land under a long
  cliff, ramps are unique and capped, and a rebuild reproduces the same field and ramp list).
- Verify: `--ui-layout-audit` prints `TERRAIN_GEOMETRY_OK 10 maps, 96 merged plateau runs (60 rim cells,
  250 interior cells), 56 scree ramps and 176 road segments on land`; `--terrain-audit` keeps the
  occlusion pixel test (`TERRAIN_OCCLUSION_OK behind=2775/5740 front=0`) and adds a two-level review
  fixture (`TERRAIN_HEIGHT_OK raisedRuns=2 runs=4 ramps=22`, capture `terrain-height-levels.png`).

## Phase T3 (mechanism landed) — Terrain height as a rule

The height field that T1/T2 introduced for drawing is now part of the rules, and map data can author it.

- **Map data.** `MapDefinition` gained `Plateau[]? Plateaus` (`Plateau(X,Y,Width,Height,Level)`) and
  `Vector2I[]? Ramps`. `Simulation.ApplyMapElevation` applies them at construction, so elevation is map
  data: a save file does not carry it and a restored world takes its heights from the map, which is also
  why `Simulation.Elevation` and `RampCell` are rebuilt rather than serialized. `MaxElevation` is 3.
- **The rule.** `Simulation.HeightStep(from,to)` allows any step between equal heights, allows a
  one-level step only when the source or the destination is a ramp cell, and refuses anything larger. It
  is enforced in three places: the flat A* neighbour loop, the hierarchical local search, and
  `CanMoveTo`, which is what the movement and crowding code call, so a unit cannot be pushed off a cliff
  either. A ramp joins exactly the two levels it touches.
- **High ground.** A ground unit standing a level or more above the plain sees one tile further
  (`RefreshVision`). Air units and buildings are unaffected.
- **Rendering.** The terrain renderer now takes the higher of the rock-derived level and the map's
  elevation, and raises ramp corners towards any higher neighbour rather than only towards rock, so an
  authored staircase draws as a slope. The derived scree at the foot of rock cliffs is unchanged.
- **Shipped maps are untouched.** All ten battlefields leave elevation at zero, so no rule, path, cost or
  balance value changes for them: the scripted matches stay byte-identical (verified), and the terrain
  geometry audit still reports the same 96 merged runs and 56 scree ramps as before the mechanism existed.
- Verify: fifteen new rule checks (`TESTS_OK 995`) cover authored heights reaching the rules, a cliff step
  refused from the plain, a ramp staircase joined one level at a time, `CanMoveTo` refusing a cliff, a
  route climbing through the ramp with every step legal, a two-level step refused beside a ramp, high
  ground seeing further (97 → 137 cells), fixture-injected elevation not travelling through a save, and a
  map definition's plateaus and ramps reaching the rules. Evidence: `TESTS_OK 995`, `TERRAIN_GEOMETRY_OK`,
  `TERRAIN_RENDER_OK`, `UI_LAYOUT_OK`.

Authoring has started: **Mesa Shelf** is the first shipped map with two mirrored mesas and ramp-only access, verified by fifteen authoring checks plus the large-map invariants, with the scripted baseline extended to 22 matches and no existing result changed. Its balance is untuned (the scripted player loses both new matches), which is exactly the play question the paragraph below reserves for the owner.

What is left, and why it is the owner's call: **authoring** elevation on real battlefields and the
**balance evidence** that T3 was always gated on. A plateau changes how a map plays — where armies meet,
how artillery is screened, which approach is cheap — so adding them to the ten shipped maps is a design
decision that needs play, not just tests. The mechanism is ready for that: a map can be given a few
`Plateau` rectangles and `Vector2I[]` ramps and it will path, fight and render correctly on the first try.



Only after the presentation slices are accepted, and only with balance evidence. The landed height model
is the data the simulation would read first:

- make the derived height field authoritative: a step between cells of different height becomes
  impassable except through a ramp cell, which turns the scree slopes above into real ramps and makes
  cliffs tactically meaningful;
- roads (movement speed), forest or cover (partial line of sight), high ground (vision or range).
- Each of these is a simulation change: new rule tests, a re-run of the routing benchmark, a new
  baseline for the twelve deterministic scripted matches (they will change by design), and human
  play for the balance gate.

## Workstream D — Pathfinding at the unit cap (measured; hierarchical search implemented, burst fix next)

What the benchmark measures. `--routing-benchmark --routing-units=64` runs the game's own per-team mobile
cap. On the largest theater (Frontier Expanse, 96 x 72) a single long path costs 0.15-0.53 ms median and
expands about **1621 cells for a 103-cell route** — sixteen times more than the route length, because the
Manhattan heuristic ties across open ground. Sixty-four of those inside one tick therefore cost
**33.7 ms, 101% of a 30 Hz step**, and every other map stays between 9.0 and 20.2 ms.

What was implemented. `Scripts/HierarchicalPath.cs` is an independent HPA* (Botea et al., 2004):
clusters of 12 x 12 cells, entrances taken from the terrain layer with blocked-terrain posts always kept
and open boundary cells sampled every fourth cell, edge weights computed live against the current
building blockers, cached per building set, breadth-first local routes that never leave a cluster, and a
final cell-by-cell validation whose only failure mode is falling back to the flat search. Long ground
orders use it behind `Simulation.HierarchicalPaths`; short hops, sea movement and explicit exclusions
keep the flat search.

What it measured, and why it is off by default. Per order the hierarchical search matches the flat one
but the whole-army burst costs far more: with the implementation corrected (see below) the cold drain for
64 units is **50–130 ms** against **12–32 ms** flat, and the worst sustained tick on the largest map is
**23.8 ms** against 7.5 ms. These maps are mostly open, so nearly every cluster boundary is an entrance,
and the abstract search then needs thousands of cached local edge routes per query — 2123 for one
cross-map order — which costs more than the 1621 expansions the flat search performs. It is not the right
lever here, so it stays off by default; `--routing-hierarchical` selects it for measurement. Evidence:
`playtests/routing-flat-at-cap.log`, `playtests/routing-hierarchical-fixed.log`.

Two real bugs the checks found, and why the search is now covered by the suite. The first measurement of
the hierarchical search was taken while it was **falling back to the flat search on every query** — it
paid for the abstract search and then discarded the result, which is part of why the first numbers looked
so bad. Adding `HierarchicalPathTests` exposed two defects: entrance sampling kept only one side of a
cluster boundary, so many clusters had no entrances at all and the abstract graph was disconnected, and
the start cell was missing from the abstract chain, so the start-to-entrance segment was never stitched
and the route validator rejected every route as a jump. Both are fixed, and twelve checks now pin the
path down: a long order is served hierarchically, the route is walkable, adjacent, height-legal and ends
on the destination, it is never shorter than the optimal flat route and stays within half again of its
length, the same query returns the same route, a building wall is routed around and never crossed, a
plateau is crossed only at its ramp, short hops keep using the flat search, and an explicit exclusion
keeps using the flat search too. It is therefore a tested, switchable alternative rather than dead code
that could rot until someone measured it again — with the corrected numbers showing it is still the wrong
choice on this map style.

# Burst smoothing (landed)

The measurement said the burst, not the search, was the problem, and that is what was fixed. Every ground
order now goes through a planner with a per-tick budget of eight path computations: an order issued while
nothing is waiting and the budget is free is still resolved immediately, so single orders, short hops and
sea movement behave exactly as before, while a whole-army order is served over the following ticks. Each
waiting unit keeps one place in a first-in-first-out queue and only its latest goal is stored, so a unit
re-ordered while waiting is served with the new plan and can never be left marked as waiting. A unit whose
movement order has no path and is more than 0.6 tiles from its goal re-requests one, which is what makes a
save taken while requests are pending safe: the restored world starts with an empty queue and re-plans on
the next tick.

Measured at the cap (`--routing-benchmark --routing-units=64`): the whole-army order itself costs
1.0–2.7 ms, it drains over **8 ticks**, and the **worst single tick is 5.9–11.6 ms** against the previous
single **33.7 ms burst (101% of a 30 Hz step)**. Sustained repathing stays at 4.3–7.5 ms per tick on six
maps, with one 17.6 ms outlier on Tempest Coast; the worst step seen anywhere is **17.6 ms, 53% of the
budget**. Total path work is unchanged — it is spread rather than removed — so the trade is up to eight
ticks (about a quarter of a second) of latency on a sixty-four unit order in exchange for never blowing a
step. Evidence: `playtests/routing-burst-smoothed-at-cap.log`.

The baseline consequence, measured rather than assumed: two consecutive runs of this build are still
byte-identical, but against the previous build all twenty scripted matches changed **timeline** — end
times moved by up to about 200 simulated seconds — while **every single winner is unchanged (20/20)**.
That is the expected effect of units starting to move up to eight ticks later, and it is recorded in
`playtests/determinism-burst-smoothed.log` together with the new reference run
(`playtests/skirmish-baseline-burst-smoothed.log`). Setting `Simulation.MaxRepathsPerTick` high restores
the old single-tick scheduling if a build ever needs to reproduce the previous timeline exactly.

## Workstream B — Input scheme aligned with Red Alert 2 (implemented)

Implemented in `Scripts/Ra2Controls.cs`, `Scripts/ScatterOrders.cs` and the input handlers in
`Main.cs` / `BattleCamera.cs`:

- **Right drag scrolls.** The right press is recorded and the order is issued on release only if the
  pointer never crossed a 4 px threshold, so click-to-order and drag-to-scroll share one button.
  Middle-drag remains as a second binding.
- **Edge scrolling** runs while the pointer rests against the battlefield edge, limited to the
  battlefield rectangle, to a focused window and to a running, unsuspended battle.
- **Space jumps to the last event** (the last witnessed destruction or own core under attack, falling
  back to the home core); **Pause** toggles pause; **Escape** opens the suspending battle menu and
  still cancels attack-move targeting first.
- **S** stops (hold, player-locked), **G** guards (hold with local reactions still active), **D**
  deploys siege crawlers and Atlas carriers only, **X** scatters to the nearby tile furthest from
  visible enemies and incoming shells.
- **Control groups extend to 0–9** (0 is the tenth group), **double-click selects every unit of that
  type on screen**, and **Ctrl/Cmd + right-click forces fire** through fog and forces a plain move
  on empty ground.
- Zoom step raised from ×1.15 to ×1.3 and the large-map default from 0.2× to 0.35×.

Verified by the existing suites plus a new `RA2_CONTROLS_OK` audit inside `--ui-layout-audit`, which
drives the real handlers: a right press alone orders nothing, a release orders, a 40 px drag scrolls
without ordering, a sub-threshold drag still orders, edge scrolling moves only along a battlefield
edge and never while suspended or outside the battlefield, Space centres the last event, S/G/D/X
produce their documented orders, Ctrl+0 stores and 0 recalls the tenth group, a double click takes
all tanks on screen, and the Pause key pauses and resumes. 846 self-tests pass, the twelve
deterministic scripted matches are byte-identical, the twelve guided-training cases and the native
camera audits pass, and the audits that previously sent a bare right press now send a real click.

### What the bindings were before this change (verified in source)

| Input | Current behaviour |
|---|---|
| Left click | select a unit; Alt-click cycles overlapping buildings |
| Left drag | box select own living troops (threshold 8 px); Shift adds |
| Right click | **issues the order on press** (move / attack / capture / harvest), no drag handling |
| Middle drag | pans the battlefield |
| Wheel | zooms at the cursor (×1.15 per notch, clamp 0.2–2.5) |
| `+` / `=` / `-` | zoom at screen centre |
| Arrow keys | pan |
| Home | recentre on own base and restore the default zoom |
| Minimap click | jump the view |
| Tab | select the whole army |
| Q | return selected units to local AI control |
| H | hold position |
| A | arms attack-move; the next right click issues it |
| Ctrl/Cmd + 1–3 | assign a control group; 1–3 recall it |
| Space / Esc | pause (Esc also cancels attack-move) |
| F1 / F5 / F9 / F8 / F10 / F11 | manual / save / load / AI status / settings / fullscreen |
| Screen edge | **does nothing** (no edge scrolling) |

There is no double-click select, no force-fire modifier and no way to scroll with the right button,
which is what prompted this workstream.

### Proposed alignment

| Action | Red Alert 2 | Proposal | Confidence |
|---|---|---|---|
| Select / box select | left click / left drag | keep as is | high, already matches |
| Give order | right click | keep, but moved to **release without drag** | high |
| **Scroll the view** | **hold the right button and drag** | **add**: right drag pans; a drag past the threshold cancels the pending order | high, this is the requested behaviour |
| Edge scrolling | cursor at the screen edge scrolls | add, battlefield area only, with a settings toggle and a speed value | high |
| Arrow keys / minimap | scroll / jump | keep as is | high |
| Control groups | digits select, Ctrl+digit assigns | extend from 1–3 to **0–9** | high |
| Select all of one type | double-click a unit | add | high |
| Force fire / force move | Ctrl + click | add (Ctrl + right click orders regardless of what is under the cursor) | medium |
| Pause | `Pause/Break` | keep Space, add `Pause` | medium |
| Jump to last event | Space | **needs a decision**, because Space currently pauses | medium |
| Stop / guard / deploy / scatter | `S` / `G` / `D` / `X` | not present today; `H` holds position and `Q` returns AI control | medium |
| Attack-move | not `A`+click in the original | keep `A` + right click unless you prefer another binding | low, needs your input |
| Zoom | Red Alert 2 has no camera zoom | keep the existing wheel/± zoom as a deliberate extension | high |

Rows marked medium or low are the ones I do **not** want to guess at; they are listed as open
questions at the end.

### Implementation notes

- **Right drag versus right click.** Record the press position; start panning once the pointer moves
  past a threshold (proposal: 4 px); if it did, suppress the order; if it did not, issue the order
  on release at the release position. This is the only way to have both behaviours on one button,
  and it adds at most the duration of a normal click to order feedback.
- Keep middle-drag panning as a secondary binding; it conflicts with nothing.
- Edge scrolling must poll the cursor each frame, act only while the cursor is inside the
  battlefield rectangle (never over the sidebar, minimap panel or dialogs) and only while the window
  has focus, otherwise it fights the existing pause-on-focus-loss behaviour. It needs a settings
  toggle because it is unpleasant on multi-monitor setups.
- Changing bindings touches player-facing text: the tutorials, the field manual, the in-game hints
  and `README.md` all name `A`, `Q`, `H`, `Tab` and `Space`. The guided-training audit
  (`--tutorial-flow-audit`) and the manual text must be updated in the same pass.

### Verification

- 846 self-tests, plus extended camera checks in the existing `--ui-layout-audit` harness
  (`AuditCameraOrders`): a click issues exactly one order and moves nothing; a 40 px drag issues no
  order and moves the camera by that delta; a drag released back inside the threshold still orders;
  edge scrolling moves the camera only inside the battlefield rectangle and never while paused or
  unfocused.
- The twelve deterministic scripted matches do not exercise input and must stay byte-identical.
- Native captures for HUD, tutorials and manual text after any text change; zero renderer errors.

## Workstream C — Map pack (implemented)

Ten maps now exist: the six shipped battlefields plus Glacier Strait (96 × 72 snow and frozen sea),
Canyon Pass (80 × 60 desert ridgelines), Bitumen Flats (80 × 60 oil plain) and Ashfall Atoll
(96 × 72 volcanic crater island). Each carries its own `TerrainStyle` and palette, so they no longer
share one ground colour, and each is mirrored for both sides by construction through new authoring
helpers (rows, columns, boxes, annuli, left-right mirroring).

Verified: `LargeMapTests` now runs on seven large maps and grew from 846 to **947 passing checks**,
adding per-map cover/water symmetry, home-economy parity, a minimum buildable home sector, a
shipyard shore within reach of both cores and a sea route joining both fleets; the old fixed
coordinate ocean check was replaced because it only worked on maps whose sea crossed y = 10. The
relay-expansion check now requires the relay to unlock at least two central deposits, which lets the
oil map carry additional remote fields. The routing benchmark validates 84–105 waypoint routes on
each new map (cold 16.6–25.2 ms for 48 units, in line with the shipped large maps), and saves stay
compatible because new indices are appended and existing ones never move.

### What the map system already supports (verified in source)

Six maps exist today: three with compact 24 × 20 legacy forms (v1/v2 saves) and 48 × 36 expanded
forms, plus Frontier Expanse 96 × 72, Iron Corridor 80 × 60 and Tempest Coast 96 × 72. A map is pure
data — `MapDefinition(Name, Description, Rocks[], Ore[], GroundA, GroundB, Water?, Width, Height,
PlayerStart, EnemyStart, Relay)` — and almost everything else is already generic over `Maps.All`:

- the setup menu, the map briefing and `BattlefieldPreview` draw straight from the definition, so a
  new map previews itself;
- `LargeMapTests` applies every map at index ≥ `LegacyCount` to the same invariants: at least 4800
  cells, at least 60 tiles of core separation, legal starts and deposits, a ≥ 50-tile enemy
  approach, relay and every deposit reachable, enemy core concealed, central resources supporting
  forward construction, save/load geometry, ocean traversal and harvesters that actually collect;
- `--map-picker-render` and `--expanded-map-render` capture every map natively and assert the
  opening / paid-base / overview / minimap / camera states;
- the tutorial matrix runs `Maps.All.Length × 2` cases (currently 12);
- `--routing-benchmark` and `--mining-benchmark` iterate every large map;
- saves store a map index and validate it against `Maps.All.Length`, and indices ≥ `LegacyCount`
  already require save version 3, so **appending new maps is save-compatible** as long as existing
  indices never move.

### The real gap is visual sameness, not capacity

`DrawBattleTerrain` selects its tint from `sim.MapIndex == 1` alone, and the per-map `GroundA` /
`GroundB` colours are stored but never read. An arctic map, a desert map and an island map would
therefore render with the *same* ground and the same flat rocks. Adding maps without the per-map
style slice of workstream A would give ten layouts that all look alike.

### Proposed pack

Adding four maps reaches ten; two more reach twelve. Each is chosen to exercise something the current
six do not:

| Map | Size | Idea | What it exercises |
|---|---|---|---|
| Arctic Circle | 96 × 72 | Land ring around a central frozen sea with two bridges | Naval control of the middle, bridge chokepoints |
| Antarctic Shelf | 96 × 72 | Vast open ice plain, scattered outcrops, one coastal flank | Long armor flanks, minimal cover |
| Emerald Archipelago | 96 × 72 | Five to seven islands with deposits split between them | Landings, with navy and air as primary arms |
| Canyon Pass | 80 × 60 | Two parallel ridge walls with three gaps and central ore | Chokepoints, artillery and siege play |
| Urban Ruins (optional) | 80 × 60 | Street grid of many small rock blocks | Cover-dense infantry and ambush play |
| Twin Rivers (optional) | 96 × 72 | Two rivers with two bridges each | Split pushes and defended crossings |

New maps are appended at indices 6+, keep `DefaultIndex = 3`, and need no legacy compact form.

### Work needed

1. **Per-map style slice of A/T1**: a `TerrainStyle` per map (rock, ash, ice, sand, urban) driving the
   palette from `GroundA` / `GroundB`, plus a shoreline band, so the pack is visually distinct. This
   is the smallest slice of the terrain plan that makes a map pack worth having.
2. **Authoring helpers** in `Maps.cs` (rectangle, ring, corridor, island, mirror) so layouts are
   readable and symmetric by construction instead of hand-written coordinate lists.
3. **A new deterministic fairness audit** that every map must pass: mirror symmetry of rocks, water
   and deposits; equal deposit count and distance per side; a minimum of free buildable tiles per
   base; every deposit reachable from both bases; relay reachable; ocean connectivity and coastal
   access on naval maps; no spawn inside rock or water.
4. **Gates that already exist and will simply grow**: `LargeMapTests` invariants, briefing and
   expanded-map native captures, the tutorial matrix (12 → 20 cases, or 24 at twelve maps),
   `--routing-benchmark` cold/burst cost at each new size, and `--skirmish-benchmark` scripted
   matches on the new maps to confirm they are playable and finish by core destruction.
5. **Human balance is still yours**: symmetry and completion can be automated; whether a map is fun
   and fairly balanced cannot.

## Supporting work

- **Zoom UX (done).** The opening view now shows about fifty tiles across and centres on the
  player's own core on every map, the wheel step is ×1.3 and Home restores that opening view. If the
  frame still feels wrong after playing, the two numbers to tune are `OpeningTilesAcross` and the
  zoom clamp in `BattleCamera.cs`.
- **Tooling.** Add a `--terrain-render` audit flag that captures a map at fixed zoom and heading
  states for before/after comparison, and a match-start line reporting how long terrain features
  take to build, so a terrain pass cannot silently add a load hitch.
- **Documentation.** Record each pass in `docs/ART_DIRECTION.md` plus a playtest report with native
  captures, following the existing convention.

## Recommended order

1. ~~Input alignment~~ — done and verified (right-drag scrolling, edge scrolling, groups 0–9,
   double-click type select, S/G/D/X, Space/Pause/Esc).
2. ~~Map pack and per-map palettes~~ — done: ten maps, each with its own terrain style.
3. ~~Opening view~~ — done: centred on the home core at a legible scale.
4. **Next: T2 obstacle volume and grounding**, because that is what makes obstacles read as terrain
   rather than paint, and it is still art-only and verifiable.
5. **T1 detail layers** (roads, decals, zoom-gated speckle) either alongside T2 or after it.
6. **T3** stays its own milestone with balance evidence, not part of a visual pass.

## Decisions taken (confirmed with the user, all Red Alert 2 aligned)

1. Right-drag pan with **release-based ordering** — yes.
2. Edge scrolling aligned with the original — on, battlefield only.
3. **Space jumps to the last event**; pause moved to the **Pause** key; Escape opens the menu.
4. **S / G / D / X** added.
5. Attack-move stays **A + right click**.
6. Control groups extended to **0–9**.

Still open for a later pass: an in-game toggle and speed value for edge scrolling (it currently has
a fixed speed and is always on while the battle is running and the window is focused), and whether
the zoom default/step should be tuned further once you have played with 0.35× and ×1.3.
