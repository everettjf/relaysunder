# Referencing OpenRA: what is usable, what is not

Assessment for **Signal Front / RA7** of the OpenRA codebase
(<https://github.com/OpenRA/OpenRA>), read at revision `f3ec7f8e` (2026-09-05, branch `bleed`,
`{DEV_VERSION}`). The checkout used for this review was a sparse clone of `OpenRA.Game` and
`OpenRA.Mods.Common` kept outside the repository, under `.build-cache/openra` (git-ignored).

The game code adopted GPL-3.0-only on 2026-12-13. The September assessment below records the earlier policy and design references. See the [source review](SOURCE_LICENSE_REVIEW.md).

## Decision (recorded 2026-09): closed source, ideas only, our own assets

The project stays **unlicensed / all rights reserved** and keeps using its own generated artwork, audio
and map data. OpenRA is treated as a **design reference only**: nothing is copied, and every re-derived
subsystem is implemented from the design (preferably from the original paper or specification) in this
project's own structure, naming and style, with the influence recorded in `THIRD_PARTY.md` and in the
commit message.

Why this way round:

- **The five items below do not need their code.** Terrain height and ramps is a small data-model change
  (a per-cell height array plus a ramp cell type and one walkability rule). A bounded order queue, a
  replay log with a periodic sync hash, and the bot ideas are similarly small. HPA* is a published
  algorithm (Botea et al., 2004) that can be implemented from the paper. None of it requires reading
  their source to the point where copying becomes tempting.
- **GPLv3's cost is strategic, not technical.** Every distributed binary would have to ship the complete
  corresponding source and permit redistribution, and any later contribution would stay GPL. That is a
  fine choice for an open project and a poor fit for a commercial Steam product that may want paid or
  private builds later.
- **Relicensing is one-way once shipped.** A GPL build that has been distributed cannot be taken back.
  Doing it before any code actually needs porting buys nothing.
- **The asset question is the same either way.** OpenRA's own legal page states that the engine is GPLv3
  but "the original game assets are not covered by this license and remain property of Electronic Arts
  Inc.", and the packages they ship are based on the freeware releases of those games. Their mod list is
  `cnc` (Tiberian Dawn), `ra` (Red Alert 1), `d2k` (Dune 2000) and `ts` (Tiberian Sun) — **there is no
  RA2 mod**, and RA2 was never released as freeware. Note that `ts` is the interesting one: Tiberian Sun
  is the engine generation Red Alert 2 was built from (`RectangularIsometric`, `MaximumTerrainHeight: 16`,
  sub-cell offsets), so its art is the closest reference to RA2's, while `ra`/`cnc` are a generation older.
  Freeware means EA permits distributing the *game*; it is not a licence to reuse its assets in another
  product, so "use OpenRA's resources" was never an available option for this project.

The full relicensing work (GPLv3 `LICENSE`, SPDX headers on all 194 script files, shipped notices,
package metadata with a source-availability field) is preserved on the local branch
`license-gplv3-proposal` at commit `e3af8ec`, unmerged, is no longer available: the owner had it deleted
from the local repository and from `origin` on 2026-09-16. It would have to be reconstructed if the decision
ever changes — for example if we decide to adopt OpenRA's trait/activity architecture wholesale instead
of writing our own, or to publish the project as an open-source community game.

## Verdict in one paragraph

OpenRA is the single most useful *design* reference available for this project, and its engine is
also written in C# on .NET, so its solutions translate directly. It is **not** a source of code we can
copy: it is GPLv3, and this repository has no license file at all, which means all rights reserved by
default. Reusing OpenRA code would relicense the whole game as GPLv3 — requiring us to publish the
complete corresponding source and permit redistribution — which conflicts with the current Steam
distribution intent unless that is a deliberate decision. **Read it, re-implement the ideas in our own
style, and record what came from where.** Concretely usable today: its terrain-height model, its
hierarchical pathfinder, its order/activity queue, its replay and sync-hash design and its bot-module
decomposition.

## License facts (verified in the checkout, not from memory)

- `COPYING` is the GNU GPL version 3; `README.md` section *License* states "available to you under the
  terms of the GNU General Public License … either version 3 of the License, or (at your option) any
  later version".
- **1307** `.cs` files in `OpenRA.Game` + `OpenRA.Mods.Common` carry the per-file GPL header. A pasted
  block is therefore trivially identifiable, which cuts both ways: it protects them and it exposes us.
- OpenRA does **not** redistribute the original Command & Conquer assets. Their installers import them
  from a copy of the original game the user owns (`OpenRA.Mods.Common/Installer/`,
  `OpenRA.Mods.Common/FileFormats/` — MIX/SHP/TMP/AUD readers), and the asset packages they host are based
  on the freeware releases of Tiberian Dawn, Red Alert 1 and Tiberian Sun. Those assets stay EA property:
  a freeware release permits distributing the game, not reusing its artwork in a different product. No
  asset from any of these projects is safe to move into this repository, and the release tooling enforces
  that every file under `Assets/` has a provenance record (`tools/verify_asset_inventory.py`).
