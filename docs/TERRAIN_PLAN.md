# Terrain presentation plan (proposal)

Status: proposal for the next development step, not yet started. Nothing in this document has
been implemented or measured.

## What the battlefield actually is today (verified in source)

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

Start with **T1 as one reviewed pass**, because it is art-only, cheap to verify and is the part a
player notices immediately; then **T2**, which is what makes obstacles read as terrain rather than
paint. Treat **T3** as its own milestone with balance evidence, not as part of the visual pass.
