# Next-step plan (proposal)

Status: proposal for the next development step, not yet started. Nothing in this document has been
implemented or measured. Two workstreams are covered: **A. terrain presentation** and
**B. input scheme aligned with Red Alert 2**.

## Workstream A — Terrain presentation

### What the battlefield actually is today (verified in source)

- **Simulation terrain is a flat cell grid with three states**: land (walkable), rock (impassable,
  and it blocks weapon lines through `ClearShot`), water (naval only). `Simulation.Terrain()` is the
  only terrain query. There is no elevation, no terrain type, no ramp, no cover class and no
  movement modifier.
- **Rendering is one textured quad.** `DrawBattleTerrain` draws the whole map as a single polygon
  with `Assets/Terrain/earth-v1.png` (1254 × 1254, tiled at 1/8) plus a darkened quad for off-map
  scenery. The ground tint is chosen by map index from two hardcoded values; the per-map
  `GroundA` / `GroundB` hex colours already stored in `Maps.cs` are **not read by anything**.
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

## Phase T1 — Ground identity (art only, no simulation change)

- Add a `TerrainStyle` per map (rocky / ashen / coastal / iron) driving palette and feature density,
  and wire in the existing unused `GroundA` / `GroundB` instead of the two hardcoded tints.
- Add layers over the existing base quad: large soft macro-variation shapes, sand/gravel bands along
  shorelines (drawn as row runs, the same technique the fog batching already uses), dirt roads or
  paths between bases, relay and ore fields, and fine speckle that only appears above a zoom
  threshold. No 4K bake: keep vector layers so the map stays sharp at 2.5× and memory stays low.
  Budget: roughly 300 extra polygons per frame.
- Verify: 846 self-tests unchanged; `--routing-benchmark` unchanged; before/after native captures at
  three zoom levels for review; `_Draw` cost, frame interval and per-frame allocation re-measured
  with the existing audit; renderer error count zero.

## Phase T2 — Obstacle volume and grounding (art only)

- Rocks become plateaus: the current silhouette becomes the top face, with 3–5 side faces, a
  vertical shade gradient, a cast shadow along a fixed light vector and a rim highlight.
- Draw plateaus in the existing depth order so a unit behind one is occluded by its top edge and
  reappears beside it. Occlusion ordering already exists for turrets; this needs the same care
  because a rendering regression here was already observed once.
- Water gains a shallow band with a depth tint and a foam line at the shore; keep the existing
  ripples. Land that drops to water gains a cliff face.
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

## Workstream B — Input scheme aligned with Red Alert 2

### What the current bindings actually are (verified in source)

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

## Supporting work

- **Zoom UX.** Large maps open at 0.2× zoom and the wheel step is ×1.15, so reaching the 2.5×
  maximum takes about eighteen notches, and every new match resets to the default. Raise the step
  and/or the large-map default, and consider keeping the chosen zoom for the session.
- **Tooling.** Add a `--terrain-render` audit flag that captures a map at fixed zoom and heading
  states for before/after comparison, and a match-start line reporting how long terrain features
  take to build, so a terrain pass cannot silently add a load hitch.
- **Documentation.** Record each pass in `docs/ART_DIRECTION.md` plus a playtest report with native
  captures, following the existing convention.

## Recommended order

1. **Input alignment first**, as one pass: right-drag scrolling, edge scrolling, control groups
   0–9, double-click type select and the zoom changes from the supporting work. It is small, it is
   what you feel immediately, and it is verifiable with the existing audit harness.
2. **Then terrain T1** (ground identity), which is art-only and cheap to verify.
3. **Then terrain T2** (obstacle volume and grounding), which is what makes obstacles read as
   terrain rather than paint.
4. **T3** stays its own milestone with balance evidence, not part of a visual pass.

## Open questions

1. Right-drag pan: should ordering move to release (Red Alert 2 behaviour) or stay on press with the
   drag cancelling it? Release is what makes the two gestures unambiguous.
2. Edge scrolling: on by default, and at what speed? RA2-style speed or slower?
3. Space: jump to the last event (RA2) or keep it as pause? If it becomes jump-to-event, pause moves
   to `Pause/Break` and the Esc menu.
4. Do you want `S` / `G` / `D` / `X` (stop, guard, deploy, scatter) added, or is `H` + `Q` enough?
5. Attack-move: keep `A` + right click, or a different binding?
6. Control groups: extend to 0–9 as proposed?