- Scale reference: `OpenRA.Game` ≈ 44k lines, `OpenRA.Mods.Common` ≈ 159k lines, 501 trait files,
  29 activities, 13 bot modules.

Because the project stays closed, code cannot be ported: the plan for each item is a re-derivation from
the design, and for anything with an academic or standards origin (HPA* in particular) the original paper
is the source we implement from, not their code.

## What we should take, in priority order

### 1. Terrain height and ramps (highest value, lowest risk)

**What OpenRA does.** Map data carries an integer height per cell (`Map.Height`) and a small index into
a table of ramp shapes (`Map.Ramp[cell]` → `Map.Grid.Ramps[...]`). Each `CellRamp`
(`OpenRA.Game/Map/MapGrid.cs`) stores a centre height offset plus four corner heights drawn from
`RampCornerHeight { Low, Half, Full }`, the corner geometry, the polygons and an orientation. Height
feeds three consumers:

- rendering: cells, terrain sprites, overlays and markers are offset by `CenterHeightOffset`
  (`Graphics/Viewport.cs`, `Graphics/TerrainSpriteLayer.cs`, `Mods.Common/Graphics/*`);
- movement: the path graph rejects a step between two cells of different height
  (`Pathfinder/DensePathGraph.cs` line ~117, guarded by `Map.Grid.MaximumTerrainHeight > 0`), so cliffs
  are impassable and ramps are the only way up;
- distance checks: some range and line-of-sight maths add the Z offset (`Map.cs` around line 1024).

**What we have.** Rocks are impassable cells and, since the terrain pass, a *uniform* 12 px raised top
face: `Scripts/BattleTerrain.cs` raises every merged run by the same `MesaHeight`, and the simulation
still knows only land/rock/water (`Simulation.Terrain`). Our `docs/NEXT_STEP_PLAN.md` T3 wants ridges
with ramps and high ground, which is exactly this gap.

**What to build.** Add per-cell height to the map definition (authored or derived), plus a ramp cell
type; keep `Terrain()` as the walkability query and add one rule — a step between cells whose height
differs is illegal unless the target is a ramp. Render the top face from the cell height instead of a
constant, and let the existing depth-interleaved plateau pass draw the slope. This is the cheapest path
to "terrain with tactical meaning", and it is testable with the existing per-map invariant tests plus a
new rule check ("a rifle squad cannot walk up a cliff but can use the ramp").

**Cost / risk.** Medium. It touches `Maps.cs`, `Simulation.FindPath`, the plateau renderer and the map
picker preview. It does **not** touch combat, economy or AI, and the self-test suite plus the scripted
match benchmark give an immediate regression signal. Note honestly: the twelve deterministic scripted
matches *will* change if cliffs become impassable on existing maps, so either keep the first slice
presentation-only (heights affect drawing only) or accept a new benchmark baseline by design.

### 2. Hierarchical pathfinding (HPA*)

**What OpenRA does.** `Mods.Common/Pathfinder/HierarchicalPathFinder.cs` (1284 lines) builds an abstract
graph over "abstract cells" — region boundaries — and searches that first, then refines locally
(`DensePathGraph`, `SparsePathGraph`, `PathSearch`, `Grid`). Cell info layers are pooled and reused
(`CellInfoLayerPool.cs`, 88 lines) instead of allocated per search, and the abstract graph is
invalidated when actors or terrain change.

**What we have.** `Simulation.FindPath` is a flat A* with reused stamped arrays and building cells
collected once per request; measured at 6.8 ms median for a 48-unit whole-army long-range order and
8 KB of allocation per path (`docs/playtests/large-map-routing.md`).

**Verdict.** Our numbers are already inside budget, so this is **not urgent**. The reusable ideas are
the pool (we already do the equivalent with stamps) and — if maps or unit counts grow again — the
abstract graph. If we ever adopt it, do it behind `FindPath` so nothing else changes, and keep the
current flat search as the fallback for short paths, which is where HPA* usually loses.

### 3. An explicit order queue per unit (and shift-queued waypoints)

**What OpenRA does.** Behaviour is a queue of composable `Activity` objects (`OpenRA.Game/Activities`,
`Mods.Common/Activities/`, 29 files in Common, e.g. `Move/Move.cs` 656 lines). Each activity reports
"done / not done yet", can queue a child, and can be cancelled. That is what makes "move, then attack,
then return" expressible without a state machine per unit kind.

**What we have.** One string action per unit (`Action = "move" | "hold" | "capture" | "harvest" |
"advance" | "retreat" | "scout" | ...`) resolved in switch statements in `Simulation.cs` and the
`Computer*.cs` modules. It is simple, deterministic and fully covered by the 949 checks, but it cannot
express a sequence.

**What was built.** The narrow plan was followed exactly: a bounded queue (eight entries, `MaxQueuedOrders`)
on `Unit`, `Shift + right-click` appends instead of replacing, ordinary orders clear the queue and Q cancels
it, the action switch consumes the head, the plan survives save and load, and unreachable legs are skipped.
The order/activity tree was **not** adopted. Implemented and audited (eleven rule checks plus the input audit
driving real Shift-clicks).

