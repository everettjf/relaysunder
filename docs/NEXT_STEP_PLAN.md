# Next-step plan

Status: **workstreams B (input) and C (map pack) are implemented and verified**; workstream A
(terrain presentation) is implemented only as the per-map palette layer that the map pack needed —
ground identity, obstacle volume and tactical terrain remain proposals. The workstreams are
**A. terrain presentation**, **B. input scheme aligned with Red Alert 2** and **C. map pack**.

## Workstream A — Terrain presentation

### What the battlefield actually is today (verified in source)

- **Simulation terrain is a flat cell grid with three states**: land (walkable), rock (impassable,
  and it blocks weapon lines through `ClearShot`), water (naval only). `Simulation.Terrain()` is the
  only terrain query. There is no elevation, no terrain type, no ramp, no cover class and no
  movement modifier.
- **Rendering is one textured quad plus a palette layer.** `DrawBattleTerrain` still draws the map as
  one polygon with `Assets/Terrain/earth-v1.png` (1254 × 1254, tiled at 1/8) and a darkened off-map
  quad, but each map now supplies its own `TerrainStyle` and `GroundA` / `GroundB` colours, six
  macro-variation bands and a merged shoreline band (0–76 polygons per frame depending on the map).
  The surface is no longer one flat colour, but it is still only a **tint**: there is no material
  detail, no relief and no lighting.
- **Obstacles are flat paint.** Rocks are dark polygons with an outline, water is a flat plane with
  a shore line and animated ripples, ore is a flat shape, fog is a set of parallelogram runs.
- **Height exists only as a 2D trick.** The projection is dimetric (`(x−y)·21, (x+y)·12`) and unit
  and building art offsets a screen-space Y value (`P(x, y, height)`); the world model has no Z.
- `docs/ART_DIRECTION.md` already records this as an open gap: the continuous-texture pass replaced
  the checkerboard, and "broad terrain repetition and moving-camera shimmer still require review".
  The current look is therefore a known unfinished area, not a regression.

## Target

Make the battlefield read as terrain instead of a plane, while keeping gameplay semantics unchanged
in the first two phases:

1. the ground has local identity — rock, ash, coastal sand, gravel, roads — instead of one texture;
2. obstacles have volume — lit tops, shaded sides, cast shadows;
3. units and buildings are grounded by a consistent light direction and contact shadows;
4. tactical ground is readable at a glance (choke points, ridges, shoreline);
5. cost stays inside the current budget: `_Draw` is about 7.7 ms per frame, 5.1 ms of it unit
   drawing, and an ordinary frame allocates 81 KB on the main thread.

### Already done (map-pack pass)

The map pack landed the first slice of T1 and one part of the camera work, so the phases below are
now about what is left rather than about starting:

- **Per-map palette is live.** Every map has a `TerrainStyle` (ashen, basin, coast, snow, desert, oil,
  volcanic) and its own `GroundA` / `GroundB`; six macro bands break up the flat sheet; shorelines are
  merged into rectangles and drawn in a style colour. Measured cost: 0 polygons on landlocked maps,
  1 on Tidal Reach and Tempest Coast, 8 on Glacier Strait, 76 on the Ashfall Atoll ring.
- **Ten maps** with mirrored-by-construction layouts, verified by 947 rule checks, 20 guided-training
  cases, 20 completed scripted matches and native 10-map captures.
- **Opening view fixed.** The match now centres on the player's own core on every map and opens at a
  zoom that shows about fifty tiles across, instead of one fixed factor that made a 96 × 72 theater
  look like a plan. Home restores that view; the wheel and + / − still zoom out to the full map.

### What is left

- **T1 remainder** — material detail rather than tint: gravel, ice cracks, sand ripples, dirt roads
  between bases/relay/deposits, scorch and crater decals, and fine speckle gated behind a zoom
  threshold so it never shimmers when zoomed out.
- **T2** — everything that gives obstacles volume and grounds the scene.
- **T3** — terrain with tactical meaning, which is a simulation change and needs balance evidence.

## Phase T1 (remaining) — Ground detail (art only, no simulation change)

- Add authoring-side detail layers drawn over the base quad: roads or trails linking each base to its
  relay and deposits, per-style surface decals (ice cracks, sand ripples, gravel patches, bitumen
  stains, ash drifts) and zoom-gated fine speckle.
- Keep everything as vector layers with no 4K bake, so the map stays sharp at 2.5× and memory stays
  low. Budget: a few hundred extra polygons per frame; the shoreline work measured 1–76, so there is
  room.
- Verify: 947 self-tests unchanged (no simulation change); `--routing-benchmark` unchanged; before and
  after native captures at three zoom levels for review; `_Draw` cost, frame interval and per-frame
  allocation re-measured with the existing audit; renderer error count zero.

## Phase T2 — Obstacle volume and grounding (art only)

- Rocks become plateaus: the current silhouette becomes the top face, with 3–5 side faces, a
  vertical shade gradient, a cast shadow along a fixed light vector and a rim highlight. The
  shoreline band is already in; the plateau faces are the main missing piece.
- Draw plateaus in the existing depth order so a unit behind one is occluded by its top edge and
  reappears beside it. Occlusion ordering already exists for turrets; this needs the same care
  because a rendering regression here was already observed once.
- Water gains a shallow-depth gradient and a foam line on top of the existing shore band and ripples.
- One soft contact shadow per visible unit and building, drawn with the terrain layer so it can
  never paint over a neighbouring building's body.
- Verify: before/after captures at several zooms and both fog states; an explicit check that an
  occluded unit is hidden behind a plateau; measured `_Draw` cost and allocation; zero errors.

## Phase T3 — Terrain with tactical meaning (simulation change, later)

Only after T1 and T2 are accepted, and only with balance evidence:

- ridges and plateaus as authored map data (impassable, with ramps), roads (movement speed),
  forest or cover (partial line of sight), high ground (vision or range).
- Each of these is a simulation change: new rule tests, a re-run of the routing benchmark, a new
  baseline for the twelve deterministic scripted matches (they will change by design), and human
  play for the balance gate.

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
- `--map-briefing-render` and `--expanded-map-render` capture every map natively and assert the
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