### 4. Replays and periodic sync hashes

**What OpenRA does.** Orders travel as data through `Network/OrderManager.cs` and
`Network/Order.cs`; `Network/SyncReport.cs` hashes world state every N ticks and reports divergence; a
replay is an order stream plus the map and seed, replayed by `Network/ReplayConnection.cs`.

**What we have (built since this note was written).** A deterministic 30 Hz simulation (two consecutive
`--skirmish-benchmark` runs are byte-identical) and a full snapshot save (`SaveGame`). Replays are
**implemented**: `Simulation.WorldHash()` plus a recorded stream of every input that comes from outside the
simulation (player orders including shift-queued ones, model decisions, scripted-player orders, external
recruitment and construction), a hash sample every thirty ticks, a recorded starting snapshot so a resumed
game replays, an input digest that marks an altered copy as damaged, and a first-divergence report that names
the tick, both hashes and the order preceding the split. In game: F6 records, F7 opens the list, playback
seeks, zooms, steps between orders, shows a diagnostics bundle with `K`, compares with `J` and diffs two runs
with `Y`; headless: `--replay-verify`, `--replay-diff`, `--replay-compare`, `--skirmish-compare`. The one
part of the OpenRA design with no counterpart here is the **live peer comparison**: a sync report exists to
compare two machines, and this is a single-player game, so our hashes are compared between a recording and a
re-simulation instead.

**What is left of the plan.** Nothing structural. The remaining work is the replay browser's conveniences
(naming, sharing beyond the export folder) and applying the same divergence reporting to a live hybrid match
if a networked mode ever exists.

### 5. Bot-module decomposition

**What OpenRA does.** `Mods.Common/Traits/BotModules/` splits the computer opponent into 13 modules
(base builder, unit builder, harvester, squad manager, MCV expansion, capture manager, support power,
power-down, building repair, resource map) plus `Squads/` with a `StateMachine` and fuzzy
attack-or-flee logic.

**What we have.** 16 `Computer*.cs` files already split by function (defense, base defense, navy,
mining, technology budget, missile defense, missile, combined arms, ground relay mission, …), which is
the same idea without a shared interface. The transferable specifics are the **resource map** (remember
where ore was seen, not just where it is now) and the **squad state machine** (idle → gathering →
attacking → regrouping), both of which would strengthen the rules-only opponent.

## What not to take

| Subsystem | Why not |
|---|---|
| Trait/condition architecture (501 files, `Requires<>`, conditions, YAML manifests) | A whole-program architecture. Adopting it would rewrite a tested simulation and invalidate the 949 checks and the scripted-match baseline for no player-visible gain at our size. |
| Custom renderer and widget toolkit (`OpenRA.Game/Graphics`, `Mods.Common/Widgets`) | We are on Godot; our depth interleaving already reproduces the part that matters (`ZOffset`-style ordering). |
| MiniYaml rules and lint pipeline | Only worth it if we want player modding and data-driven balance with a lint gate. Our `Content.cs` table plus rule checks cover today's needs. |
| Map generator / Lua mission scripting | Interesting for procedural skirmish maps and mission scripting later; our tutorials are C# and audited, so this is a "someday" item. |
| Any code block, comment or identifier, wholesale or partial | GPLv3, and we are staying closed: copying would relicense the whole game and force source publication. |

## Provenance rule for this repository

- This document is a **review of published design**, written from reading the source at the revision
  above. No OpenRA code has been copied into this project, and none should be without an explicit
  decision to relicense.
- When an idea from OpenRA is implemented, the implementing commit must say so in its message and name
  the subsystem here ("terrain height/ramp model after OpenRA's `MapGrid.CellRamp`") so the influence is
  recorded rather than discovered later.
- Keep the checkout out of the repository (`.build-cache/openra` is git-ignored).

## Open questions for the project owner — answered

1. **License direction — decided:** stay closed; ideas only, own assets, clean-room re-derivation. See
   the decision section at the top.
2. **First slice — all three were built, in the order the questions implied.** Cell height and scree ramps
   landed first as **presentation only** (the simulation's `Terrain`/`Walkable` still knew only land, rock
   and water, and the 949 checks plus the byte-identical scripted matches were the gate); shift-queued orders
   followed as the narrow version of the order-queue idea; replays with a periodic world hash followed that.
   Map-authored elevation then became a **rule** in T3 (`HeightStep`, enforced in both searches and in
   `CanMoveTo`, with high ground seeing one tile further) once the mechanism could be added without touching
   any shipped map.
3. **Benchmark policy — answered in practice, and the answer was "it depends which slice".** The
   presentation-only terrain kept the scripted matches byte-identical. Whole-army pathfinding pacing changed
   their timelines later, and that was accepted with the consequence recorded rather than avoided: all twenty
   matches shifted, **no winner changed**, and the new baseline is committed
   (`playtests/skirmish-baseline-burst-smoothed.log`, `--skirmish-compare` reproducing the shift as
   `timeline moved 20, outcome changed 0`). Map-authored cliffs on a real battlefield remain the owner's call
   for exactly this reason.
